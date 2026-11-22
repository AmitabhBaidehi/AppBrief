using System.Collections.Concurrent;
using AppBrief.Contracts.Pipeline;

namespace AppBrief.Pipeline.Engine;

/// <summary>
/// Options controlling the execution behavior of the pipeline engine.
/// </summary>
public sealed record PipelineEngineOptions(
    int? MaxDegreeOfParallelism = null,
    TimeProvider? TimeProvider = null)
{
    public int EffectiveMaxDegreeOfParallelism =>
        MaxDegreeOfParallelism.HasValue && MaxDegreeOfParallelism.Value > 0
            ? MaxDegreeOfParallelism.Value
            : Math.Min(4, Math.Max(1, Environment.ProcessorCount));

    public TimeProvider EffectiveTimeProvider => TimeProvider ?? TimeProvider.System;
}

/// <summary>
/// Executes a RunPlan with bounded concurrency, failure isolation, and deterministic ordering (FR-GEN-07, NFR-REL-02, NFR-REL-03).
/// </summary>
public sealed class PipelineEngine
{
    private readonly IReadOnlyDictionary<StageId, IPipelineStage> _stages;
    private readonly PipelineEngineOptions _options;
    private readonly TimeProvider _timeProvider;

    public PipelineEngine(
        IEnumerable<IPipelineStage> stages,
        PipelineEngineOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stages);
        _options = options ?? new PipelineEngineOptions();
        _timeProvider = _options.EffectiveTimeProvider;

        var stageMap = new Dictionary<StageId, IPipelineStage>();
        foreach (var stage in stages)
        {
            var id = new StageId(stage.Name);
            stageMap[id] = stage;
        }
        _stages = stageMap;
    }

    /// <summary>
    /// Executes the provided RunPlan deterministically.
    /// </summary>
    public async ValueTask<RunExecutionResult> ExecuteAsync(
        RunPlan plan,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(progress);

        var startTime = _timeProvider.GetTimestamp();
        var stepStatuses = new ConcurrentDictionary<StepId, StepStatus>();
        var stepResults = new ConcurrentDictionary<StepId, StepExecutionResult>();

        // Initialize all steps as Queued
        foreach (var step in plan.Steps)
        {
            stepStatuses[step.Id] = StepStatus.Queued;
        }

        using var semaphore = new SemaphoreSlim(_options.EffectiveMaxDegreeOfParallelism, _options.EffectiveMaxDegreeOfParallelism);

        // Execute wave by wave
        // Steps in wave W depend only on steps in waves < W.
        // Independent steps within wave W can run concurrently up to MaxDegreeOfParallelism.
        foreach (var wave in plan.Waves)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                // Mark remaining steps as Cancelled
                foreach (var s in plan.Steps)
                {
                    if (!stepResults.ContainsKey(s.Id))
                    {
                        stepStatuses[s.Id] = StepStatus.Cancelled;
                        stepResults[s.Id] = new StepExecutionResult(
                            s.Id,
                            StepStatus.Cancelled,
                            Array.Empty<WorkUnitResult>(),
                            TimeSpan.Zero,
                            "Run was cancelled by user request.");
                    }
                }
                break;
            }

            var waveTasks = new List<Task>();

            foreach (var stepId in wave)
            {
                var step = plan.Steps.First(s => s.Id == stepId);

                // Check dependencies
                bool hasFailedDependency = false;
                string? failedDepName = null;

                foreach (var depId in step.DependsOn)
                {
                    if (stepStatuses.TryGetValue(depId, out var depStatus))
                    {
                        if (depStatus == StepStatus.Failed || depStatus == StepStatus.Skipped || depStatus == StepStatus.Cancelled)
                        {
                            hasFailedDependency = true;
                            failedDepName = depId.Value;
                            break;
                        }
                    }
                }

                if (hasFailedDependency)
                {
                    var reason = $"Dependency '{failedDepName}' failed, was skipped, or cancelled.";
                    stepStatuses[step.Id] = StepStatus.Skipped;
                    stepResults[step.Id] = new StepExecutionResult(
                        step.Id,
                        StepStatus.Skipped,
                        Array.Empty<WorkUnitResult>(),
                        TimeSpan.Zero,
                        reason);
                    continue;
                }

                // Launch step execution under concurrency semaphore
                waveTasks.Add(Task.Run(async () =>
                {
                    await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        var result = await ExecuteStepAsync(step, progress, cancellationToken).ConfigureAwait(false);
                        stepStatuses[step.Id] = result.Status;
                        stepResults[step.Id] = result;
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }, cancellationToken));
            }

            try
            {
                await Task.WhenAll(waveTasks).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Mark all remaining unstarted/unfinished steps as Cancelled
                foreach (var s in plan.Steps)
                {
                    if (!stepResults.ContainsKey(s.Id))
                    {
                        stepStatuses[s.Id] = StepStatus.Cancelled;
                        stepResults[s.Id] = new StepExecutionResult(
                            s.Id,
                            StepStatus.Cancelled,
                            Array.Empty<WorkUnitResult>(),
                            TimeSpan.Zero,
                            "Execution cancelled.");
                    }
                }
                break;
            }
        }

        var totalDuration = _timeProvider.GetElapsedTime(startTime);

        // Compute overall RunStatus
        var allResults = plan.Steps.Select(s => stepResults[s.Id]).ToList();

        RunStatus overallStatus;
        if (allResults.Any(r => r.Status == StepStatus.Cancelled))
        {
            overallStatus = RunStatus.Cancelled;
        }
        else if (allResults.All(r => r.Status == StepStatus.Done))
        {
            overallStatus = RunStatus.Completed;
        }
        else if (allResults.Any(r => r.Status == StepStatus.Failed))
        {
            overallStatus = RunStatus.Failed;
        }
        else if (allResults.Any(r => r.Status == StepStatus.Warning || r.Status == StepStatus.Skipped))
        {
            overallStatus = RunStatus.CompletedWithFailures;
        }
        else
        {
            overallStatus = RunStatus.Completed;
        }

        return new RunExecutionResult(
            plan.RunId,
            overallStatus,
            allResults,
            totalDuration);
    }

    private async ValueTask<StepExecutionResult> ExecuteStepAsync(
        PlanStep step,
        IRunProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var stepStartTime = _timeProvider.GetTimestamp();

        if (!_stages.TryGetValue(step.StageId, out var stage))
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            return new StepExecutionResult(
                step.Id,
                StepStatus.Failed,
                Array.Empty<WorkUnitResult>(),
                duration,
                $"Stage implementation '{step.StageId.Value}' was not found in registered stages.");
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return new StepExecutionResult(
                step.Id,
                StepStatus.Cancelled,
                Array.Empty<WorkUnitResult>(),
                TimeSpan.Zero,
                "Cancelled before start.");
        }

        // Check if stage is an IWorkUnitStage
        if (stage is IWorkUnitStage workUnitStage)
        {
            return await ExecuteWorkUnitStageAsync(step, workUnitStage, progress, stepStartTime, cancellationToken).ConfigureAwait(false);
        }

        // Standard monolithic IPipelineStage
        try
        {
            var status = await stage.ExecuteAsync(progress, cancellationToken).ConfigureAwait(false);
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            var stepStatus = status switch
            {
                WorkStatus.Done => StepStatus.Done,
                WorkStatus.Warning => StepStatus.Warning,
                WorkStatus.Failed => StepStatus.Failed,
                WorkStatus.Skipped => StepStatus.Skipped,
                WorkStatus.Cancelled => StepStatus.Cancelled,
                _ => StepStatus.Done
            };

            return new StepExecutionResult(
                step.Id,
                stepStatus,
                Array.Empty<WorkUnitResult>(),
                duration);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            return new StepExecutionResult(
                step.Id,
                StepStatus.Cancelled,
                Array.Empty<WorkUnitResult>(),
                duration,
                "Stage execution was cancelled.");
        }
        catch (Exception ex) when (IsRecoverable(ex))
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            return new StepExecutionResult(
                step.Id,
                StepStatus.Failed,
                Array.Empty<WorkUnitResult>(),
                duration,
                $"Stage execution failed: {ex.Message}");
        }
    }

    private async ValueTask<StepExecutionResult> ExecuteWorkUnitStageAsync(
        PlanStep step,
        IWorkUnitStage stage,
        IRunProgressReporter progress,
        long stepStartTime,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> units;
        try
        {
            units = await stage.GetWorkUnitsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            return new StepExecutionResult(step.Id, StepStatus.Cancelled, Array.Empty<WorkUnitResult>(), duration, "Cancelled.");
        }
        catch (Exception ex) when (IsRecoverable(ex))
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            return new StepExecutionResult(
                step.Id,
                StepStatus.Failed,
                Array.Empty<WorkUnitResult>(),
                duration,
                $"Failed to discover work units for stage '{stage.Name}': {ex.Message}");
        }

        var unitResults = new List<WorkUnitResult>();
        int failedUnits = 0;
        int warningUnits = 0;

        foreach (var unit in units)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Cancelled, "Cancelled."));
                continue;
            }

            try
            {
                var unitResult = await stage.ExecuteUnitAsync(unit, progress, cancellationToken).ConfigureAwait(false);
                unitResults.Add(unitResult);

                if (unitResult.Status == WorkStatus.Failed)
                {
                    failedUnits++;
                }
                else if (unitResult.Status == WorkStatus.Warning)
                {
                    warningUnits++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Cancelled, "Cancelled during execution."));
                break;
            }
            catch (Exception ex) when (IsRecoverable(ex))
            {
                failedUnits++;
                unitResults.Add(new WorkUnitResult(
                    unit,
                    WorkStatus.Failed,
                    $"Unit '{unit}' failed with exception: {ex.Message}"));
            }
        }

        var totalStepDuration = _timeProvider.GetElapsedTime(stepStartTime);

        StepStatus finalStepStatus;
        if (cancellationToken.IsCancellationRequested)
        {
            finalStepStatus = StepStatus.Cancelled;
        }
        else if (failedUnits > 0 && failedUnits == units.Count)
        {
            finalStepStatus = StepStatus.Failed;
        }
        else if (failedUnits > 0 || warningUnits > 0)
        {
            finalStepStatus = StepStatus.Warning;
        }
        else
        {
            finalStepStatus = StepStatus.Done;
        }

        return new StepExecutionResult(
            step.Id,
            finalStepStatus,
            unitResults,
            totalStepDuration,
            failedUnits > 0 ? $"{failedUnits} of {units.Count} work units failed." : null);
    }

    private static bool IsRecoverable(Exception ex)
    {
        return ex is not OutOfMemoryException
            and not StackOverflowException
            and not AccessViolationException;
    }
}
