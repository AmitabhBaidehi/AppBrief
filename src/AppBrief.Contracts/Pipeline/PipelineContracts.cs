namespace AppBrief.Contracts.Pipeline;

/// <summary>
/// Architectural pipeline layers of AppBrief (Section 4).
/// </summary>
public enum PipelineLayer
{
    /// <summary>
    /// L0: Inventory discovery (files, projects, database objects).
    /// </summary>
    L0Inventory,

    /// <summary>
    /// L1: Fact extraction into the Fact Store.
    /// </summary>
    L1FactExtraction,

    /// <summary>
    /// L2: Deterministic graph analysis (layers, features, call graphs, rules).
    /// </summary>
    L2Analysis,

    /// <summary>
    /// L3: Narrative authoring and section composition.
    /// </summary>
    L3Writing,

    /// <summary>
    /// L4: Fact verification, secret masking, and quality scoring.
    /// </summary>
    L4Verification
}

/// <summary>
/// Execution status of a pipeline stage or individual work unit.
/// </summary>
public enum WorkStatus
{
    /// <summary>
    /// Queued for execution.
    /// </summary>
    Queued,

    /// <summary>
    /// Currently running.
    /// </summary>
    Running,

    /// <summary>
    /// Completed successfully.
    /// </summary>
    Done,

    /// <summary>
    /// Completed with one or more warnings.
    /// </summary>
    Warning,

    /// <summary>
    /// Failed with an unrecoverable error.
    /// </summary>
    Failed,

    /// <summary>
    /// Intentionally skipped (e.g. unsupported dependency or user exclusion).
    /// </summary>
    Skipped,

    /// <summary>
    /// Cancelled by user action.
    /// </summary>
    Cancelled,

    /// <summary>
    /// Planned but not executed or verified.
    /// </summary>
    NotVerified
}

/// <summary>
/// Snapshot of progress for an active analysis or generation run.
/// </summary>
/// <param name="StageName">Name of the active stage.</param>
/// <param name="CompletedUnits">Count of completed discrete work units.</param>
/// <param name="TotalUnits">Total anticipated work units.</param>
/// <param name="CurrentItem">Description of the item currently being processed.</param>
public sealed record RunProgressSnapshot(
    string StageName,
    int CompletedUnits,
    int TotalUnits,
    string CurrentItem);

/// <summary>
/// Reporter for tracking progress using real work units, never timers (FR-PRG-01).
/// </summary>
public interface IRunProgressReporter
{
    /// <summary>
    /// Reports progress update for the active stage.
    /// </summary>
    /// <param name="snapshot">Snapshot of current progress.</param>
    void ReportProgress(RunProgressSnapshot snapshot);
}

/// <summary>
/// Represents an executable stage in the AppBrief processing pipeline.
/// </summary>
public interface IPipelineStage
{
    /// <summary>
    /// Name of the pipeline stage.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Pipeline layer to which this stage belongs.
    /// </summary>
    PipelineLayer Layer { get; }

    /// <summary>
    /// Executes the stage logic.
    /// </summary>
    /// <param name="progress">Reporter for publishing completed work units.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default);
}
