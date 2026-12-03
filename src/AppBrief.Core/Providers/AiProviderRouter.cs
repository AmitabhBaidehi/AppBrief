using System.Collections.Concurrent;
using AppBrief.Contracts.Generation;

namespace AppBrief.Core.Providers;

/// <summary>Record of one provider attempt made by <see cref="AiProviderRouter"/>.</summary>
public sealed record RouterAttempt(
    string ProviderId,
    string ModelTag,
    bool Success,
    string? ErrorCode,
    TimeSpan Elapsed,
    int? InputTokens,
    int? OutputTokens);

/// <summary>Result of a routed generation call including failover trace.</summary>
public sealed record RoutedGenerationResult(
    GenerationResult Result,
    IReadOnlyList<RouterAttempt> Attempts);

/// <summary>Snapshot of cumulative router usage across calls.</summary>
public sealed record RouterTelemetrySnapshot(
    int TotalRequests,
    int SucceededRequests,
    int FailedRequests,
    int FailoverCount,
    long TotalInputTokens,
    long TotalOutputTokens);

/// <summary>
/// Task-aware multi-provider AI router with ordered failover, bounded parallelism, and telemetry (FR-AI-01..18).
/// Respects <see cref="ProviderAccessGate"/> per provider so LocalOnly projects never fall back to cloud endpoints.
/// </summary>
public sealed class AiProviderRouter : ITextGenerationProvider
{
    private readonly IReadOnlyDictionary<string, ITextGenerationProvider> _providers;
    private readonly IReadOnlyList<string> _defaultOrder;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _taskRoutes;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _candidateModelsByProvider;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _cooldownUntilUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DateTimeOffset> _providerCooldownUntilUtc = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, bool> _disabledProviders = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeProvider _timeProvider;
    private readonly Action<string>? _statusCallback;
    private readonly int _maxParallelism;

    private int _totalRequests;
    private int _succeededRequests;
    private int _failedRequests;
    private int _failoverCount;
    private long _totalInputTokens;
    private long _totalOutputTokens;

    public AiProviderRouter(
        IReadOnlyDictionary<string, ITextGenerationProvider> providers,
        IReadOnlyList<string> defaultOrder,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? taskRoutes = null,
        int maxParallelism = 2,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? candidateModelsByProvider = null,
        Action<string>? statusCallback = null,
        TimeProvider? timeProvider = null)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _defaultOrder = defaultOrder ?? throw new ArgumentNullException(nameof(defaultOrder));
        _taskRoutes = taskRoutes ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        _candidateModelsByProvider = candidateModelsByProvider ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        _statusCallback = statusCallback;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _maxParallelism = Math.Max(1, maxParallelism);
    }

    public ProviderCapabilities GetCapabilities()
    {
        foreach (var id in _defaultOrder)
        {
            if (_providers.TryGetValue(id, out var provider))
            {
                return provider.GetCapabilities();
            }
        }
        return new ProviderCapabilities(false, true, true, null, null, "router", string.Empty);
    }

    public Task<GenerationResult> GenerateAsync(GenerationRequest request, CancellationToken cancellationToken)
        => RouteAsync(request, taskType: null, cancellationToken).ContinueWith(t => t.Result.Result, cancellationToken, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

    public async Task<RoutedGenerationResult> RouteAsync(
        GenerationRequest request,
        string? taskType,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        Interlocked.Increment(ref _totalRequests);

        var order = ResolveRoute(taskType);
        var attempts = new List<RouterAttempt>();
        GenerationResult? lastResult = null;

        var candidates = BuildCandidates(order, request.ModelTag);
        var now = _timeProvider.GetUtcNow();
        var usable = candidates
            .Where(c => !_disabledProviders.ContainsKey(c.ProviderId) && !IsProviderCoolingDown(c.ProviderId, now))
            .ToList();
        var activeCandidates = usable
            .Where(c => !_cooldownUntilUtc.TryGetValue(CooldownKey(c.ProviderId, c.ModelTag), out var until) || until <= now)
            .ToList();

        if (activeCandidates.Count == 0)
        {
            // Try a pair that is only cooling down soon, but never one that failed permanently (unknown model or bad request).
            activeCandidates = usable
                .Where(c => !_cooldownUntilUtc.TryGetValue(CooldownKey(c.ProviderId, c.ModelTag), out var until)
                            || (until != DateTimeOffset.MaxValue && until > now))
                .ToList();
        }

        if (activeCandidates.Count == 0)
        {
            // Nothing is usable yet: make one attempt on the pair that recovers soonest so the run still
            // reports the provider's own reason instead of a generic "no provider available".
            activeCandidates = candidates
                .Where(c => !_disabledProviders.ContainsKey(c.ProviderId)
                            && !(_cooldownUntilUtc.TryGetValue(CooldownKey(c.ProviderId, c.ModelTag), out var until) && until == DateTimeOffset.MaxValue))
                .OrderBy(c => _cooldownUntilUtc.TryGetValue(CooldownKey(c.ProviderId, c.ModelTag), out var until) ? until : DateTimeOffset.MinValue)
                .ThenBy(c => c.ProviderId, StringComparer.Ordinal)
                .ThenBy(c => c.ModelTag, StringComparer.Ordinal)
                .Take(1)
                .ToList();
        }

        var exhaustedProviders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (providerId, modelTag) in activeCandidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (exhaustedProviders.Contains(providerId))
            {
                continue;
            }

            if (!_providers.TryGetValue(providerId, out var provider))
            {
                continue;
            }

            if (attempts.Count > 0)
            {
                Interlocked.Increment(ref _failoverCount);
            }

            var displayModel = string.IsNullOrWhiteSpace(modelTag) ? "default" : modelTag;
            _statusCallback?.Invoke($"ACTIVE:{providerId}|{displayModel}");

            var effectiveRequest = string.IsNullOrWhiteSpace(modelTag)
                ? request
                : request with { ModelTag = modelTag };

            var res = await provider.GenerateAsync(effectiveRequest, cancellationToken).ConfigureAwait(false);
            if (res.Success && !string.IsNullOrWhiteSpace(res.OutputJson)
                && Security.PromptSafetyFencing.ContainsDisallowedText(res.OutputJson, out var disallowedMatch))
            {
                res = res with
                {
                    Success = false,
                    ErrorCode = "GuardrailRejected",
                    ErrorMessage = $"Output rejected by safety checker ({disallowedMatch})."
                };
            }
            attempts.Add(new RouterAttempt(
                providerId,
                res.ModelTag,
                res.Success,
                res.ErrorCode,
                res.Elapsed ?? TimeSpan.Zero,
                res.InputTokens,
                res.OutputTokens));
            lastResult = res;

            if (res.InputTokens is int inTok) Interlocked.Add(ref _totalInputTokens, inTok);
            if (res.OutputTokens is int outTok) Interlocked.Add(ref _totalOutputTokens, outTok);

            if (res.Success)
            {
                Interlocked.Increment(ref _succeededRequests);
                _statusCallback?.Invoke($"SUCCESS:{providerId}|{displayModel}");
                return new RoutedGenerationResult(res, attempts);
            }

            RecordFailureCooldown(providerId, modelTag, res, _timeProvider.GetUtcNow());
            if (IsProviderWideFailure(res.ErrorCode))
            {
                // The provider itself refused (rate limit, outage): its other models share the same budget.
                exhaustedProviders.Add(providerId);
            }

            _statusCallback?.Invoke($"FAILOVER:{providerId}|{displayModel}|{DescribeFailure(res)}");
        }

        Interlocked.Increment(ref _failedRequests);
        var finalFail = lastResult ?? new GenerationResult(
            false,
            null,
            "NO_PROVIDER_AVAILABLE",
            "No configured provider succeeded for this request.",
            null,
            null,
            TimeSpan.Zero,
            "router",
            request.ModelTag ?? string.Empty);
        return new RoutedGenerationResult(finalFail, attempts);
    }

    public async Task<IReadOnlyList<RoutedGenerationResult>> ExecuteBatchAsync(
        IReadOnlyList<(GenerationRequest Request, string? TaskType)> items,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        var results = new RoutedGenerationResult[items.Count];
        using var gate = new SemaphoreSlim(_maxParallelism, _maxParallelism);
        var tasks = new Task[items.Count];

        for (var i = 0; i < items.Count; i++)
        {
            var idx = i;
            tasks[idx] = Task.Run(async () =>
            {
                await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    results[idx] = await RouteAsync(items[idx].Request, items[idx].TaskType, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    gate.Release();
                }
            }, cancellationToken);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return results;
    }

    public RouterTelemetrySnapshot GetTelemetry() => new(
        Volatile.Read(ref _totalRequests),
        Volatile.Read(ref _succeededRequests),
        Volatile.Read(ref _failedRequests),
        Volatile.Read(ref _failoverCount),
        Interlocked.Read(ref _totalInputTokens),
        Interlocked.Read(ref _totalOutputTokens));

    private IReadOnlyList<string> ResolveRoute(string? taskType)
    {
        if (!string.IsNullOrWhiteSpace(taskType) && _taskRoutes.TryGetValue(taskType, out var specific) && specific.Count > 0)
        {
            return specific;
        }
        return _defaultOrder;
    }

    private List<(string ProviderId, string ModelTag)> BuildCandidates(IReadOnlyList<string> order, string? requestedModelTag)
    {
        var list = new List<(string ProviderId, string ModelTag)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < order.Count; i++)
        {
            var providerId = order[i];
            if (!_providers.ContainsKey(providerId))
            {
                continue;
            }

            var configuredModels = _candidateModelsByProvider.TryGetValue(providerId, out var configured)
                ? configured.Where(m => !string.IsNullOrWhiteSpace(m)).Select(m => m.Trim()).ToArray()
                : Array.Empty<string>();

            var providerModels = new List<string>();
            var requested = requestedModelTag?.Trim();
            if (!string.IsNullOrWhiteSpace(requested)
                && (configuredModels.Length == 0 || configuredModels.Contains(requested, StringComparer.OrdinalIgnoreCase)))
            {
                // Only hand a model name to a provider that actually serves it: sending the document model
                // (for example a Gemini tag) to a local Ollama route fails on every first attempt.
                providerModels.Add(requested);
            }

            providerModels.AddRange(configuredModels);

            if (providerModels.Count == 0)
            {
                providerModels.Add(string.Empty);
            }

            foreach (var model in providerModels)
            {
                var key = CooldownKey(providerId, model);
                if (seen.Add(key))
                {
                    list.Add((providerId, model));
                }
            }
        }

        return list;
    }

    private void RecordFailureCooldown(string providerId, string modelTag, GenerationResult result, DateTimeOffset now)
    {
        var errorCode = result.ErrorCode;
        if (errorCode is "HTTP_401" or "HTTP_403" or "MISSING_API_KEY")
        {
            _disabledProviders[providerId] = true;
            return;
        }

        // A rejected model name never becomes valid; an oversized request does.
        if (errorCode is "HTTP_404" or "MODEL_REQUIRED"
            || (errorCode is "HTTP_400" && !IsRequestTooLarge(result)))
        {
            _cooldownUntilUtc[CooldownKey(providerId, modelTag)] = DateTimeOffset.MaxValue;
            return;
        }

        if (errorCode == "RESPONSE_TRUNCATED" || IsRequestTooLarge(result))
        {
            _cooldownUntilUtc[CooldownKey(providerId, modelTag)] = now.AddSeconds(15);
            return;
        }

        if (errorCode == "TIMEOUT")
        {
            // A provider that times out on one section times out on the next one too; bench the
            // whole provider instead of paying another full timeout for every remaining section.
            _providerCooldownUntilUtc[providerId] = now.AddMinutes(10);
            _cooldownUntilUtc[CooldownKey(providerId, modelTag)] = now.AddMinutes(10);
            return;
        }

        if (IsProviderWideFailure(errorCode))
        {
            _providerCooldownUntilUtc[providerId] = now.AddSeconds(errorCode == "HTTP_429" ? 60 : 30);
        }

        _cooldownUntilUtc[CooldownKey(providerId, modelTag)] = now.AddSeconds(90);
    }

    private bool IsProviderCoolingDown(string providerId, DateTimeOffset now) =>
        _providerCooldownUntilUtc.TryGetValue(providerId, out var until) && until > now;

    private static bool IsProviderWideFailure(string? errorCode) =>
        errorCode is "HTTP_429" or "HTTP_503" or "NETWORK_ERROR" or "TIMEOUT" or "RETRY_EXHAUSTED";

    private static bool IsRequestTooLarge(GenerationResult result) =>
        result.ErrorMessage is { } message
        && (message.Contains("too large", StringComparison.OrdinalIgnoreCase)
            || message.Contains("context length", StringComparison.OrdinalIgnoreCase)
            || message.Contains("maximum context", StringComparison.OrdinalIgnoreCase)
            || message.Contains("reduce your message", StringComparison.OrdinalIgnoreCase)
            || message.Contains("reduce the length", StringComparison.OrdinalIgnoreCase)
            || message.Contains("token limit", StringComparison.OrdinalIgnoreCase)
            || message.Contains("exceeds the maximum", StringComparison.OrdinalIgnoreCase)
            || message.Contains("max_tokens", StringComparison.OrdinalIgnoreCase)
            || message.Contains("tokens per minute", StringComparison.OrdinalIgnoreCase));

    private static string DescribeFailure(GenerationResult result)
    {
        var code = result.ErrorCode ?? "ERROR";
        if (string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            return code;
        }

        var detail = result.ErrorMessage.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (detail.Length > 200)
        {
            detail = detail[..200] + "…";
        }

        return $"{code}: {detail}";
    }

    private static string CooldownKey(string providerId, string modelTag) => $"{providerId}|{modelTag}";
}
