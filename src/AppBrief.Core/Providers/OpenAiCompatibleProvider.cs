using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

public sealed class OpenAiCompatibleProvider : ITextGenerationProvider
{
    private readonly ProviderProfile _profile;
    private readonly HttpClient _httpClient;
    private readonly TimeProvider _timeProvider;
    private readonly Func<string?> _apiKeyResolver;
    private readonly Func<GenerationRequest, string?, IReadOnlyList<string>> _schemaErrors;
    private readonly TimeSpan _retryDelay;

    public OpenAiCompatibleProvider(
        ProviderProfile profile,
        HttpClient httpClient,
        Func<string?>? apiKeyResolver = null,
        Func<GenerationRequest, string?, IReadOnlyList<string>>? schemaErrors = null,
        TimeProvider? timeProvider = null,
        TimeSpan? retryDelay = null)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _profile.Validate();
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _apiKeyResolver = apiKeyResolver ?? (() => string.IsNullOrWhiteSpace(profile.ApiKeyEnvVar)
            ? null
            : Environment.GetEnvironmentVariable(profile.ApiKeyEnvVar));
        _schemaErrors = schemaErrors ?? ProviderSchemaValidation.GetErrors;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _retryDelay = retryDelay ?? TimeSpan.FromMilliseconds(100);
    }

    public ProviderCapabilities GetCapabilities() => new(
        SupportsStreaming: false,
        SupportsJsonMode: false,
        SupportsCancellation: true,
        MaxContextTokens: null,
        MaxOutputTokens: null,
        ProviderName: _profile.Id,
        ModelTag: _profile.ModelId);

    public async Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = ResolveModel(request);
        if (string.IsNullOrWhiteSpace(model))
        {
            return Failure("MODEL_REQUIRED", "Select a model for this provider profile.", model);
        }

        var key = _apiKeyResolver();
        if (_profile.IsCloud && string.IsNullOrWhiteSpace(key))
        {
            return Failure("MISSING_API_KEY", "The configured API key environment variable is empty.", model);
        }

        var started = _timeProvider.GetTimestamp();
        var validationRetried = false;
        var validationErrors = (IReadOnlyList<string>)Array.Empty<string>();
        while (true)
        {
            var attemptResult = await SendWithTransientRetryAsync(request, model, key, validationErrors, cancellationToken).ConfigureAwait(false);
            if (!attemptResult.Success || request.JsonSchemaName is null)
            {
                return attemptResult with { Elapsed = _timeProvider.GetElapsedTime(started) };
            }

            validationErrors = _schemaErrors(request, attemptResult.OutputJson);
            if (validationErrors.Count == 0)
            {
                return attemptResult with { Elapsed = _timeProvider.GetElapsedTime(started) };
            }

            if (validationRetried)
            {
                return Failure("SCHEMA_INVALID", "The provider returned output that does not satisfy the requested schema.", model,
                    attemptResult.InputTokens, attemptResult.OutputTokens, _timeProvider.GetElapsedTime(started));
            }

            validationRetried = true;
        }
    }

    private async Task<GenerationResult> SendWithTransientRetryAsync(
        GenerationRequest request,
        string model,
        string? key,
        IReadOnlyList<string> validationErrors,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                using var message = CreateRequest(request, model, key, validationErrors);
                using var response = await _httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                if (IsTransient(response.StatusCode) && attempt == 0)
                {
                    await DelayForRetryAsync(response.Headers.RetryAfter, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var status = (int)response.StatusCode;
                    return Failure($"HTTP_{status}", $"Provider request failed with HTTP {status}.", model);
                }

                return await ParseResponseAsync(response, _profile.Id, model, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && attempt == 0)
            {
                await DelayForRetryAsync(null, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Failure("TIMEOUT", "Provider request timed out after one retry.", model);
            }
            catch (HttpRequestException) when (attempt == 0)
            {
                await DelayForRetryAsync(null, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException)
            {
                return Failure("NETWORK_ERROR", "Provider request failed after one retry.", model);
            }
        }

        return Failure("RETRY_EXHAUSTED", "Provider request failed after one retry.", model);
    }

    private HttpRequestMessage CreateRequest(GenerationRequest request, string model, string? key, IReadOnlyList<string> validationErrors)
    {
        var prompt = validationErrors.Count == 0
            ? request.Prompt
            : request.Prompt + "\n\nValidation errors from the previous response:\n" + string.Join("\n", validationErrors);
        var body = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = "Return the requested content. Follow the requested JSON schema exactly when one is specified." },
                new { role = "user", content = prompt }
            },
            temperature = request.Temperature,
            max_tokens = request.MaxOutputTokens,
            stream = false
        };
        var message = new HttpRequestMessage(HttpMethod.Post, new Uri(_profile.BaseUrl.AbsoluteUri.TrimEnd('/') + "/chat/completions", UriKind.Absolute))
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(key))
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        }

        return message;
    }

    private static async Task<GenerationResult> ParseResponseAsync(HttpResponseMessage response, string providerName, string requestedModel, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            var root = document.RootElement;
            if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0 ||
                !choices[0].TryGetProperty("message", out var message) || !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
            {
                return Failure("INVALID_RESPONSE", "Provider response did not contain a text completion.", providerName, requestedModel);
            }

            var outputJson = content.GetString();
            if (string.IsNullOrWhiteSpace(outputJson))
            {
                return Failure("EMPTY_RESPONSE", "Provider returned an empty completion.", providerName, requestedModel);
            }

            var usage = root.TryGetProperty("usage", out var usageElement) ? usageElement : default;
            var inputTokens = GetOptionalInt(usage, "prompt_tokens");
            var outputTokens = GetOptionalInt(usage, "completion_tokens");
            var model = root.TryGetProperty("model", out var modelElement) && modelElement.ValueKind == JsonValueKind.String
                ? modelElement.GetString() ?? requestedModel
                : requestedModel;
            var finishReason = choices[0].TryGetProperty("finish_reason", out var finishElement) && finishElement.ValueKind == JsonValueKind.String
                ? finishElement.GetString()
                : null;
            return new GenerationResult(true, outputJson, null, null, inputTokens, outputTokens, null, providerName, model, finishReason);
        }
        catch (JsonException)
        {
            return Failure("MALFORMED_RESPONSE", "Provider returned a malformed response.", providerName, requestedModel);
        }
    }

    private async Task DelayForRetryAsync(RetryConditionHeaderValue? retryAfter, CancellationToken cancellationToken)
    {
        var delay = retryAfter?.Delta ?? (retryAfter?.Date is { } date
            ? date - _timeProvider.GetUtcNow()
            : _retryDelay);
        if (delay < TimeSpan.Zero)
        {
            delay = TimeSpan.Zero;
        }

        await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
    }

    private string ResolveModel(GenerationRequest request) =>
        !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag : _profile.ModelId;

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    private static int? GetOptionalInt(JsonElement usage, string property) =>
        usage.ValueKind == JsonValueKind.Object && usage.TryGetProperty(property, out var value) && value.TryGetInt32(out var result)
            ? result
            : null;

    private GenerationResult Failure(string code, string message, string model, int? inputTokens = null, int? outputTokens = null, TimeSpan? elapsed = null) =>
        new(false, null, code, message, inputTokens, outputTokens, elapsed, _profile.Id, model);

    private static GenerationResult Failure(string code, string message, string providerName, string model) =>
        new(false, null, code, message, null, null, null, providerName, model);
}
