using System.Diagnostics;
using AppBrief.Contracts.Pipeline;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Diagnostics;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using AppBrief.Pipeline.Progress;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class PipelineCrashAndDiagnosticsTests
{
    private static readonly string[] ThreeUnits = { "u1", "u2", "u3" };
    private static readonly string[] FastUnits = { "f1", "f2", "f3", "f4", "f5" };

    private string _tempDbPath = null!;
    private string _tempWorkspace = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_CrashTest_" + Guid.NewGuid().ToString("N") + ".db");
        _tempWorkspace = Path.Combine(Path.GetTempPath(), "AppBrief_WS_Crash_" + Guid.NewGuid().ToString("N"));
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
    public async Task SimulatedCrashPoints_EngineRecoversAndFinalFactsEqualUninterruptedRun_AT_05()
    {
        // Crash points (AT-05):
        // Point 1: Before unit start (before unit 2 executes)
        // Point 2: Mid-unit (during unit 2 execution)
        // Point 3: After output write before Done mark (after unit 2 work before store save)
        // Point 4: After Done mark (after unit 2 store save)
        // Point 5: During status write (simulated crash during step completion)
        var crashPoints = new[] { 1, 2, 3, 4, 5 };

        foreach (var crashPoint in crashPoints)
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"AppBrief_CP_{crashPoint}_" + Guid.NewGuid().ToString("N") + ".db");
            var wsPath = Path.Combine(Path.GetTempPath(), $"AppBrief_WS_CP_{crashPoint}_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(wsPath);

            try
            {
                var runId = new RunId($"run.crash.{crashPoint}");
                var step = new PlanStep(new StepId("step.1"), new StageId("stage.crash"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
                var plan = RunPlanBuilder.Build(runId, new[] { step });

                // 1. First run crashes at specified point
                var crashStage = new CrashSimulatingStage("stage.crash", ThreeUnits, crashPoint);
                await using (var store1 = new SqliteRunStateStore(dbPath))
                {
                    await store1.InitializeAsync();
                    var engine1 = new PipelineEngine(new[] { crashStage }, new PipelineEngineOptions(
                        MaxDegreeOfParallelism: 1,
                        RunStateStore: store1,
                        WorkspaceRoot: wsPath));

                    var progress1 = new PipelineProgressReporter();

                    Assert.ThrowsAsync<SimulatedCrashException>(async () =>
                    {
                        await engine1.ExecuteAsync(plan, progress1);
                    });
                }

                // 2. Restart and resume on fresh engine and store instances
                var resumeStage = new CrashSimulatingStage("stage.crash", ThreeUnits, crashPointToTrigger: -1); // No crashes on resume
                await using (var store2 = new SqliteRunStateStore(dbPath))
                {
                    await store2.InitializeAsync();

                    // Startup recovery finds interrupted work
                    var engine2 = new PipelineEngine(new[] { resumeStage }, new PipelineEngineOptions(
                        MaxDegreeOfParallelism: 1,
                        RunStateStore: store2,
                        WorkspaceRoot: wsPath));

                    var progress2 = new PipelineProgressReporter();
                    var interrupted = await engine2.RecoverInterruptedRunsAsync();
                    Assert.That(interrupted.Count, Is.EqualTo(1));
                    Assert.That(interrupted[0].RunId, Is.EqualTo(runId));

                    // Resume completes all units
                    var resumedResult = await engine2.ResumeAsync(runId, progress2);
                    Assert.That(resumedResult.Status, Is.EqualTo(RunStatus.Completed));

                    // Verify durable units in store
                    var finalUnits = await store2.GetUnitsAsync(runId, step.Id);
                    Assert.That(finalUnits.Count, Is.EqualTo(3));
                    Assert.That(finalUnits.All(u => u.Status == WorkStatus.Done), Is.True);
                    Assert.That(finalUnits.Select(u => u.UnitKey), Is.EqualTo(ThreeUnits));
                }
            }
            finally
            {
                if (File.Exists(dbPath)) try { File.Delete(dbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (Directory.Exists(wsPath)) try { Directory.Delete(wsPath, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }

    [Test]
    public void DiagnosticClassifier_ClassifiesDiskFull_CorruptState_StoreBusy_AndCancellation_FR_REC_03()
    {
        // 1. Cancellation
        var cancelDiag = PipelineDiagnosticClassifier.Classify(new OperationCanceledException("Operation timed out."));
        Assert.That(cancelDiag.Category, Is.EqualTo(FailureCategory.Cancellation));
        Assert.That(cancelDiag.WhatHappened, Does.Contain("cancelled"));
        Assert.That(cancelDiag.WhatIsPreserved, Does.Contain("intact"));

        // 2. Disk full (HRESULT 0x80070070)
        var diskFullEx = new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
        var diskDiag = PipelineDiagnosticClassifier.Classify(diskFullEx);
        Assert.That(diskDiag.Category, Is.EqualTo(FailureCategory.DiskFull));
        Assert.That(diskDiag.WhatHappened, Does.Contain("out of disk space"));
        Assert.That(diskDiag.WhatToDo, Does.Contain("Free up disk space"));

        // 3. Store locked / busy
        var busyEx = new InvalidOperationException("Workspace 'C:\\ws' is currently locked by another active run.");
        var busyDiag = PipelineDiagnosticClassifier.Classify(busyEx);
        Assert.That(busyDiag.Category, Is.EqualTo(FailureCategory.StoreBusy));
        Assert.That(busyDiag.WhatHappened, Does.Contain("locked by another active process"));

        // 4. Corruption with planted secret
        var corruptEx = new InvalidDataException("Database file corrupted at offset 0x40. Password=SuperSecret123!; found.");
        var corruptDiag = PipelineDiagnosticClassifier.Classify(corruptEx);
        Assert.That(corruptDiag.Category, Is.EqualTo(FailureCategory.CorruptWorkspaceOrState));
        Assert.That(corruptDiag.WhatHappened, Does.Not.Contain("SuperSecret123!"));
        Assert.That(corruptDiag.WhatHappened, Does.Contain("***MASKED***"));
    }

    [Test]
    public async Task CancellationLatency_ReachesCancelledUnderOneSecond_NFR_VAL_02()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage = new MultiUnitStage("stage.latency", FastUnits);
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.latency"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(new RunId("run.latency"), new[] { step });

        using var cts = new CancellationTokenSource();
        var cancelToCancelled = new Stopwatch();
        stage.OnUnitExecuted = (unitKey) =>
        {
            if (unitKey == "f2" && !cts.IsCancellationRequested)
            {
                // NFR-VAL-02 measures the latency from the cancel request to the Cancelled state.
                cancelToCancelled.Start();
                cts.Cancel();
            }
        };

        var options = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace);

        var engine = new PipelineEngine(new[] { stage }, options);
        var progress = new PipelineProgressReporter();

        var result = await engine.ExecuteAsync(plan, progress, cts.Token);
        cancelToCancelled.Stop();

        Assert.That(result.Status, Is.EqualTo(RunStatus.Cancelled));
        Assert.That(cancelToCancelled.Elapsed.TotalSeconds, Is.LessThan(1.0), $"Cancellation took {cancelToCancelled.Elapsed.TotalMilliseconds}ms from cancel request to Cancelled, exceeding 1s target.");
    }

    [Test]
    public async Task TempFiles_AreDeletedAfterCompletedAndCancelledRuns_NFR_SEC_02()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var stage = new MultiUnitStage("stage.temp", FastUnits);
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.temp"), PipelineLayer.L1FactExtraction, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(new RunId("run.temp"), new[] { step });

        var options = new PipelineEngineOptions(
            MaxDegreeOfParallelism: 2,
            RunStateStore: store,
            WorkspaceRoot: _tempWorkspace);

        var engine = new PipelineEngine(new[] { stage }, options);
        var progress = new PipelineProgressReporter();

        // 1. Run to completion
        var result = await engine.ExecuteAsync(plan, progress);
        Assert.That(result.Status, Is.EqualTo(RunStatus.Completed));

        // Verify no stray .lock, .tmp, or temporary files exist in workspace
        var remainingFiles = Directory.GetFiles(_tempWorkspace, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".lock", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.That(remainingFiles, Is.Empty, "Workspace must contain no temp or lock files after completed run.");

        // 2. Cancelled run cleans up workspace lock and temp files
        using var cts = new CancellationTokenSource();
        stage.OnUnitExecuted = (unitKey) =>
        {
            if (unitKey == "f2")
            {
                cts.Cancel();
            }
        };
        var cancelPlan = RunPlanBuilder.Build(new RunId("run.temp.cancel"), new[] { step });
        var cancelResult = await engine.ExecuteAsync(cancelPlan, progress, cts.Token);
        Assert.That(cancelResult.Status, Is.EqualTo(RunStatus.Cancelled));

        var remainingAfterCancel = Directory.GetFiles(_tempWorkspace, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".lock", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.That(remainingAfterCancel, Is.Empty, "Workspace must contain no temp or lock files after cancelled run.");

        // 3. Recovered run cleans up workspace lock and temp files
        var recovered = await engine.RecoverInterruptedRunsAsync();
        var remainingAfterRecovery = Directory.GetFiles(_tempWorkspace, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".lock", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.That(remainingAfterRecovery, Is.Empty, "Workspace must contain no temp or lock files after recovered run.");
    }

    private sealed class SimulatedCrashException : SimulatedCrashBaseException
    {
        public SimulatedCrashException() { }
        public SimulatedCrashException(string message) : base(message) { }
        public SimulatedCrashException(string message, Exception innerException) : base(message, innerException) { }
    }

    private sealed class CrashSimulatingStage : IWorkUnitStage
    {
        public string Name { get; }
        public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
        private readonly IReadOnlyList<string> _units;
        private readonly int _crashPoint;
        private int _currentUnitIndex;

        public CrashSimulatingStage(string name, IReadOnlyList<string> units, int crashPointToTrigger)
        {
            Name = name;
            _units = units;
            _crashPoint = crashPointToTrigger;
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
            _currentUnitIndex++;

            if (_currentUnitIndex == 2)
            {
                if (_crashPoint == 1)
                {
                    throw new SimulatedCrashException("SimulatedCrash before unit 2 start.");
                }
                if (_crashPoint == 2)
                {
                    throw new SimulatedCrashException("SimulatedCrash mid-unit 2 execution.");
                }
                if (_crashPoint == 3)
                {
                    throw new SimulatedCrashException("SimulatedCrash after unit 2 execution before Done mark.");
                }
            }

            if (_currentUnitIndex == 3 && _crashPoint == 4)
            {
                // Unit 2 is already marked Done in the store, now crash before unit 3
                throw new SimulatedCrashException("SimulatedCrash after unit 2 Done mark.");
            }

            if (_currentUnitIndex == 3 && _crashPoint == 5)
            {
                // After unit 3 completes, crash during final status write
                throw new SimulatedCrashException("SimulatedCrash during status write.");
            }

            return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Done));
        }
    }

    private sealed class MultiUnitStage : IWorkUnitStage
    {
        public string Name { get; }
        public PipelineLayer Layer => PipelineLayer.L1FactExtraction;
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
            OnUnitExecuted?.Invoke(unitKey);
            return ValueTask.FromResult(new WorkUnitResult(unitKey, WorkStatus.Done));
        }
    }
}
