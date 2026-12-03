using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Generation;
using AppBrief.Core.Security;

namespace AppBrief.Core.Providers;

public sealed class OllamaProvider : ITextGenerationProvider
{
    private readonly ProviderProfile _profile;
    private readonly HttpClient _httpClient;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _retryDelay;

    public OllamaProvider(ProviderProfile profile, HttpClient httpClient, TimeProvider? timeProvider = null, TimeSpan? retryDelay = null)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _profile.Validate();
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _timeProvider = timeProvider ?? TimeProvider.System;
        _retryDelay = retryDelay ?? TimeSpan.FromMilliseconds(100);
    }

    public ProviderCapabilities GetCapabilities() => new(false, true, true, _profile.NumContext, null, _profile.Id, _profile.ModelId);

    public async Task<ProviderCapabilities> DiscoverCapabilitiesAsync(CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(new Uri(_profile.BaseUrl.AbsoluteUri.TrimEnd('/') + "/api/tags", UriKind.Absolute), cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return GetCapabilities();
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var models = document.RootElement.TryGetProperty("models", out var entries) && entries.ValueKind == JsonValueKind.Array
            ? entries.EnumerateArray().Select(item => item.TryGetProperty("name", out var name) ? name.GetString() : null)
                .Where(name => !string.IsNullOrWhiteSpace(name)).OrderBy(name => name, StringComparer.Ordinal).ToArray()
            : Array.Empty<string?>();
        return GetCapabilities() with { ModelTag = models.FirstOrDefault() ?? _profile.ModelId };
    }

    public async Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = !string.IsNullOrWhiteSpace(request.ModelTag) ? request.ModelTag : _profile.ModelId;
        if (string.IsNullOrWhiteSpace(model))
        {
            return new GenerationResult(false, null, "MODEL_REQUIRED", "Select an installed Ollama model.", null, null, null, _profile.Id, string.Empty);
        }

        var started = _timeProvider.GetTimestamp();
        var transientRetries = 0;
        var schemaRetried = false;
        IReadOnlyList<string> validationErrors = Array.Empty<string>();
        while (true)
        {
            try
            {
                var prompt = validationErrors.Count == 0
                    ? request.Prompt
                    : request.Prompt + "\n\nValidation errors from the previous response:\n" + string.Join("\n", validationErrors);
                var body = new
                {
                    model,
                    messages = new[]
                    {
                        new { role = "system", content = "Return the requested content as JSON." },
                        new { role = "user", content = prompt }
                    },
                    stream = false,
                    format = "json",
                    options = new { temperature = request.Temperature, num_predict = request.MaxOutputTokens, num_ctx = _profile.NumContext ?? Math.Clamp(Math.Max(_profile.MaxInputTokens, 4096) + request.MaxOutputTokens, 8192, 12288) }
                };
                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromSeconds(480));
                using var message = new HttpRequestMessage(HttpMethod.Post, new Uri(_profile.BaseUrl.AbsoluteUri.TrimEnd('/') + "/api/chat", UriKind.Absolute))
                {
                    Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
                };
                using var response = await _httpClient.SendAsync(message, attemptCts.Token).ConfigureAwait(false);
                if ((response.StatusCode == System.Net.HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && transientRetries == 0)
                {
                    await DelayForRetryAsync(response.Headers.RetryAfter, cancellationToken).ConfigureAwait(false);
                    transientRetries++;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var detail = await ReadErrorDetailAsync(response, attemptCts.Token).ConfigureAwait(false);
                    var description = string.IsNullOrEmpty(detail)
                        ? $"Ollama request failed with HTTP {(int)response.StatusCode}."
                        : $"Ollama request failed with HTTP {(int)response.StatusCode}: {detail}";
                    return Failed($"HTTP_{(int)response.StatusCode}", description, model, started);
                }

                await using var stream = await response.Content.ReadAsStreamAsync(attemptCts.Token).ConfigureAwait(false);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: attemptCts.Token).ConfigureAwait(false);
                var root = document.RootElement;
                if (!root.TryGetProperty("message", out var resultMessage) || !resultMessage.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
                {
                    return Failed("INVALID_RESPONSE", "Ollama response did not contain generated text.", model, started);
                }

                var inputTokens = GetOptionalInt(root, "prompt_eval_count");
                var outputTokens = GetOptionalInt(root, "eval_count");
                var finishReason = root.TryGetProperty("done_reason", out var doneReason) && doneReason.ValueKind == JsonValueKind.String
                    ? doneReason.GetString()
                    : null;

                var outputJson = content.GetString();
                if (string.IsNullOrWhiteSpace(outputJson))
                {
                    return string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase)
                        ? new GenerationResult(false, null, "RESPONSE_TRUNCATED", "Ollama output was truncated at the token limit (done_reason=length).", inputTokens, outputTokens, _timeProvider.GetElapsedTime(started), _profile.Id, model, finishReason)
                        : Failed("EMPTY_RESPONSE", "Ollama returned an empty completion.", model, started);
                }

                if (string.Equals(finishReason, "length", StringComparison.OrdinalIgnoreCase))
                {
                    if (request.JsonSchemaName is null || ProviderSchemaValidation.GetErrors(request, outputJson).Count > 0)
                    {
                        return new GenerationResult(false, null, "RESPONSE_TRUNCATED", "Ollama output was truncated at the token limit (done_reason=length).", inputTokens, outputTokens, _timeProvider.GetElapsedTime(started), _profile.Id, model, finishReason);
                    }
                }

                if (request.JsonSchemaName is not null)
                {
                    validationErrors = ProviderSchemaValidation.GetErrors(request, outputJson);
                    if (validationErrors.Count > 0)
                    {
                        if (!schemaRetried)
                        {
                            schemaRetried = true;
                            continue;
                        }

                        return new GenerationResult(false, null, "SCHEMA_INVALID", $"Ollama returned output that does not satisfy the requested schema: {string.Join("; ", validationErrors.Take(3))}", inputTokens, outputTokens, _timeProvider.GetElapsedTime(started), _profile.Id, model, finishReason);
                    }
                }

                return new GenerationResult(true, outputJson, null, null,
                    inputTokens, outputTokens,
                    _timeProvider.GetElapsedTime(started), _profile.Id, model, finishReason);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && transientRetries == 0)
            {
                await DelayForRetryAsync(null, cancellationToken).ConfigureAwait(false);
                transientRetries++;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Failed("TIMEOUT", "Ollama request timed out after one retry.", model, started);
            }
            catch (HttpRequestException) when (transientRetries == 0)
            {
                await DelayForRetryAsync(null, cancellationToken).ConfigureAwait(false);
                transientRetries++;
            }
            catch (HttpRequestException)
            {
                return Failed("NETWORK_ERROR", "Ollama request failed after one retry.", model, started);
            }
            catch (JsonException)
            {
                return Failed("MALFORMED_RESPONSE", "Ollama returned a malformed response.", model, started);
            }
        }

    }

    private GenerationResult Failed(string code, string message, string model, long started) =>
        new(false, null, code, message, null, null, _timeProvider.GetElapsedTime(started), _profile.Id, model);

    private async Task DelayForRetryAsync(System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter, CancellationToken cancellationToken)
    {
        var delay = retryAfter?.Delta ?? (retryAfter?.Date is { } date ? date - _timeProvider.GetUtcNow() : _retryDelay);
        if (delay < TimeSpan.Zero)
        {
            delay = TimeSpan.Zero;
        }

        await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
    }

    private static int? GetOptionalInt(JsonElement root, string property) =>
        root.TryGetProperty(property, out var element) && element.TryGetInt32(out var value) ? value : null;

    private static async Task<string> ReadErrorDetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(body))
            {
                return string.Empty;
            }

            var detail = body.Trim();
            if (detail.Length > 300)
            {
                detail = detail[..300] + "…";
            }

            return SecretMasker.Mask(detail);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or ObjectDisposedException)
        {
            return string.Empty;
        }
    }
}
