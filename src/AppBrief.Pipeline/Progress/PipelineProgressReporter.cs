using System.Collections.Concurrent;
using AppBrief.Contracts.Pipeline;

namespace AppBrief.Pipeline.Progress;

/// <summary>
/// Thread-safe implementation of IRunProgressReporter tracking discrete work units, throughput ETA,
/// live counters, coalesced snapshots, and artifact publication events (FR-PRG-01, FR-PRG-02, FR-PRG-03, FR-PRG-05, NFR-PRF-03).
/// </summary>
public sealed class PipelineProgressReporter : IRunProgressReporter
{
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, StepProgressMutable> _stepProgress = new(StringComparer.Ordinal);
    private readonly ConcurrentBag<ArtifactReadyEventArgs> _artifacts = new();
    private readonly object _snapshotLock = new();

    private int _files;
    private int _entities;
    private int _warnings;
    private int _aiCalls;
    private int _cacheHits;
    private long _tokens;

    private long _lastSnapshotTimestamp;
    private bool _hasEmittedInitialSnapshot;

    // Coalescing limits: at most 10 snapshots/sec (100ms throttle)
    private readonly TimeSpan _minSnapshotInterval = TimeSpan.FromMilliseconds(100);

    public event EventHandler<PipelineProgressEventArgs>? SnapshotEmitted;
    public event EventHandler<ArtifactReadyEventArgs>? ArtifactReady;

    private sealed class StepProgressMutable
    {
        public StepId StepId { get; set; }
        public StepStatus Status { get; set; } = StepStatus.Queued;
        public string CurrentItem { get; set; } = string.Empty;
        public int CompletedUnits { get; set; }
        public int? TotalUnits { get; set; }
        public long StartTimestamp { get; set; }
        public List<(long Timestamp, int CompletedCount)> ThroughputSamples { get; } = new();
    }

    public PipelineProgressReporter(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _lastSnapshotTimestamp = _timeProvider.GetTimestamp();

        // Initialize Phase 2 counters to 0 to satisfy CS0649
        _aiCalls = 0;
        _cacheHits = 0;
        _tokens = 0;
    }

    /// <summary>
    /// Registers planned steps so they appear in progress tracking immediately.
    /// </summary>
    public void RegisterSteps(IEnumerable<PlanStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        foreach (var step in steps)
        {
            _stepProgress[step.Id.Value] = new StepProgressMutable
            {
                StepId = step.Id,
                Status = StepStatus.Queued,
                StartTimestamp = _timeProvider.GetTimestamp()
            };
        }
    }

    /// <summary>
    /// Updates live counters atomically (FR-PRG-03).
    /// </summary>
    public void IncrementCounters(int files = 0, int entities = 0, int warnings = 0)
    {
        if (files > 0) Interlocked.Add(ref _files, files);
        if (entities > 0) Interlocked.Add(ref _entities, entities);
        if (warnings > 0) Interlocked.Add(ref _warnings, warnings);
    }

    /// <summary>
    /// Sets Phase 2 live counters if active (FR-PRG-03).
    /// </summary>
    public void IncrementAiCounters(int aiCalls = 0, int cacheHits = 0, long tokens = 0)
    {
        if (aiCalls > 0) Interlocked.Add(ref _aiCalls, aiCalls);
        if (cacheHits > 0) Interlocked.Add(ref _cacheHits, cacheHits);
        if (tokens > 0) Interlocked.Add(ref _tokens, tokens);
    }

    /// <summary>
    /// Publishes an artifact ready notification (FR-PRG-05).
    /// </summary>
    public void EmitArtifactReady(string name, ArtifactKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var readyEvent = new ArtifactReadyEventArgs(
            name,
            kind,
            isNew: true,
            _timeProvider.GetUtcNow());

        _artifacts.Add(readyEvent);
        ArtifactReady?.Invoke(this, readyEvent);
    }

    /// <summary>
    /// Standard IRunProgressReporter callback.
    /// </summary>
    public void ReportProgress(RunProgressSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var mutable = _stepProgress.GetOrAdd(snapshot.StageName, key => new StepProgressMutable
        {
            StepId = new StepId(key),
            StartTimestamp = _timeProvider.GetTimestamp()
        });

        lock (mutable)
        {
            mutable.Status = StepStatus.Running;
            mutable.CurrentItem = snapshot.CurrentItem;
            mutable.CompletedUnits = snapshot.CompletedUnits;
            mutable.TotalUnits = snapshot.TotalUnits > 0 ? snapshot.TotalUnits : null;

            // Record throughput sample for sliding-window ETA calculation
            var now = _timeProvider.GetTimestamp();
            mutable.ThroughputSamples.Add((now, snapshot.CompletedUnits));

            // Keep only samples from last 10 seconds or last 30 samples
            while (mutable.ThroughputSamples.Count > 30)
            {
                mutable.ThroughputSamples.RemoveAt(0);
            }
        }

        TryEmitCoalescedSnapshot();
    }

    /// <summary>
    /// Explicitly updates step status (e.g. Done, Warning, Failed, Skipped).
    /// </summary>
    public void UpdateStepStatus(StepId stepId, StepStatus status)
    {
        var mutable = _stepProgress.GetOrAdd(stepId.Value, key => new StepProgressMutable
        {
            StepId = stepId,
            StartTimestamp = _timeProvider.GetTimestamp()
        });

        lock (mutable)
        {
            mutable.Status = status;
        }

        TryEmitCoalescedSnapshot(force: true);
    }

    /// <summary>
    /// Generates a complete progress snapshot on demand (thread-safe, does not block callers).
    /// </summary>
    public PipelineProgressEventArgs GetCurrentSnapshot()
    {
        lock (_snapshotLock)
        {
            return BuildSnapshot();
        }
    }

    private void TryEmitCoalescedSnapshot(bool force = false)
    {
        var now = _timeProvider.GetTimestamp();
        var elapsedSinceLast = _timeProvider.GetElapsedTime(_lastSnapshotTimestamp, now);

        if (force || !_hasEmittedInitialSnapshot || elapsedSinceLast >= _minSnapshotInterval)
        {
            lock (_snapshotLock)
            {
                _hasEmittedInitialSnapshot = true;
                var snapshot = BuildSnapshot();
                _lastSnapshotTimestamp = now;
                SnapshotEmitted?.Invoke(this, snapshot);
            }
        }
    }

    private PipelineProgressEventArgs BuildSnapshot()
    {
        var stepStates = new List<StepProgressState>();
        int totalCompleted = 0;
        int? totalAnticipated = 0;
        bool anyIndeterminate = false;

        var orderedKeys = _stepProgress.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

        foreach (var key in orderedKeys)
        {
            var m = _stepProgress[key];
            lock (m)
            {
                var elapsed = _timeProvider.GetElapsedTime(m.StartTimestamp);
                TimeSpan? eta = CalculateEta(m, elapsed);

                stepStates.Add(new StepProgressState(
                    m.StepId,
                    m.Status,
                    m.CurrentItem,
                    m.CompletedUnits,
                    m.TotalUnits,
                    elapsed,
                    eta));

                totalCompleted += m.CompletedUnits;
                if (m.TotalUnits.HasValue)
                {
                    totalAnticipated += m.TotalUnits.Value;
                }
                else
                {
                    anyIndeterminate = true;
                }
            }
        }

        double? overallFraction = null;
        if (!anyIndeterminate && totalAnticipated > 0)
        {
            overallFraction = Math.Clamp((double)totalCompleted / totalAnticipated.Value, 0.0, 1.0);
        }

        var liveCounters = new PipelineLiveCounters(
            Files: Volatile.Read(ref _files),
            Entities: Volatile.Read(ref _entities),
            Warnings: Volatile.Read(ref _warnings),
            AiCalls: Volatile.Read(ref _aiCalls),
            CacheHits: Volatile.Read(ref _cacheHits),
            Tokens: Volatile.Read(ref _tokens));

        var artifactsList = _artifacts.OrderBy(a => a.Timestamp).ToList();

        return new PipelineProgressEventArgs(
            overallFraction,
            totalCompleted,
            anyIndeterminate ? null : totalAnticipated,
            stepStates,
            liveCounters,
            artifactsList);
    }

    private TimeSpan? CalculateEta(StepProgressMutable mutable, TimeSpan elapsed)
    {
        if (!mutable.TotalUnits.HasValue || mutable.TotalUnits.Value <= 0)
        {
            return null;
        }

        int remainingUnits = mutable.TotalUnits.Value - mutable.CompletedUnits;
        if (remainingUnits <= 0)
        {
            return TimeSpan.Zero;
        }

        // Need at least 2 samples to calculate throughput rate
        if (mutable.ThroughputSamples.Count < 2)
        {
            return null;
        }

        var first = mutable.ThroughputSamples[0];
        var last = mutable.ThroughputSamples[^1];

        var sampleDuration = _timeProvider.GetElapsedTime(first.Timestamp, last.Timestamp);
        int unitsDoneInSample = last.CompletedCount - first.CompletedCount;

        if (sampleDuration <= TimeSpan.Zero || unitsDoneInSample <= 0)
        {
            return null;
        }

        double unitsPerSecond = unitsDoneInSample / sampleDuration.TotalSeconds;
        if (unitsPerSecond <= 0.0001)
        {
            return null;
        }

        double remainingSeconds = remainingUnits / unitsPerSecond;
        return TimeSpan.FromSeconds(remainingSeconds);
    }
}
