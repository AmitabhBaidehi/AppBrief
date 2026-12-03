using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Security;

namespace AppBrief.Core.Providers;

public sealed class OpenAiCompatibleProvider : ITextGenerationProvider
{
    private readonly ProviderProfile _profile;
    private readonly HttpClient _httpClient;
    private readonly TimeProvider _timeProvider;
    private readonly Func<string?> _apiKeyResolver;
    private readonly Func<GenerationRequest, string?, IReadOnlyList<string>> _schemaErrors;
    private readonly TimeSpan _retryDelay;
    private readonly object _paceLock = new();
    private DateTimeOffset _nextSendUtc = DateTimeOffset.MinValue;

    private const int MaxErrorDetailLength = 300;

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

        var key = _apiKeyResolver()?.Trim();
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

            if (IsTruncatedFinishReason(attemptResult.FinishReason))
            {
                return new GenerationResult(
                    false,
                    null,
                    "RESPONSE_TRUNCATED",
                    $"The provider output was truncated at the token limit (finish_reason={attemptResult.FinishReason}).",
                    attemptResult.InputTokens,
                    attemptResult.OutputTokens,
                    _timeProvider.GetElapsedTime(started),
                    _profile.Id,
                    attemptResult.ModelTag,
                    attemptResult.FinishReason);
            }

            if (validationRetried)
            {
                return Failure("SCHEMA_INVALID", $"The provider returned output that does not satisfy the requested schema: {string.Join("; ", validationErrors.Take(3))}", model,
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
        const int maxAttempts = 2;
        const int AttemptTimeoutSeconds = 180;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var canRetry = attempt + 1 < maxAttempts;
            var attemptStarted = _timeProvider.GetTimestamp();
            try
            {
                await PaceAsync(cancellationToken).ConfigureAwait(false);
                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromSeconds(AttemptTimeoutSeconds));
                using var message = CreateRequest(request, model, key, validationErrors);
                using var response = await _httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, attemptCts.Token).ConfigureAwait(false);
                if (IsTransient(response.StatusCode) && canRetry)
                {
                    await DelayForRetryAsync(response.Headers.RetryAfter, attempt, response.StatusCode == HttpStatusCode.TooManyRequests, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var status = (int)response.StatusCode;
                    var detail = await ReadErrorDetailAsync(response, key, attemptCts.Token).ConfigureAwait(false);
                    var description = string.IsNullOrEmpty(detail)
                        ? $"Provider request failed with HTTP {status}."
                        : $"Provider request failed with HTTP {status}: {detail}";
                    return Failure($"HTTP_{status}", description, model);
                }

                return await ParseResponseAsync(response, _profile.Id, model, attemptCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && canRetry)
            {
                // A cancellation well before the attempt budget is a transient stall and is worth one
                // retry. When the attempt burned the whole budget the provider is simply too slow for
                // the section, and retrying only doubles the wait (6+ minutes) for the same outcome.
                if (_timeProvider.GetElapsedTime(attemptStarted).TotalSeconds >= AttemptTimeoutSeconds * 0.9)
                {
                    return Failure("TIMEOUT", $"Provider request timed out after {AttemptTimeoutSeconds}s; it is not retried because the provider is too slow for this section.", model);
                }

                await DelayForRetryAsync(null, attempt, isRateLimit: false, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Failure("TIMEOUT", "Provider request timed out after retries.", model);
            }
            catch (HttpRequestException) when (canRetry)
            {
                await DelayForRetryAsync(null, attempt, isRateLimit: false, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                var detail = ex.InnerException?.Message ?? ex.Message;
                if (!string.IsNullOrEmpty(key))
                {
                    detail = detail.Replace(key, "***", StringComparison.Ordinal);
                }
                return Failure("NETWORK_ERROR", $"Provider request failed after retries: {detail}", model);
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
        message.Headers.UserAgent.ParseAdd("AppBrief/1.0");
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
                !choices[0].TryGetProperty("message", out var message))
            {
                return Failure("INVALID_RESPONSE", "Provider response did not contain a text completion.", providerName, requestedModel);
            }

            string? rawText = null;
            if (message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(content.GetString()))
            {
                rawText = content.GetString();
            }
            else if (message.TryGetProperty("reasoning_content", out var reasoning) && reasoning.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(reasoning.GetString()))
            {
                rawText = reasoning.GetString();
            }

            if (string.IsNullOrWhiteSpace(rawText))
            {
                return Failure("INVALID_RESPONSE", "Provider response did not contain a text completion.", providerName, requestedModel);
            }

            var finishReason = choices[0].TryGetProperty("finish_reason", out var finishElement) && finishElement.ValueKind == JsonValueKind.String
                ? finishElement.GetString()
                : null;

            var outputJson = ExtractJsonPayload(rawText);
            if (string.IsNullOrWhiteSpace(outputJson))
            {
                return IsTruncatedFinishReason(finishReason)
                    ? new GenerationResult(false, null, "RESPONSE_TRUNCATED", $"Provider output was truncated at the token limit (finish_reason={finishReason}).", null, null, null, providerName, requestedModel, finishReason)
                    : Failure("EMPTY_RESPONSE", "Provider returned an empty completion.", providerName, requestedModel);
            }

            var usage = root.TryGetProperty("usage", out var usageElement) ? usageElement : default;
            var inputTokens = GetOptionalInt(usage, "prompt_tokens");
            var outputTokens = GetOptionalInt(usage, "completion_tokens");
            var model = root.TryGetProperty("model", out var modelElement) && modelElement.ValueKind == JsonValueKind.String
                ? modelElement.GetString() ?? requestedModel
                : requestedModel;
            return new GenerationResult(true, outputJson, null, null, inputTokens, outputTokens, null, providerName, model, finishReason);
        }
        catch (JsonException)
        {
            return Failure("MALFORMED_RESPONSE", "Provider returned a malformed response.", providerName, requestedModel);
        }
    }

    /// <summary>Reads the provider's own error text so rate limits and invalid models stay distinguishable in the log.</summary>
    private static async Task<string> ReadErrorDetailAsync(HttpResponseMessage response, string? key, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            var detail = body.Trim();
            if (detail.Length > MaxErrorDetailLength)
            {
                detail = detail[..MaxErrorDetailLength] + "…";
            }

            detail = SecretMasker.Mask(detail);
            return string.IsNullOrEmpty(key) ? detail : detail.Replace(key, "***", StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or ObjectDisposedException)
        {
            return string.Empty;
        }
    }

    /// <summary>Spaces requests by the profile's requests-per-minute budget so a run cannot self-trigger HTTP 429.</summary>
    private async Task PaceAsync(CancellationToken cancellationToken)
    {
        if (_profile.RequestsPerMinute is not > 0)
        {
            return;
        }

        var interval = TimeSpan.FromMinutes(1d / _profile.RequestsPerMinute.Value);
        DateTimeOffset waitUntil;
        lock (_paceLock)
        {
            var now = _timeProvider.GetUtcNow();
            waitUntil = _nextSendUtc > now ? _nextSendUtc : now;
            _nextSendUtc = waitUntil + interval;
        }

        var delay = waitUntil - _timeProvider.GetUtcNow();
        if (delay > TimeSpan.Zero)
        {
            await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task DelayForRetryAsync(RetryConditionHeaderValue? retryAfter, int attempt, bool isRateLimit, CancellationToken cancellationToken)
    {
        var multiplier = isRateLimit ? 20 : 10;
        var backoff = _retryDelay >= TimeSpan.FromMilliseconds(50)
            ? TimeSpan.FromMilliseconds(Math.Min(30_000, _retryDelay.TotalMilliseconds * multiplier * Math.Pow(2, attempt)))
            : _retryDelay;
        var delay = retryAfter?.Delta ?? (retryAfter?.Date is { } date
            ? date - _timeProvider.GetUtcNow()
            : backoff);
        if (delay < TimeSpan.Zero)
        {
            delay = TimeSpan.Zero;
        }

        await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
    }

    private string ResolveModel(GenerationRequest request)
    {
        var model = !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag.Trim() : _profile.ModelId;
        if (_profile.BaseUrl.Host.Contains("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase)
            && model.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
        {
            return model["models/".Length..];
        }

        return model;
    }

    private static string? ExtractJsonPayload(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return raw;
        }

        var trimmed = raw.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = trimmed.IndexOf('\n', StringComparison.Ordinal);
            if (firstNewline >= 0)
            {
                trimmed = trimmed[(firstNewline + 1)..];
            }
            var closingFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (closingFence >= 0)
            {
                trimmed = trimmed[..closingFence];
            }
            trimmed = trimmed.Trim();
        }

        if (!trimmed.StartsWith('{'))
        {
            var start = trimmed.IndexOf('{', StringComparison.Ordinal);
            var end = trimmed.LastIndexOf('}');
            if (start >= 0 && end > start)
            {
                trimmed = trimmed[start..(end + 1)];
            }
        }

        return trimmed;
    }

    private static bool IsTruncatedFinishReason(string? finishReason) =>
        string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase)
        || string.Equals(finishReason, "max_tokens", StringComparison.OrdinalIgnoreCase);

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
