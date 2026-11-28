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
        int maxParallelism = 2)
    {
        _providers = providers ?? throw new ArgumentNullException(nameof(providers));
        _defaultOrder = defaultOrder ?? throw new ArgumentNullException(nameof(defaultOrder));
        _taskRoutes = taskRoutes ?? new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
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

        foreach (var providerId in order)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_providers.TryGetValue(providerId, out var provider))
            {
                continue;
            }

            if (attempts.Count > 0)
            {
                Interlocked.Increment(ref _failoverCount);
            }

            var res = await provider.GenerateAsync(request, cancellationToken).ConfigureAwait(false);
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
                return new RoutedGenerationResult(res, attempts);
            }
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
}
