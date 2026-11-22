namespace AppBrief.Contracts.Pipeline;

/// <summary>
/// Strongly-typed identifier for an execution run.
/// </summary>
/// <param name="Value">Unique string value representing the run.</param>
public readonly record struct RunId(string Value)
{
    public override string ToString() => Value;

    public static implicit operator string(RunId id) => id.Value;
    public static implicit operator RunId(string value) => new(value);

    public static RunId FromString(string value) => new(value);
    public string ToStringValue() => Value;
}

/// <summary>
/// Strongly-typed identifier for a discrete plan step.
/// </summary>
/// <param name="Value">Unique string value representing the plan step.</param>
public readonly record struct StepId(string Value)
{
    public override string ToString() => Value;

    public static implicit operator string(StepId id) => id.Value;
    public static implicit operator StepId(string value) => new(value);

    public static StepId FromString(string value) => new(value);
    public string ToStringValue() => Value;
}

/// <summary>
/// Strongly-typed identifier for a pipeline stage.
/// </summary>
/// <param name="Value">Unique string value representing the stage.</param>
public readonly record struct StageId(string Value)
{
    public override string ToString() => Value;

    public static implicit operator string(StageId id) => id.Value;
    public static implicit operator StageId(string value) => new(value);

    public static StageId FromString(string value) => new(value);
    public string ToStringValue() => Value;
}

/// <summary>
/// Status of an individual step in the plan.
/// </summary>
public enum StepStatus
{
    Queued,
    Running,
    Done,
    Warning,
    Failed,
    Skipped,
    Cancelled
}

/// <summary>
/// Overall execution status of a pipeline run.
/// </summary>
public enum RunStatus
{
    Queued,
    Running,
    Completed,
    CompletedWithFailures,
    Failed,
    Cancelled,
    Paused,
    Interrupted
}

/// <summary>
/// Represents a discrete step within an execution plan (FR-GEN-07).
/// </summary>
/// <param name="Id">Unique step identifier.</param>
/// <param name="StageId">Identifier of the stage this step invokes.</param>
/// <param name="Layer">Pipeline architectural layer (L0..L4).</param>
/// <param name="DependsOn">List of step IDs this step depends upon.</param>
/// <param name="IsDependencyOnly">True if step was included solely to satisfy dependencies of requested steps (FR-GEN-02).</param>
public sealed record PlanStep(
    StepId Id,
    StageId StageId,
    PipelineLayer Layer,
    IReadOnlyList<StepId> DependsOn,
    bool IsDependencyOnly = false);

/// <summary>
/// Immutable plan of steps and parallel execution waves for a run (FR-GEN-07).
/// </summary>
/// <param name="RunId">Unique run identifier.</param>
/// <param name="Steps">Topologically sorted, deterministically ordered steps.</param>
/// <param name="Waves">Parallel execution waves (each wave contains independent step IDs).</param>
public sealed record RunPlan(
    RunId RunId,
    IReadOnlyList<PlanStep> Steps,
    IReadOnlyList<IReadOnlyList<StepId>> Waves);
