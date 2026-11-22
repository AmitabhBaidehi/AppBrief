using AppBrief.Contracts.Pipeline;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class PipelineEngineTests
{
    private static readonly string[] TwoUnits = ["unit1", "unit2"];
    private static readonly string[] FaultyStageUnits = ["unit_good_1", "unit_bad", "unit_good_2"];
    private static readonly string[] SingleUnit1 = ["unit1"];
    private static readonly string[] SingleUnit2 = ["unit2"];
    private static readonly string[] WarningUnits = ["u1", "u2_bad"];
    private static readonly string[] AnalysisUnits = ["analysis_u1"];
    private static readonly string[] InvUnits = ["f1", "f2"];
    private static readonly string[] DbUnits = ["t1", "t2"];
    private static readonly string[] CodeUnits = ["c1", "c2"];
    private static readonly string[] DocUnits = ["doc1"];
    private static readonly StepId[] DepStep1 = [new StepId("step1")];
    private static readonly StepId[] DepDbCode = [new StepId("db"), new StepId("code")];
    private static readonly StepId[] DepInv = [new StepId("inv")];

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }

    private sealed class TestProgressReporter : IRunProgressReporter
    {
        public List<RunProgressSnapshot> Snapshots { get; } = new();

        public void ReportProgress(RunProgressSnapshot snapshot)
        {
            lock (Snapshots)
            {
                Snapshots.Add(snapshot);
            }
        }
    }

    private sealed class FakeWorkUnitStage : IWorkUnitStage
    {
        public string Name { get; }
        public PipelineLayer Layer { get; }
        private readonly IReadOnlyList<string> _units;
        private readonly Func<string, WorkUnitResult>? _unitHandler;
        private readonly Action? _onExecute;

        public FakeWorkUnitStage(
            string name,
            PipelineLayer layer,
            IReadOnlyList<string> units,
            Func<string, WorkUnitResult>? unitHandler = null,
            Action? onExecute = null)
        {
            Name = name;
            Layer = layer;
            _units = units;
            _unitHandler = unitHandler;
            _onExecute = onExecute;
        }

        public ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            _onExecute?.Invoke();
            return ValueTask.FromResult(WorkStatus.Done);
        }

        public ValueTask<IReadOnlyList<string>> GetWorkUnitsAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_units);
        }

        public ValueTask<WorkUnitResult> ExecuteUnitAsync(string unitKey, IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            _onExecute?.Invoke();
            if (_unitHandler != null)
            {
                return ValueTask.FromResult(_unitHandler(unitKey));
            }
            return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Done));
        }
    }

    private sealed class BarrierStage : IPipelineStage
    {
        public string Name { get; }
        public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
        private readonly TaskCompletionSource _readyTcs;
        private readonly TaskCompletionSource _proceedTcs;

        public BarrierStage(string name, TaskCompletionSource readyTcs, TaskCompletionSource proceedTcs)
        {
            Name = name;
            _readyTcs = readyTcs;
            _proceedTcs = proceedTcs;
        }

        public async ValueTask<WorkStatus> ExecuteAsync(IRunProgressReporter progress, CancellationToken cancellationToken = default)
        {
            _readyTcs.TrySetResult();
            await _proceedTcs.Task.WaitAsync(cancellationToken);
            return WorkStatus.Done;
        }
    }

    [Test]
    public async Task ExecuteAsync_TwoIndependentStages_ExecuteConcurrentlyInParallel()
    {
        var stage1Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stage2Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseBoth = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var s1 = new BarrierStage("stage1", stage1Started, releaseBoth);
        var s2 = new BarrierStage("stage2", stage2Started, releaseBoth);

        var steps = new List<PlanStep>
        {
            new("s1", "stage1", PipelineLayer.L1FactExtraction, Array.Empty<StepId>()),
            new("s2", "stage2", PipelineLayer.L1FactExtraction, Array.Empty<StepId>())
        };

        var plan = RunPlanBuilder.Build("run-parallel", steps);
        Assert.That(plan.Waves.Count, Is.EqualTo(1), "Both independent steps must be in Wave 0");

        var engine = new PipelineEngine(new[] { s1, s2 }, new PipelineEngineOptions(MaxDegreeOfParallelism: 2));
        var progress = new TestProgressReporter();

        var runTask = engine.ExecuteAsync(plan, progress).AsTask();

        // Await until both stages report they have started concurrently
        await Task.WhenAll(stage1Started.Task, stage2Started.Task);

        // Now release both to complete
        releaseBoth.SetResult();

        var result = await runTask;

        Assert.That(result.Status, Is.EqualTo(RunStatus.Completed));
        Assert.That(result.StepResults.Count, Is.EqualTo(2));
        Assert.That(result.StepResults[0].Status, Is.EqualTo(StepStatus.Done));
        Assert.That(result.StepResults[1].Status, Is.EqualTo(StepStatus.Done));
    }

    [Test]
    public async Task ExecuteAsync_ConcurrencyNeverExceedsMaxDegreeOfParallelism()
    {
        int currentConcurrency = 0;
        int maxObservedConcurrency = 0;
        object syncLock = new();

        var stages = new List<IPipelineStage>();
        var steps = new List<PlanStep>();

        for (int i = 0; i < 8; i++)
        {
            var name = $"stage_{i}";
            var stage = new FakeWorkUnitStage(name, PipelineLayer.L1FactExtraction, TwoUnits, onExecute: () =>
            {
                lock (syncLock)
                {
                    currentConcurrency++;
                    if (currentConcurrency > maxObservedConcurrency)
                    {
                        maxObservedConcurrency = currentConcurrency;
                    }
                }
                Thread.Yield();
                lock (syncLock)
                {
                    currentConcurrency--;
                }
            });

            stages.Add(stage);
            steps.Add(new PlanStep(name, name, PipelineLayer.L1FactExtraction, Array.Empty<StepId>()));
        }

        var plan = RunPlanBuilder.Build("run-bounded", steps);
        const int maxAllowed = 2;
        var engine = new PipelineEngine(stages, new PipelineEngineOptions(MaxDegreeOfParallelism: maxAllowed));
        var progress = new TestProgressReporter();

        var result = await engine.ExecuteAsync(plan, progress);

        Assert.That(result.Status, Is.EqualTo(RunStatus.Completed));
        Assert.That(maxObservedConcurrency, Is.LessThanOrEqualTo(maxAllowed),
            $"Observed concurrency ({maxObservedConcurrency}) must not exceed limit ({maxAllowed}).");
    }

    [Test]
    public async Task ExecuteAsync_OneFailingUnit_DoesNotStopOtherUnits_StageBecomesWarning()
    {
        var stage = new FakeWorkUnitStage(
            "faulty_stage",
            PipelineLayer.L1FactExtraction,
            FaultyStageUnits,
            unitHandler: key =>
            {
                if (key == "unit_bad")
                {
                    return new WorkUnitResult(key, WorkStatus.Failed, "Syntax error in file unit_bad");
                }
                return new WorkUnitResult(key, WorkStatus.Done);
            });

        var steps = new List<PlanStep>
        {
            new("step_faulty", "faulty_stage", PipelineLayer.L1FactExtraction, Array.Empty<StepId>())
        };

        var plan = RunPlanBuilder.Build("run-isolation", steps);
        var engine = new PipelineEngine(new[] { stage });
        var progress = new TestProgressReporter();

        var result = await engine.ExecuteAsync(plan, progress);

        Assert.That(result.Status, Is.EqualTo(RunStatus.CompletedWithFailures));
        var stepResult = result.StepResults.Single();
        Assert.That(stepResult.Status, Is.EqualTo(StepStatus.Warning));
        Assert.That(stepResult.UnitResults.Count, Is.EqualTo(3));
        Assert.That(stepResult.UnitResults[0].Status, Is.EqualTo(WorkStatus.Done));
        Assert.That(stepResult.UnitResults[1].Status, Is.EqualTo(WorkStatus.Failed));
        Assert.That(stepResult.UnitResults[1].ErrorMessage, Does.Contain("Syntax error"));
        Assert.That(stepResult.UnitResults[2].Status, Is.EqualTo(WorkStatus.Done));
    }

    [Test]
    public async Task ExecuteAsync_FailedStage_CausesDependentsToBecomeSkipped()
    {
        // Stage 1 completely fails (missing implementation or all units failed)
        var s1 = new FakeWorkUnitStage(
            "s1_stage",
            PipelineLayer.L1FactExtraction,
            SingleUnit1,
            unitHandler: _ => new WorkUnitResult("unit1", WorkStatus.Failed, "Complete failure"));

        // Stage 2 depends on Stage 1
        var s2 = new FakeWorkUnitStage(
            "s2_stage",
            PipelineLayer.L2Analysis,
            SingleUnit2);

        var steps = new List<PlanStep>
        {
            new("step1", "s1_stage", PipelineLayer.L1FactExtraction, Array.Empty<StepId>()),
            new("step2", "s2_stage", PipelineLayer.L2Analysis, DepStep1)
        };

        var plan = RunPlanBuilder.Build("run-fail-skip", steps);
        var engine = new PipelineEngine(new[] { s1, s2 });
        var progress = new TestProgressReporter();

        var result = await engine.ExecuteAsync(plan, progress);

        Assert.That(result.Status, Is.EqualTo(RunStatus.Failed));
        var res1 = result.StepResults.First(r => r.StepId.Value == "step1");
        var res2 = result.StepResults.First(r => r.StepId.Value == "step2");

        Assert.That(res1.Status, Is.EqualTo(StepStatus.Failed));
        Assert.That(res2.Status, Is.EqualTo(StepStatus.Skipped));
        Assert.That(res2.SkipReason, Does.Contain("Dependency 'step1' failed"));
    }

    [Test]
    public async Task ExecuteAsync_WarningStage_DoesNotSkipDependents()
    {
        // Stage 1 has partial failures (warning)
        var s1 = new FakeWorkUnitStage(
            "s1_stage",
            PipelineLayer.L1FactExtraction,
            WarningUnits,
            unitHandler: k => k == "u2_bad"
                ? new WorkUnitResult(k, WorkStatus.Failed, "Bad unit")
                : new WorkUnitResult(k, WorkStatus.Done));

        // Stage 2 depends on Stage 1
        var s2 = new FakeWorkUnitStage(
            "s2_stage",
            PipelineLayer.L2Analysis,
            AnalysisUnits);

        var steps = new List<PlanStep>
        {
            new("step1", "s1_stage", PipelineLayer.L1FactExtraction, Array.Empty<StepId>()),
            new("step2", "s2_stage", PipelineLayer.L2Analysis, DepStep1)
        };

        var plan = RunPlanBuilder.Build("run-warning-dep", steps);
        var engine = new PipelineEngine(new[] { s1, s2 });
        var progress = new TestProgressReporter();

        var result = await engine.ExecuteAsync(plan, progress);

        Assert.That(result.Status, Is.EqualTo(RunStatus.CompletedWithFailures));
        var res1 = result.StepResults.First(r => r.StepId.Value == "step1");
        var res2 = result.StepResults.First(r => r.StepId.Value == "step2");

        Assert.That(res1.Status, Is.EqualTo(StepStatus.Warning));
        Assert.That(res2.Status, Is.EqualTo(StepStatus.Done), "Dependents of Warning stage must still run!");
    }

    [Test]
    public async Task ExecuteAsync_RepeatedTwentyRuns_GivesIdenticalStepOrderAndResultStatus_NFR_REL_03()
    {
        var fakeTime = new FakeTimeProvider();

        var s1 = new FakeWorkUnitStage("stage_inv", PipelineLayer.L0Inventory, InvUnits);
        var s2 = new FakeWorkUnitStage("stage_db", PipelineLayer.L1FactExtraction, DbUnits);
        var s3 = new FakeWorkUnitStage("stage_code", PipelineLayer.L1FactExtraction, CodeUnits);
        var s4 = new FakeWorkUnitStage("stage_doc", PipelineLayer.L3Writing, DocUnits);

        var steps = new List<PlanStep>
        {
            new("inv", "stage_inv", PipelineLayer.L0Inventory, Array.Empty<StepId>()),
            new("db", "stage_db", PipelineLayer.L1FactExtraction, DepInv),
            new("code", "stage_code", PipelineLayer.L1FactExtraction, DepInv),
            new("doc", "stage_doc", PipelineLayer.L3Writing, DepDbCode)
        };

        var plan = RunPlanBuilder.Build("run-determinism", steps);

        string? baselineOrder = null;
        string? baselineStatuses = null;

        for (int run = 0; run < 20; run++)
        {
            var engine = new PipelineEngine(
                new[] { s1, s2, s3, s4 },
                new PipelineEngineOptions(MaxDegreeOfParallelism: 4, TimeProvider: fakeTime));
            var progress = new TestProgressReporter();

            var result = await engine.ExecuteAsync(plan, progress);

            var order = string.Join(",", result.StepResults.Select(r => r.StepId.Value));
            var statuses = string.Join(",", result.StepResults.Select(r => $"{r.StepId.Value}:{r.Status}"));

            if (baselineOrder == null)
            {
                baselineOrder = order;
                baselineStatuses = statuses;
            }
            else
            {
                Assert.That(order, Is.EqualTo(baselineOrder), $"Run {run} order deviated!");
                Assert.That(statuses, Is.EqualTo(baselineStatuses), $"Run {run} statuses deviated!");
            }
        }

        Assert.That(baselineOrder, Is.EqualTo("inv,code,db,doc"));
    }
}
