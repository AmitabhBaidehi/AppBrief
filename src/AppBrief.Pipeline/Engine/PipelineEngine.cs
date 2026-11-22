using System.Collections.Concurrent;
using System.Text.Json;
using AppBrief.Contracts.Pipeline;

namespace AppBrief.Pipeline.Engine;

/// <summary>
/// Options controlling the execution behavior of the pipeline engine.
/// </summary>
/// <param name="MaxDegreeOfParallelism">Maximum concurrent stages/steps executed in parallel.</param>
/// <param name="TimeProvider">Injected time provider for deterministic clock and elapsed measurements.</param>
/// <param name="RunStateStore">Optional persistent state store for crash recovery, pausing, and checkpoints.</param>
/// <param name="WorkspaceRoot">Optional workspace root path for workspace run locking.</param>
/// <param name="RetryFailedUnits">When resuming, whether to re-attempt failed units (default false).</param>
public sealed record PipelineEngineOptions(
    int? MaxDegreeOfParallelism = null,
    TimeProvider? TimeProvider = null,
    IRunStateStore? RunStateStore = null,
    string? WorkspaceRoot = null,
    bool RetryFailedUnits = false)
{
    public int EffectiveMaxDegreeOfParallelism =>
        MaxDegreeOfParallelism.HasValue && MaxDegreeOfParallelism.Value > 0
            ? MaxDegreeOfParallelism.Value
            : Math.Min(4, Math.Max(1, Environment.ProcessorCount));

    public TimeProvider EffectiveTimeProvider => TimeProvider ?? TimeProvider.System;
}

/// <summary>
/// Details of an interrupted run discovered during startup crash recovery (FR-REC-02, AT-05).
/// </summary>
public sealed record InterruptedRunSummary(
    RunId RunId,
    RunStatus PreviousStatus,
    IReadOnlyList<StepId> CompletedSteps,
    IReadOnlyList<StepId> ResumableSteps,
    IReadOnlyList<StepId> FailedSteps);

/// <summary>
/// Controller for requesting a cooperative pause at work unit boundaries (FR-GEN-08, FR-PRG-06).
/// </summary>
public sealed class PipelinePauseTokenSource
{
    private volatile bool _isPauseRequested;

    public bool IsPauseRequested => _isPauseRequested;

    public void RequestPause()
    {
        _isPauseRequested = true;
    }
}

/// <summary>
/// Executes a RunPlan with bounded concurrency, failure isolation, deterministic ordering,
/// durable checkpointing, pause/resume/cancel, and crash recovery (FR-GEN-07, FR-GEN-08, FR-PRG-06, NFR-REL-01, NFR-REL-02, NFR-REL-03, NFR-REL-04, FR-REC-02, AT-05).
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
    /// Recovers runs left in Running or Pausing state from a previous session or crash (FR-REC-02, AT-05).
    /// </summary>
    public async ValueTask<IReadOnlyList<InterruptedRunSummary>> RecoverInterruptedRunsAsync(
        CancellationToken cancellationToken = default)
    {
        if (_options.RunStateStore == null) return Array.Empty<InterruptedRunSummary>();

        var interrupted = new List<InterruptedRunSummary>();
        var activeRuns = await _options.RunStateStore.GetRunsByStatusAsync(
            new[] { RunStatus.Running, RunStatus.Queued },
            cancellationToken).ConfigureAwait(false);

        foreach (var run in activeRuns)
        {
            var steps = await _options.RunStateStore.GetStepsAsync(run.RunId, cancellationToken).ConfigureAwait(false);
            var completed = new List<StepId>();
            var resumable = new List<StepId>();
            var failed = new List<StepId>();

            foreach (var step in steps)
            {
                if (step.Status == StepStatus.Done)
                {
                    completed.Add(step.StepId);
                }
                else if (step.Status == StepStatus.Failed)
                {
                    failed.Add(step.StepId);
                }
                else
                {
                    resumable.Add(step.StepId);
                }
            }

            var updatedRun = run with
            {
                Status = RunStatus.Interrupted,
                UpdatedAtUtc = _timeProvider.GetUtcNow()
            };
            await _options.RunStateStore.SaveRunAsync(updatedRun, cancellationToken).ConfigureAwait(false);

            interrupted.Add(new InterruptedRunSummary(run.RunId, run.Status, completed, resumable, failed));
        }

        return interrupted;
    }

    /// <summary>
    /// Executes the provided RunPlan deterministically with optional pause token.
    /// </summary>
    public async ValueTask<RunExecutionResult> ExecuteAsync(
        RunPlan plan,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteInternalAsync(plan, progress, pauseToken: null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Executes the provided RunPlan with cooperative pause support (FR-GEN-08, FR-PRG-06).
    /// </summary>
    public async ValueTask<RunExecutionResult> ExecuteAsync(
        RunPlan plan,
        IRunProgressReporter progress,
        PipelinePauseTokenSource pauseToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pauseToken);
        return await ExecuteInternalAsync(plan, progress, pauseToken, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Resumes an interrupted, paused, or cancelled run from its persisted state (NFR-REL-01, FR-REC-02, AT-05).
    /// </summary>
    public async ValueTask<RunExecutionResult> ResumeAsync(
        RunId runId,
        IRunProgressReporter progress,
        PipelinePauseTokenSource? pauseToken = null,
        CancellationToken cancellationToken = default)
    {
        if (_options.RunStateStore == null)
        {
            throw new InvalidOperationException("Cannot resume a run without an IRunStateStore configured in PipelineEngineOptions.");
        }

        var persistedRun = await _options.RunStateStore.GetRunAsync(runId, cancellationToken).ConfigureAwait(false);
        if (persistedRun == null)
        {
            throw new InvalidOperationException($"Run '{runId.Value}' was not found in the run state store. What to do: Verify the run ID or start a new run.");
        }

        var plan = JsonSerializer.Deserialize<RunPlan>(persistedRun.SerializedPlanJson);
        if (plan == null)
        {
            throw new InvalidOperationException($"Serialized plan for run '{runId.Value}' could not be deserialized.");
        }

        return await ExecuteInternalAsync(plan, progress, pauseToken, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Re-runs a single step and invalidates downstream dependent steps (FR-GEN-08).
    /// </summary>
    public async ValueTask<RunExecutionResult> ReRunStepAsync(
        RunId runId,
        StepId stepToReRun,
        IRunProgressReporter progress,
        CancellationToken cancellationToken = default)
    {
        if (_options.RunStateStore == null)
        {
            throw new InvalidOperationException("Cannot re-run a step without an IRunStateStore configured in PipelineEngineOptions.");
        }

        var persistedRun = await _options.RunStateStore.GetRunAsync(runId, cancellationToken).ConfigureAwait(false);
        if (persistedRun == null)
        {
            throw new InvalidOperationException($"Run '{runId.Value}' was not found in the run state store.");
        }

        var plan = JsonSerializer.Deserialize<RunPlan>(persistedRun.SerializedPlanJson);
        if (plan == null)
        {
            throw new InvalidOperationException($"Serialized plan for run '{runId.Value}' could not be deserialized.");
        }

        // Find all transitive dependents of stepToReRun
        var dependents = new HashSet<StepId> { stepToReRun };
        bool addedMore = true;
        while (addedMore)
        {
            addedMore = false;
            foreach (var step in plan.Steps)
            {
                if (!dependents.Contains(step.Id) && step.DependsOn.Any(d => dependents.Contains(d)))
                {
                    dependents.Add(step.Id);
                    addedMore = true;
                }
            }
        }

        // Invalidate persisted steps and units for stepToReRun and all dependents
        foreach (var depStepId in dependents)
        {
            await _options.RunStateStore.SaveStepAsync(
                new PersistedStep(runId, depStepId, StepStatus.Queued, null, null, "Invalidated for re-run."),
                cancellationToken).ConfigureAwait(false);

            var existingUnits = await _options.RunStateStore.GetUnitsAsync(runId, depStepId, cancellationToken).ConfigureAwait(false);
            foreach (var u in existingUnits)
            {
                await _options.RunStateStore.SaveUnitAsync(
                    new PersistedUnit(runId, depStepId, u.UnitKey, WorkStatus.Queued, u.Attempt, "Invalidated for re-run."),
                    cancellationToken).ConfigureAwait(false);
            }
        }

        // Resume execution
        return await ExecuteInternalAsync(plan, progress, pauseToken: null, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask<RunExecutionResult> ExecuteInternalAsync(
        RunPlan plan,
        IRunProgressReporter progress,
        PipelinePauseTokenSource? pauseToken,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(progress);

        IWorkspaceRunLock? workspaceLock = null;
        if (_options.RunStateStore != null && !string.IsNullOrWhiteSpace(_options.WorkspaceRoot))
        {
            workspaceLock = await _options.RunStateStore.TryAcquireWorkspaceLockAsync(
                plan.RunId,
                _options.WorkspaceRoot,
                cancellationToken).ConfigureAwait(false);

            if (workspaceLock == null)
            {
                throw new InvalidOperationException(
                    $"Workspace '{_options.WorkspaceRoot}' is currently locked by another active run. " +
                    "What happened: Concurrent execution on the same workspace is not allowed (SRS 18.8). " +
                    "What to do: Wait for the other run to finish or verify that no background process is holding the workspace lock.");
            }
        }

        try
        {
            var startTime = _timeProvider.GetTimestamp();
            var stepStatuses = new ConcurrentDictionary<StepId, StepStatus>();
            var stepResults = new ConcurrentDictionary<StepId, StepExecutionResult>();

            // Persist or update initial Run record
            if (_options.RunStateStore != null)
            {
                var existingRun = await _options.RunStateStore.GetRunAsync(plan.RunId, cancellationToken).ConfigureAwait(false);
                var now = _timeProvider.GetUtcNow();
                var planJson = JsonSerializer.Serialize(plan);
                var planHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(planJson)));

                var runRecord = new PersistedRun(
                    plan.RunId,
                    planHash,
                    planJson,
                    RunStatus.Running,
                    existingRun?.CreatedAtUtc ?? now,
                    now);

                await _options.RunStateStore.SaveRunAsync(runRecord, cancellationToken).ConfigureAwait(false);

                // Load prior step and unit records if resuming
                var persistedSteps = await _options.RunStateStore.GetStepsAsync(plan.RunId, cancellationToken).ConfigureAwait(false);
                foreach (var ps in persistedSteps)
                {
                    if (ps.Status == StepStatus.Done)
                    {
                        stepStatuses[ps.StepId] = StepStatus.Done;
                        var stepUnits = await _options.RunStateStore.GetUnitsAsync(plan.RunId, ps.StepId, cancellationToken).ConfigureAwait(false);
                        stepResults[ps.StepId] = new StepExecutionResult(
                            ps.StepId,
                            StepStatus.Done,
                            stepUnits.Select(u => new WorkUnitResult(u.UnitKey, u.Status, u.Diagnostic)).ToList(),
                            ps.FinishedAtUtc.HasValue && ps.StartedAtUtc.HasValue ? ps.FinishedAtUtc.Value - ps.StartedAtUtc.Value : TimeSpan.Zero);
                    }
                    else if (ps.Status == StepStatus.Failed && !_options.RetryFailedUnits)
                    {
                        stepStatuses[ps.StepId] = StepStatus.Failed;
                        var stepUnits = await _options.RunStateStore.GetUnitsAsync(plan.RunId, ps.StepId, cancellationToken).ConfigureAwait(false);
                        stepResults[ps.StepId] = new StepExecutionResult(
                            ps.StepId,
                            StepStatus.Failed,
                            stepUnits.Select(u => new WorkUnitResult(u.UnitKey, u.Status, u.Diagnostic)).ToList(),
                            TimeSpan.Zero,
                            ps.Diagnostic);
                    }
                }
            }

            // Initialize remaining steps as Queued
            foreach (var step in plan.Steps)
            {
                if (!stepStatuses.ContainsKey(step.Id))
                {
                    stepStatuses[step.Id] = StepStatus.Queued;
                    if (_options.RunStateStore != null)
                    {
                        await _options.RunStateStore.SaveStepAsync(
                            new PersistedStep(plan.RunId, step.Id, StepStatus.Queued),
                            cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            using var semaphore = new SemaphoreSlim(_options.EffectiveMaxDegreeOfParallelism, _options.EffectiveMaxDegreeOfParallelism);

            // Execute wave by wave
            bool paused = false;

            foreach (var wave in plan.Waves)
            {
                if (pauseToken != null && pauseToken.IsPauseRequested)
                {
                    paused = true;
                    break;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var waveTasks = new List<Task>();

                foreach (var stepId in wave)
                {
                    var step = plan.Steps.First(s => s.Id == stepId);

                    // Skip steps already marked Done or Failed from previous run
                    if (stepResults.TryGetValue(step.Id, out var existingResult) && (existingResult.Status == StepStatus.Done || (existingResult.Status == StepStatus.Failed && !_options.RetryFailedUnits)))
                    {
                        continue;
                    }

                    // Check if any dependency failed or was skipped
                    var failedDependencies = step.DependsOn
                        .Where(depId => stepStatuses.TryGetValue(depId, out var s) && (s == StepStatus.Failed || s == StepStatus.Skipped || s == StepStatus.Cancelled))
                        .ToList();

                    if (failedDependencies.Count > 0)
                    {
                        var depId = failedDependencies[0];
                        var depStatus = stepStatuses[depId];
                        var statusText = depStatus == StepStatus.Failed ? "failed" : depStatus.ToString();
                        var reason = $"Dependency '{depId.Value}' {statusText}.";
                        stepStatuses[step.Id] = StepStatus.Skipped;
                        stepResults[step.Id] = new StepExecutionResult(
                            step.Id,
                            StepStatus.Skipped,
                            Array.Empty<WorkUnitResult>(),
                            TimeSpan.Zero,
                            reason);

                        if (_options.RunStateStore != null)
                        {
                            await _options.RunStateStore.SaveStepAsync(
                                new PersistedStep(plan.RunId, step.Id, StepStatus.Skipped, null, _timeProvider.GetUtcNow(), reason),
                                cancellationToken).ConfigureAwait(false);
                        }
                        continue;
                    }

                    // Launch step execution under concurrency semaphore
                    waveTasks.Add(Task.Run(async () =>
                    {
                        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
                        try
                        {
                            var result = await ExecuteStepAsync(plan.RunId, step, progress, pauseToken, cancellationToken).ConfigureAwait(false);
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
                    break;
                }

                if (pauseToken != null && pauseToken.IsPauseRequested)
                {
                    paused = true;
                    break;
                }
            }

            var totalDuration = _timeProvider.GetElapsedTime(startTime);

            // Handle cancellation or pause cleanup across unstarted/interrupted steps
            if (cancellationToken.IsCancellationRequested)
            {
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

                        if (_options.RunStateStore != null)
                        {
                            await _options.RunStateStore.SaveStepAsync(
                                new PersistedStep(plan.RunId, s.Id, StepStatus.Cancelled, null, _timeProvider.GetUtcNow(), "Execution cancelled."),
                                CancellationToken.None).ConfigureAwait(false);
                        }
                    }
                }
            }
            else if (paused)
            {
                foreach (var s in plan.Steps)
                {
                    if (!stepResults.ContainsKey(s.Id))
                    {
                        stepStatuses[s.Id] = StepStatus.Queued;
                        stepResults[s.Id] = new StepExecutionResult(
                            s.Id,
                            StepStatus.Queued,
                            Array.Empty<WorkUnitResult>(),
                            TimeSpan.Zero,
                            "Paused at unit boundary.");
                    }
                }
            }

            var allResults = plan.Steps.Select(s => stepResults[s.Id]).ToList();

            RunStatus overallStatus;
            if (cancellationToken.IsCancellationRequested)
            {
                overallStatus = RunStatus.Cancelled;
            }
            else if (paused)
            {
                overallStatus = RunStatus.Paused;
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

            if (_options.RunStateStore != null)
            {
                var runRecord = await _options.RunStateStore.GetRunAsync(plan.RunId, CancellationToken.None).ConfigureAwait(false);
                if (runRecord != null)
                {
                    await _options.RunStateStore.SaveRunAsync(
                        runRecord with { Status = overallStatus, UpdatedAtUtc = _timeProvider.GetUtcNow() },
                        CancellationToken.None).ConfigureAwait(false);
                }
            }

            return new RunExecutionResult(
                plan.RunId,
                overallStatus,
                allResults,
                totalDuration);
        }
        finally
        {
            if (workspaceLock != null)
            {
                await workspaceLock.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private async ValueTask<StepExecutionResult> ExecuteStepAsync(
        RunId runId,
        PlanStep step,
        IRunProgressReporter progress,
        PipelinePauseTokenSource? pauseToken,
        CancellationToken cancellationToken)
    {
        var stepStartTime = _timeProvider.GetTimestamp();

        if (_options.RunStateStore != null)
        {
            await _options.RunStateStore.SaveStepAsync(
                new PersistedStep(runId, step.Id, StepStatus.Running, _timeProvider.GetUtcNow()),
                cancellationToken).ConfigureAwait(false);
        }

        if (!_stages.TryGetValue(step.StageId, out var stage))
        {
            var duration = _timeProvider.GetElapsedTime(stepStartTime);
            var result = new StepExecutionResult(
                step.Id,
                StepStatus.Failed,
                Array.Empty<WorkUnitResult>(),
                duration,
                $"Stage implementation '{step.StageId.Value}' was not found in registered stages.");

            if (_options.RunStateStore != null)
            {
                await _options.RunStateStore.SaveStepAsync(
                    new PersistedStep(runId, step.Id, StepStatus.Failed, null, _timeProvider.GetUtcNow(), result.SkipReason),
                    cancellationToken).ConfigureAwait(false);
            }
            return result;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            var result = new StepExecutionResult(
                step.Id,
                StepStatus.Cancelled,
                Array.Empty<WorkUnitResult>(),
                TimeSpan.Zero,
                "Cancelled before start.");

            if (_options.RunStateStore != null)
            {
                await _options.RunStateStore.SaveStepAsync(
                    new PersistedStep(runId, step.Id, StepStatus.Cancelled, null, _timeProvider.GetUtcNow(), result.SkipReason),
                    CancellationToken.None).ConfigureAwait(false);
            }
            return result;
        }

        StepExecutionResult finalResult;

        // Check if stage is an IWorkUnitStage
        if (stage is IWorkUnitStage workUnitStage)
        {
            finalResult = await ExecuteWorkUnitStageAsync(runId, step, workUnitStage, progress, stepStartTime, pauseToken, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            // Monolithic stage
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

                finalResult = new StepExecutionResult(
                    step.Id,
                    stepStatus,
                    new[] { new WorkUnitResult(step.Id.Value, status) },
                    duration);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                finalResult = new StepExecutionResult(
                    step.Id,
                    StepStatus.Cancelled,
                    new[] { new WorkUnitResult(step.Id.Value, WorkStatus.Cancelled, "Cancelled during execution.") },
                    _timeProvider.GetElapsedTime(stepStartTime),
                    "Cancelled.");
            }
            catch (Exception ex) when (IsRecoverable(ex))
            {
                finalResult = new StepExecutionResult(
                    step.Id,
                    StepStatus.Failed,
                    new[] { new WorkUnitResult(step.Id.Value, WorkStatus.Failed, ex.Message) },
                    _timeProvider.GetElapsedTime(stepStartTime),
                    ex.Message);
            }
        }

        if (_options.RunStateStore != null)
        {
            await _options.RunStateStore.SaveStepAsync(
                new PersistedStep(runId, step.Id, finalResult.Status, null, _timeProvider.GetUtcNow(), finalResult.SkipReason),
                CancellationToken.None).ConfigureAwait(false);
        }

        return finalResult;
    }

    private async ValueTask<StepExecutionResult> ExecuteWorkUnitStageAsync(
        RunId runId,
        PlanStep step,
        IWorkUnitStage stage,
        IRunProgressReporter progress,
        long stepStartTime,
        PipelinePauseTokenSource? pauseToken,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> units;
        try
        {
            units = await stage.GetWorkUnitsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new StepExecutionResult(
                step.Id,
                StepStatus.Cancelled,
                Array.Empty<WorkUnitResult>(),
                _timeProvider.GetElapsedTime(stepStartTime),
                "Cancelled during unit discovery.");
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

        // Query existing units from state store to skip completed ones
        var existingUnitsMap = new Dictionary<string, PersistedUnit>(StringComparer.Ordinal);
        if (_options.RunStateStore != null)
        {
            var loaded = await _options.RunStateStore.GetUnitsAsync(runId, step.Id, cancellationToken).ConfigureAwait(false);
            foreach (var u in loaded)
            {
                existingUnitsMap[u.UnitKey] = u;
            }
        }

        var unitResults = new List<WorkUnitResult>();
        int failedUnits = 0;
        int warningUnits = 0;

        foreach (var unit in units)
        {
            // Skip Done units
            if (existingUnitsMap.TryGetValue(unit, out var existingUnit) && existingUnit.Status == WorkStatus.Done)
            {
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Done, existingUnit.Diagnostic));
                continue;
            }

            // Skip Failed units if RetryFailedUnits is off
            if (existingUnit != null && existingUnit.Status == WorkStatus.Failed && !_options.RetryFailedUnits)
            {
                failedUnits++;
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Failed, existingUnit.Diagnostic));
                continue;
            }

            // Check pause at unit boundary
            if (pauseToken != null && pauseToken.IsPauseRequested)
            {
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Queued, "Paused at unit boundary."));
                continue;
            }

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

                if (_options.RunStateStore != null)
                {
                    var attempt = (existingUnit?.Attempt ?? 0) + 1;
                    await _options.RunStateStore.SaveUnitAsync(
                        new PersistedUnit(runId, step.Id, unit, unitResult.Status, attempt, unitResult.ErrorMessage, _timeProvider.GetUtcNow()),
                        CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                unitResults.Add(new WorkUnitResult(unit, WorkStatus.Cancelled, "Cancelled during execution."));
                if (_options.RunStateStore != null)
                {
                    await _options.RunStateStore.SaveUnitAsync(
                        new PersistedUnit(runId, step.Id, unit, WorkStatus.Cancelled, (existingUnit?.Attempt ?? 0) + 1, "Cancelled during execution.", _timeProvider.GetUtcNow()),
                        CancellationToken.None).ConfigureAwait(false);
                }
                break;
            }
            catch (Exception ex) when (IsRecoverable(ex))
            {
                failedUnits++;
                var result = new WorkUnitResult(
                    unit,
                    WorkStatus.Failed,
                    $"Unit '{unit}' failed with exception: {ex.Message}");
                unitResults.Add(result);

                if (_options.RunStateStore != null)
                {
                    await _options.RunStateStore.SaveUnitAsync(
                        new PersistedUnit(runId, step.Id, unit, WorkStatus.Failed, (existingUnit?.Attempt ?? 0) + 1, result.ErrorMessage, _timeProvider.GetUtcNow()),
                        CancellationToken.None).ConfigureAwait(false);
                }
            }
        }

        var totalStepDuration = _timeProvider.GetElapsedTime(stepStartTime);

        StepStatus finalStepStatus;
        if (cancellationToken.IsCancellationRequested)
        {
            finalStepStatus = StepStatus.Cancelled;
        }
        else if (pauseToken != null && pauseToken.IsPauseRequested && unitResults.Any(u => u.Status == WorkStatus.Queued))
        {
            finalStepStatus = StepStatus.Running;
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
            and not AccessViolationException
            and not OperationCanceledException
            and not SimulatedCrashBaseException;
    }
}

/// <summary>
/// Marker base class for simulated crash testing (AT-05).
/// Engine must never catch or suppress simulated crash exceptions.
/// </summary>
public class SimulatedCrashBaseException : Exception
{
    public SimulatedCrashBaseException() { }
    public SimulatedCrashBaseException(string message) : base(message) { }
    public SimulatedCrashBaseException(string message, Exception innerException) : base(message, innerException) { }
}
