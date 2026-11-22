namespace AppBrief.Contracts.Pipeline;

/// <summary>
/// Kind of artifact produced by the pipeline.
/// </summary>
public enum ArtifactKind
{
    Document,
    Diagram
}

/// <summary>
/// Event notification published as soon as an artifact is ready (FR-PRG-05).
/// </summary>
public sealed class ArtifactReadyEventArgs : EventArgs
{
    public string Name { get; }
    public ArtifactKind Kind { get; }
    public bool IsNew { get; }
    public DateTimeOffset Timestamp { get; }

    public ArtifactReadyEventArgs(string name, ArtifactKind kind, bool isNew, DateTimeOffset timestamp)
    {
        Name = name;
        Kind = kind;
        IsNew = isNew;
        Timestamp = timestamp;
    }
}

/// <summary>
/// Status and throughput metrics for an active or completed step.
/// </summary>
/// <param name="StepId">Step identifier.</param>
/// <param name="Status">Current step status.</param>
/// <param name="CurrentItem">Description of the item currently being processed.</param>
/// <param name="CompletedUnits">Completed work units.</param>
/// <param name="TotalUnits">Total anticipated work units (null if indeterminate).</param>
/// <param name="Elapsed">Elapsed duration.</param>
/// <param name="EstimatedRemaining">Estimated remaining duration from measured throughput (null if insufficient samples).</param>
public sealed record StepProgressState(
    StepId StepId,
    StepStatus Status,
    string CurrentItem,
    int CompletedUnits,
    int? TotalUnits,
    TimeSpan Elapsed,
    TimeSpan? EstimatedRemaining);

/// <summary>
/// Live counters tracking pipeline work units, warnings, and AI metrics (FR-PRG-03).
/// </summary>
/// <param name="Files">Total files processed.</param>
/// <param name="Entities">Total entities extracted/analyzed.</param>
/// <param name="Warnings">Total warnings encountered.</param>
/// <param name="AiCalls">Total AI calls (Phase 2, default 0).</param>
/// <param name="CacheHits">Total cache hits (Phase 2, default 0).</param>
/// <param name="Tokens">Total tokens used (Phase 2, default 0).</param>
public sealed record PipelineLiveCounters(
    int Files = 0,
    int Entities = 0,
    int Warnings = 0,
    int AiCalls = 0,
    int CacheHits = 0,
    long Tokens = 0);

/// <summary>
/// Comprehensive, thread-safe snapshot of overall pipeline progress (FR-PRG-01, FR-PRG-02, FR-PRG-03, NFR-PRF-03).
/// </summary>
public sealed class PipelineProgressEventArgs : EventArgs
{
    public double? OverallFraction { get; }
    public int TotalKnownCompletedUnits { get; }
    public int? TotalKnownUnits { get; }
    public IReadOnlyList<StepProgressState> StepStates { get; }
    public PipelineLiveCounters Counters { get; }
    public IReadOnlyList<ArtifactReadyEventArgs> ActiveArtifacts { get; }

    public PipelineProgressEventArgs(
        double? overallFraction,
        int totalKnownCompletedUnits,
        int? totalKnownUnits,
        IReadOnlyList<StepProgressState> stepStates,
        PipelineLiveCounters counters,
        IReadOnlyList<ArtifactReadyEventArgs> activeArtifacts)
    {
        OverallFraction = overallFraction;
        TotalKnownCompletedUnits = totalKnownCompletedUnits;
        TotalKnownUnits = totalKnownUnits;
        StepStates = stepStates;
        Counters = counters;
        ActiveArtifacts = activeArtifacts;
    }
}

/// <summary>
/// Log severity levels for pipeline execution logs (FR-PRG-04).
/// </summary>
public enum LogSeverity
{
    Debug,
    Information,
    Warning,
    Error
}

/// <summary>
/// Represents a structured, secret-masked entry in the pipeline run log (FR-PRG-04, FR-SEC-05).
/// </summary>
/// <param name="SequenceNumber">Monotonically increasing sequence number.</param>
/// <param name="Timestamp">Time the event occurred.</param>
/// <param name="Stage">Stage or step name.</param>
/// <param name="Severity">Log severity level.</param>
/// <param name="Message">Secret-masked message text.</param>
public sealed record RunLogEntry(
    long SequenceNumber,
    DateTimeOffset Timestamp,
    string Stage,
    LogSeverity Severity,
    string Message);
