namespace AppBrief.Contracts.Pipeline;

/// <summary>
/// Persisted state and metadata for a pipeline run.
/// </summary>
/// <param name="RunId">Unique run identifier.</param>
/// <param name="PlanHash">Deterministic hash of the execution plan.</param>
/// <param name="SerializedPlanJson">Serialized JSON of the RunPlan.</param>
/// <param name="Status">Overall status of the run.</param>
/// <param name="CreatedAtUtc">Creation timestamp in UTC.</param>
/// <param name="UpdatedAtUtc">Last updated timestamp in UTC.</param>
public sealed record PersistedRun(
    RunId RunId,
    string PlanHash,
    string SerializedPlanJson,
    RunStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Persisted status of an individual step in a run.
/// </summary>
/// <param name="RunId">Run identifier.</param>
/// <param name="StepId">Step identifier.</param>
/// <param name="Status">Step status.</param>
/// <param name="StartedAtUtc">Optional start timestamp in UTC.</param>
/// <param name="FinishedAtUtc">Optional completion timestamp in UTC.</param>
/// <param name="Diagnostic">Actionable diagnostic or skip reason, if any.</param>
public sealed record PersistedStep(
    RunId RunId,
    StepId StepId,
    StepStatus Status,
    DateTimeOffset? StartedAtUtc = null,
    DateTimeOffset? FinishedAtUtc = null,
    string? Diagnostic = null);

/// <summary>
/// Persisted status and execution record of an individual work unit.
/// </summary>
/// <param name="RunId">Run identifier.</param>
/// <param name="StepId">Step identifier.</param>
/// <param name="UnitKey">Stable work unit key.</param>
/// <param name="Status">Work status.</param>
/// <param name="Attempt">Execution attempt counter (1-based).</param>
/// <param name="Diagnostic">Actionable error or warning diagnostic, if any.</param>
/// <param name="CompletedAtUtc">Completion timestamp in UTC.</param>
public sealed record PersistedUnit(
    RunId RunId,
    StepId StepId,
    string UnitKey,
    WorkStatus Status,
    int Attempt,
    string? Diagnostic = null,
    DateTimeOffset? CompletedAtUtc = null);

/// <summary>
/// Active workspace run lock lease (FR-REC-02, SRS 18.8).
/// Disposing the lock releases the workspace run reservation.
/// </summary>
public interface IWorkspaceRunLock : IAsyncDisposable, IDisposable
{
    RunId RunId { get; }
    string WorkspaceRoot { get; }
}

/// <summary>
/// Durable repository for storing, updating, and querying run plans, steps, and work units (NFR-REL-01, NFR-REL-04, FR-REC-02).
/// </summary>
public interface IRunStateStore : IAsyncDisposable, IDisposable
{
    /// <summary>
    /// Attempts to acquire an exclusive execution lock on the workspace for a run.
    /// Returns null if another run is currently holding the lock.
    /// </summary>
    ValueTask<IWorkspaceRunLock?> TryAcquireWorkspaceLockAsync(
        RunId runId,
        string workspaceRoot,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists or updates the run record.
    /// </summary>
    ValueTask SaveRunAsync(PersistedRun run, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a persisted run record by ID, or null if not found.
    /// </summary>
    ValueTask<PersistedRun?> GetRunAsync(RunId runId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all runs matching one or more statuses.
    /// </summary>
    ValueTask<IReadOnlyList<PersistedRun>> GetRunsByStatusAsync(
        IEnumerable<RunStatus> statuses,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists or updates the status of a step.
    /// </summary>
    ValueTask SaveStepAsync(PersistedStep step, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all step records for a run ordered deterministically by step ID.
    /// </summary>
    ValueTask<IReadOnlyList<PersistedStep>> GetStepsAsync(RunId runId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists or updates the status of a work unit.
    /// </summary>
    ValueTask SaveUnitAsync(PersistedUnit unit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all unit records for a specific step in a run, ordered by unit key.
    /// </summary>
    ValueTask<IReadOnlyList<PersistedUnit>> GetUnitsAsync(
        RunId runId,
        StepId stepId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all unit records for a run, ordered by step ID and unit key.
    /// </summary>
    ValueTask<IReadOnlyList<PersistedUnit>> GetAllUnitsAsync(RunId runId, CancellationToken cancellationToken = default);
}
