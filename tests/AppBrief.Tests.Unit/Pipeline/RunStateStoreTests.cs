using AppBrief.Contracts.Pipeline;
using AppBrief.FactStore.Migrations;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using AppBrief.Pipeline.Progress;
using Microsoft.Data.Sqlite;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public class RunStateStoreTests
{
    private string _tempDbPath = null!;
    private string _tempWorkspace = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_RunState_" + Guid.NewGuid().ToString("N") + ".db");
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
    public async Task Migration003_FreshDatabaseAndUpgradeFrom002_Succeeds()
    {
        // 1. Fresh database migrates to v3
        await using (var freshStore = new SqliteRunStateStore(_tempDbPath))
        {
            await freshStore.InitializeAsync();
        }

        await using (var conn = new SqliteConnection($"Data Source={_tempDbPath}"))
        {
            await conn.OpenAsync();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT MAX(version) FROM schema_version;";
            var v = Convert.ToInt32(await cmd.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(v, Is.EqualTo(3));
        }

        // 2. Database with v1 & v2 upgrades to v3 cleanly
        var upgradeDb = Path.Combine(Path.GetTempPath(), "AppBrief_Upgrade_" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            await using (var conn = new SqliteConnection($"Data Source={upgradeDb}"))
            {
                await conn.OpenAsync();
                var runnerV2 = new MigrationRunner(new ISchemaMigration[]
                {
                    new Migration001_InitialSchema(),
                    new Migration002_ProvenanceAndRelationshipMetadata()
                });
                runnerV2.Migrate(conn);
            }

            await using (var upgradedStore = new SqliteRunStateStore(upgradeDb))
            {
                await upgradedStore.InitializeAsync();
            }

            await using (var conn = new SqliteConnection($"Data Source={upgradeDb}"))
            {
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT MAX(version) FROM schema_version;";
                var v = Convert.ToInt32(await cmd.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(v, Is.EqualTo(3));
            }
        }
        finally
        {
            if (File.Exists(upgradeDb))
            {
                try { File.Delete(upgradeDb); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }

    [Test]
    public async Task Run_Step_And_Unit_Persistence_RoundTrips_Deterministically()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var runId = new RunId("run-2026-001");
        var now = DateTimeOffset.UtcNow;
        var run = new PersistedRun(runId, "hash123", "{\"steps\":[]}", RunStatus.Running, now, now);

        await store.SaveRunAsync(run);
        var loadedRun = await store.GetRunAsync(runId);
        Assert.That(loadedRun, Is.Not.Null);
        Assert.That(loadedRun!.RunId, Is.EqualTo(runId));
        Assert.That(loadedRun.Status, Is.EqualTo(RunStatus.Running));

        // Save steps
        var step1 = new PersistedStep(runId, new StepId("step.1"), StepStatus.Done, now, now.AddSeconds(1));
        var step2 = new PersistedStep(runId, new StepId("step.2"), StepStatus.Running, now.AddSeconds(1));
        await store.SaveStepAsync(step2); // out of order
        await store.SaveStepAsync(step1);

        var steps = await store.GetStepsAsync(runId);
        Assert.That(steps.Count, Is.EqualTo(2));
        Assert.That(steps[0].StepId, Is.EqualTo(new StepId("step.1"))); // deterministic order
        Assert.That(steps[1].StepId, Is.EqualTo(new StepId("step.2")));

        // Save units
        var u1 = new PersistedUnit(runId, new StepId("step.1"), "fileB.cs", WorkStatus.Done, 1, null, now);
        var u2 = new PersistedUnit(runId, new StepId("step.1"), "fileA.cs", WorkStatus.Done, 1, null, now);
        await store.SaveUnitAsync(u1);
        await store.SaveUnitAsync(u2);

        var units = await store.GetUnitsAsync(runId, new StepId("step.1"));
        Assert.That(units.Count, Is.EqualTo(2));
        Assert.That(units[0].UnitKey, Is.EqualTo("fileA.cs")); // deterministic unit_key order
        Assert.That(units[1].UnitKey, Is.EqualTo("fileB.cs"));
    }

    [Test]
    public async Task WorkspaceLock_SingleActiveRun_SecondAcquireFailsWithActionableDiagnostic()
    {
        await using var store = new SqliteRunStateStore(_tempDbPath);
        await store.InitializeAsync();

        var runId1 = new RunId("run-1");
        var runId2 = new RunId("run-2");

        // 1. First lock succeeds
        var lock1 = await store.TryAcquireWorkspaceLockAsync(runId1, _tempWorkspace);
        Assert.That(lock1, Is.Not.Null);

        // 2. Second lock fails
        var lock2 = await store.TryAcquireWorkspaceLockAsync(runId2, _tempWorkspace);
        Assert.That(lock2, Is.Null, "Second concurrent run must be refused lock.");

        // PipelineEngine throws InvalidOperationException with actionable diagnostic when lock is refused
        var step = new PlanStep(new StepId("step.1"), new StageId("stage.1"), PipelineLayer.L0Inventory, Array.Empty<StepId>());
        var plan = RunPlanBuilder.Build(runId2, new[] { step });
        var engine = new PipelineEngine(Array.Empty<IPipelineStage>(), new PipelineEngineOptions(RunStateStore: store, WorkspaceRoot: _tempWorkspace));

        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await engine.ExecuteAsync(plan, new PipelineProgressReporter());
        });

        Assert.That(ex!.Message, Does.Contain("What happened:"));
        Assert.That(ex.Message, Does.Contain("What to do:"));
        Assert.That(ex.Message, Does.Contain("locked by another active run"));

        // 3. Release first lock
        await lock1!.DisposeAsync();

        // 4. Now second lock succeeds
        var lock3 = await store.TryAcquireWorkspaceLockAsync(runId2, _tempWorkspace);
        Assert.That(lock3, Is.Not.Null);
        await lock3!.DisposeAsync();
    }
}
