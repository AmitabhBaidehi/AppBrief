using AppBrief.Contracts.Pipeline;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using AppBrief.Pipeline.Progress;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class PipelineRecoveryAndPauseTests
{
    private static readonly string[] FourUnits = { "u1", "u2", "u3", "u4" };
    private static readonly string[] ThreeUnits = { "u1", "u2", "u3" };
    private static readonly string[] U1U2 = { "u1", "u2" };
    private static readonly string[] U2Only = { "u2" };
    private static readonly string[] Step1Array = { "step.1" };
    private static readonly string[] Step2Array = { "step.2" };
    private static readonly string[] Step3Array = { "step.3" };
    private static readonly StepId[] DepOnStep1 = { new("step.1") };
    private static readonly StepId[] DepOnStep2 = { new("step.2") };
    private static readonly StepId[] Step1IdArray = { new("step.1") };
    private static readonly StepId[] Step2IdArray = { new("step.2") };

    private string _tempDbPath = null!;
    private string _tempWorkspace = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_Recovery_" + Guid.NewGuid().ToString("N") + ".db");
        _tempWorkspace = Path.Combine(Path.GetTempPath(), "AppBrief_WS_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempWorkspace);
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        if (Directory.Exists(_tempWorkspace))
        {
            try { Directory.Delete(_tempWorkspace, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task Pause_StopsAtUnitBoundary_AndResumeCompletesAllUnits()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage = new MultiUnitStage("stage.pause", FourUnits);
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.pause"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(new RunId("run.pause"), new[] { step });

        var pauseToken = new PipelinePauseTokenSource();
        stage.OnUnitExecuted = (unitKey) =>
        {
            if (unitKey == "u2")
            {
                pauseToken.RequestPause();
            }
        };

        var options = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace);

        var engine = new PipelineEngine(new[] { stage }, options);
        var progress = new PipelineProgressReporter();

        // 1. Initial run requests pause after u2
        var pausedResult = await engine.ExecuteAsync(plan, progress, pauseToken);
        Assert.That(pausedResult.Status, Is.EqualTo(RunStatus.Paused));
        Assert.That(stage.ExecutedUnits, Is.EqualTo(U1U2));

        // Check persisted units
        var unitsAfterPause = await store.GetUnitsAsync(plan.RunId, step.Id);
        var doneUnits = unitsAfterPause.Where(u => u.Status == WorkStatus.Done).Select(u => u.UnitKey).ToList();
        Assert.That(doneUnits, Is.EqualTo(U1U2));

        // 2. Resume run without pause token completes remaining units u3, u4
        stage.OnUnitExecuted = null;
        var resumedResult = await engine.ResumeAsync(plan.RunId, progress);
        Assert.That(resumedResult.Status, Is.EqualTo(RunStatus.Completed));
        Assert.That(stage.ExecutedUnits, Is.EqualTo(FourUnits));

        var unitsAfterResume = await store.GetUnitsAsync(plan.RunId, step.Id);
        Assert.That(unitsAfterResume.All(u => u.Status == WorkStatus.Done), Is.True);
    }

    [Test]
    public async Task Cancel_LeavesWorkspaceConsistent_AndSubsequentResumeCompletes()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage = new MultiUnitStage("stage.cancel", ThreeUnits);
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.cancel"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(new RunId("run.cancel"), new[] { step });

        using var cts = new CancellationTokenSource();
        stage.OnUnitExecuted = (unitKey) =>
        {
            if (unitKey == "u1")
            {
                cts.Cancel();
            }
        };

        var options = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace);

        var engine = new PipelineEngine(new[] { stage }, options);
        var progress = new PipelineProgressReporter();

        // 1. Run and cancel
        var cancelResult = await engine.ExecuteAsync(plan, progress, cts.Token);
        Assert.That(cancelResult.Status, Is.EqualTo(RunStatus.Cancelled));
        Assert.That(cancelResult.Status, Is.Not.EqualTo(RunStatus.Failed)); // Never treated as Failed

        // Workspace lock must be cleanly released
        var recheckLock = await store.TryAcquireWorkspaceLockAsync(new RunId("lock-check"), _tempWorkspace);
        Assert.That(recheckLock, Is.Not.Null);
        await recheckLock!.DisposeAsync();

        // 2. Resume run
        stage.OnUnitExecuted = null;
        var resumeResult = await engine.ResumeAsync(plan.RunId, progress);
        Assert.That(resumeResult.Status, Is.EqualTo(RunStatus.Completed));
        Assert.That(stage.ExecutedUnits, Is.EqualTo(ThreeUnits));
    }

    [Test]
    public async Task StartupCrashRecovery_DetectsInterruptedRuns_AndReportsWork()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var runId = new RunId("run.crashed");
        var now = DateTimeOffset.UtcNow;
        var planStep1 = new PlanStep(new StepId("step.1"), new StageId("stage.1"), PipelineLayer.L0Inventory, Array.Empty<StepId>());
        var planStep2 = new PlanStep(new StepId("step.2"), new StageId("stage.2"), PipelineLayer.L1FactExtraction, DepOnStep1);
        var plan = RunPlanBuilder.Build(runId, new[] { planStep1, planStep2 });

        // Simulate a crashed run left in Running state
        await store.SaveRunAsync(new PersistedRun(runId, "hash", System.Text.Json.JsonSerializer.Serialize(plan), RunStatus.Running, now, now));
        await store.SaveStepAsync(new PersistedStep(runId, new StepId("step.1"), StepStatus.Done, now, now.AddSeconds(1)));
        await store.SaveStepAsync(new PersistedStep(runId, new StepId("step.2"), StepStatus.Running, now.AddSeconds(1)));

        var options = new PipelineEngineOptions(RunStateStore: store);
        var engine = new PipelineEngine(Array.Empty<IPipelineStage>(), options);

        var interrupted = await engine.RecoverInterruptedRunsAsync();
        Assert.That(interrupted.Count, Is.EqualTo(1));
        Assert.That(interrupted[0].RunId, Is.EqualTo(runId));
        Assert.That(interrupted[0].CompletedSteps, Is.EqualTo(Step1IdArray));
        Assert.That(interrupted[0].ResumableSteps, Is.EqualTo(Step2IdArray));

        var runAfterRecovery = await store.GetRunAsync(runId);
        Assert.That(runAfterRecovery!.Status, Is.EqualTo(RunStatus.Interrupted));
    }

    [Test]
    public async Task ReRunStep_InvalidatesTargetStepAndDownstreamDependents()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage1 = new MultiUnitStage("stage.1", Step1Array);
        var stage2 = new MultiUnitStage("stage.2", Step2Array);
        var stage3 = new MultiUnitStage("stage.3", Step3Array);

        var step1 = new PlanStep(new StepId("step.1"), new StageId("stage.1"), PipelineLayer.L0Inventory, Array.Empty<StepId>());
        var step2 = new PlanStep(new StepId("step.2"), new StageId("stage.2"), PipelineLayer.L1FactExtraction, DepOnStep1);
        var step3 = new PlanStep(new StepId("step.3"), new StageId("stage.3"), PipelineLayer.L2Analysis, DepOnStep2);

        var plan = RunPlanBuilder.Build(new RunId("run.rerun"), new[] { step1, step2, step3 });

        var options = new PipelineEngineOptions(
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace);

        var engine = new PipelineEngine(new[] { stage1, stage2, stage3 }, options);
        var progress = new PipelineProgressReporter();

        // 1. Initial complete run
        var initialResult = await engine.ExecuteAsync(plan, progress);
        Assert.That(initialResult.Status, Is.EqualTo(RunStatus.Completed));

        // Clear execution logs to count re-executions
        stage1.ExecutedUnits.Clear();
        stage2.ExecutedUnits.Clear();
        stage3.ExecutedUnits.Clear();

        // 2. Re-run step.2 -> step.1 should NOT re-run, but step.2 and dependent step.3 MUST re-run
        var rerunResult = await engine.ReRunStepAsync(plan.RunId, new StepId("step.2"), progress);
        Assert.That(rerunResult.Status, Is.EqualTo(RunStatus.Completed));

        Assert.That(stage1.ExecutedUnits, Is.Empty, "step.1 was upstream and should not have re-run.");
        Assert.That(stage2.ExecutedUnits, Is.EqualTo(Step2Array), "step.2 was targeted and must re-run.");
        Assert.That(stage3.ExecutedUnits, Is.EqualTo(Step3Array), "step.3 was downstream dependent and must re-run.");
    }

    [Test]
    public async Task Resume_DoesNotRetryFailedUnits_UnlessExplicitlyConfigured()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage = new FailingMultiUnitStage("stage.fail", ThreeUnits, failUnit: "u2");
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.fail"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(new RunId("run.fail.retry"), new[] { step });

        // 1. Initial run: u1 Done, u2 Failed, u3 Done -> step status Warning/CompletedWithFailures
        var optionsDefault = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace,
            RetryFailedUnits: false);

        var engine1 = new PipelineEngine(new[] { stage }, optionsDefault);
        var progress1 = new PipelineProgressReporter();

        var initialResult = await engine1.ExecuteAsync(plan, progress1);
        Assert.That(initialResult.Status, Is.EqualTo(RunStatus.CompletedWithFailures));
        Assert.That(stage.ExecutedUnits, Is.EqualTo(ThreeUnits));

        // 2. Resume without RetryFailedUnits (default false)
        // Stage attempts to execute; should NOT retry u1 or u2 or u3, keeping previous status
        stage.ExecutedUnits.Clear();
        var resumeNoRetryResult = await engine1.ResumeAsync(plan.RunId, progress1);
        Assert.That(resumeNoRetryResult.Status, Is.EqualTo(RunStatus.CompletedWithFailures));
        Assert.That(stage.ExecutedUnits, Is.Empty, "Failed and Done units must not be re-executed when RetryFailedUnits is false.");

        // 3. Resume with RetryFailedUnits: true
        // Now failed unit u2 should be retried!
        stage.ExecutedUnits.Clear();
        stage.FailUnit = null; // simulate external fix so retry succeeds
        var optionsWithRetry = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace,
            RetryFailedUnits: true);

        var engineWithRetry = new PipelineEngine(new[] { stage }, optionsWithRetry);
        var resumeWithRetryResult = await engineWithRetry.ResumeAsync(plan.RunId, progress1);
        Assert.That(resumeWithRetryResult.Status, Is.EqualTo(RunStatus.Completed));
        Assert.That(stage.ExecutedUnits, Is.EqualTo(U2Only), "Only the failed unit u2 should be retried.");
    }

    private sealed class MultiUnitStage : IWorkUnitStage
    {
        public string Name { get; }
        public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
        public List<string> ExecutedUnits { get; } = new();
        public Action<string>? OnUnitExecuted { get; set; }
        private readonly IReadOnlyList<string> _units;

        public MultiUnitStage(string name, IReadOnlyList<string> units)
        {
            Name = name;
            _units = units;
        }

        public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(WorkStatus.Done);
        }

        public ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_units);
        }

        public ValueTask<WorkUnitResult> ExecuteUnitAsync(string unitKey, IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            ExecutedUnits.Add(unitKey);
            OnUnitExecuted?.Invoke(unitKey);
            return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Done));
        }
    }

    private sealed class FailingMultiUnitStage : IWorkUnitStage
    {
        public string Name { get; }
        public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
        public List<string> ExecutedUnits { get; } = new();
        public string? FailUnit { get; set; }
        private readonly IReadOnlyList<string> _units;

        public FailingMultiUnitStage(string name, IReadOnlyList<string> units, string? failUnit)
        {
            Name = name;
            _units = units;
            FailUnit = failUnit;
        }

        public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(WorkStatus.Done);
        }

        public ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_units);
        }

        public ValueTask<WorkUnitResult> ExecuteUnitAsync(string unitKey, IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            ExecutedUnits.Add(unitKey);
            if (unitKey == FailUnit)
            {
                return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Failed, "Simulated unit failure"));
            }
            return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Done));
        }
    }
}
