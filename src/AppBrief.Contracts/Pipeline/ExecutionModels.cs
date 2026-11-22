namespace AppBrief.Contracts.Pipeline;

/// <summary>
/// Execution outcome of a discrete work unit within a stage.
/// </summary>
/// <param name="UnitKey">Unique, stable key of the work unit.</param>
/// <param name="Status">Work status outcome.</param>
/// <param name="ErrorMessage">Actionable diagnostic message if failed or warning, otherwise null.</param>
public sealed record WorkUnitResult(
    string UnitKey,
    WorkStatus Status,
    string? ErrorMessage = null);

/// <summary>
/// Stage that processes a discrete collection of work units with failure isolation (NFR-REL-02).
/// </summary>
public interface IWorkUnitStage : IPipelineStage
{
    /// <summary>
    /// Gets the sequence of stable work unit keys to be processed by this stage.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a single discrete work unit.
    /// </summary>
    /// <param name="unitKey">Stable key of the work unit.</param>
    /// <param name="progress">Progress reporter for publishing item descriptions.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask<WorkUnitResult> ExecuteUnitAsync(
        string unitKey,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of executing a discrete plan step.
/// </summary>
/// <param name="StepId">Step identifier.</param>
/// <param name="Status">Final step status.</param>
/// <param name="UnitResults">Individual work unit results.</param>
/// <param name="Duration">Execution duration.</param>
/// <param name="SkipReason">Reason for skipping if skipped.</param>
public sealed record StepExecutionResult(
    StepId StepId,
    StepStatus Status,
    IReadOnlyList<WorkUnitResult> UnitResults,
    TimeSpan Duration,
    string? SkipReason = null);

/// <summary>
/// Overall result of executing a pipeline run plan.
/// </summary>
/// <param name="RunId">Unique run identifier.</param>
/// <param name="Status">Final overall run status.</param>
/// <param name="StepResults">Ordered results for every step in the plan.</param>
/// <param name="TotalDuration">Total run duration.</param>
public sealed record RunExecutionResult(
    RunId RunId,
    RunStatus Status,
    IReadOnlyList<StepExecutionResult> StepResults,
    TimeSpan TotalDuration);
