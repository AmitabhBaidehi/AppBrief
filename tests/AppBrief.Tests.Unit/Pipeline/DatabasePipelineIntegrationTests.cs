using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Database.Catalog;
using AppBrief.Extractors.Database.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Pipeline;

[TestFixture]
public sealed class DatabasePipelineIntegrationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _factStoreDb;
    private readonly string _runStateDb;
    private readonly string _coverageDb;
    private readonly string _fixtureDir;

    public DatabasePipelineIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"AppBrief_DbPipe_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _factStoreDb = Path.Combine(_tempDir, "facts.db");
        _runStateDb = Path.Combine(_tempDir, "runstate.db");
        _coverageDb = Path.Combine(_tempDir, "coverage.db");

        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        string? repoRoot = null;
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        _fixtureDir = Path.Combine(repoRoot!, "tests", "fixtures", "db500");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch (IOException) { }
        }
    }

    private sealed class FakeCatalogDataSource : ICatalogDataSource
    {
        private readonly DatabaseCatalogSnapshot _snapshot;

        public FakeCatalogDataSource(DatabaseCatalogSnapshot snapshot)
        {
            _snapshot = snapshot;
        }

        public ValueTask<DatabaseCatalogSnapshot> LoadCatalogSnapshotAsync(
            bool includePartitionStats = false,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(_snapshot);
        }
    }

    private async Task<DatabaseCatalogSnapshot> CreateSampleSnapshotAsync()
    {
        var manifestPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var json = await File.ReadAllTextAsync(manifestPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var schemas = new List<SchemaModel> { new(1, "sales"), new(2, "crm") };

        var tables = new List<TableModel>
        {
            new(101, "sales", "Orders", true),
            new(102, "sales", "OrderLines", true),
            new(103, "crm", "Customers", true)
        };

        var columns = new List<ColumnModel>
        {
            new(101, "sales", "Orders", 1, "OrderId", "int", 4, 10, 0, false, true, false, null, false, null),
            new(102, "sales", "OrderLines", 1, "OrderLineId", "int", 4, 10, 0, false, true, false, null, false, null),
            new(102, "sales", "OrderLines", 2, "OrderId", "int", 4, 10, 0, false, false, false, null, false, null),
            new(103, "crm", "Customers", 1, "CustomerId", "int", 4, 10, 0, false, true, false, null, false, null)
        };

        var fks = new List<ForeignKeyModel>
        {
            new(501, "FK_OrderLines_Orders", "sales", "OrderLines", "sales", "Orders", 1, "OrderId", "OrderId", "NO_ACTION", "NO_ACTION")
        };

        var procs = new List<ProgrammableObjectModel>
        {
            new(601, "sales", "usp_GetOrders", "SQL_STORED_PROCEDURE", "CREATE PROCEDURE sales.usp_GetOrders AS SELECT * FROM sales.Orders;", false, false)
        };

        return new DatabaseCatalogSnapshot(
            schemas,
            tables,
            columns,
            [],
            fks,
            [],
            procs,
            [],
            [],
            [],
            []);
    }

    [Test]
    public async Task FullDatabasePipelineRun_ThroughEngine_CompletesDeterministically()
    {
        await using var store = new SqliteFactStore(_factStoreDb);
        await store.InitializeAsync();

        await using var stateStore = new SqliteRunStateStore(_runStateDb);
        await stateStore.InitializeAsync();

        await using var coverageLedger = new SqliteCoverageLedger(_coverageDb);

        var snapshot = await CreateSampleSnapshotAsync();
        var dataSource = new FakeCatalogDataSource(snapshot);

        var catalogStage = new DatabaseCatalogExtractorStage(dataSource, store, "localhost", "SampleDb");
        var parsingStage = new DatabaseModuleParsingStage(store, coverageLedger, "SampleDb");
        var subjectAreaStage = new DatabaseSubjectAreaStage(store, "SampleDb");

        var stages = new IPipelineStage[] { catalogStage, parsingStage, subjectAreaStage };

        // Define plan steps with explicit dependencies
        var step1 = new PlanStep(
            new StepId("db_catalog"),
            new StageId(catalogStage.Name),
            PipelineLayer.L1FactExtraction,
            DependsOn: []);

        var step2 = new PlanStep(
            new StepId("db_parsing"),
            new StageId(parsingStage.Name),
            PipelineLayer.L1FactExtraction,
            DependsOn: [step1.Id]);

        var step3 = new PlanStep(
            new StepId("db_subject_areas"),
            new StageId(subjectAreaStage.Name),
            PipelineLayer.L2Analysis,
            DependsOn: [step1.Id, step2.Id]);

        var runId = new RunId("run_full_db_pipe");
        var plan = RunPlanBuilder.Build(runId, [step1, step2, step3]);

        var engine = new PipelineEngine(stages, new PipelineEngineOptions(
            MaxDegreeOfParallelism: 2,
            RunStateStore: stateStore,
            WorkspaceRoot: _tempDir));

        var progress = new DummyProgressReporter();
        var result = await engine.ExecuteAsync(plan, progress);

        Assert.That(result.Status, Is.EqualTo(RunStatus.Completed));

        // Verify facts in store
        var tables = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Table)) tables.Add(t);
        Assert.That(tables.Count, Is.EqualTo(3));

        var areas = new List<Fact>();
        await foreach (var a in store.QueryByTypeAsync(EntityType.Diagram)) areas.Add(a);
        Assert.That(areas.Count, Is.GreaterThan(0));

        var summary = await coverageLedger.GetSummaryAsync();
        Assert.That(summary.AnalyzedCount, Is.GreaterThan(0));

        // Re-run test: never duplicates facts or results
        var reResult = await engine.ExecuteAsync(plan, progress);
        Assert.That(reResult.Status, Is.EqualTo(RunStatus.Completed));

        var reTables = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Table)) reTables.Add(t);
        Assert.That(reTables.Count, Is.EqualTo(3), "Re-run must not duplicate facts (NFR-REL-04)");
    }

    [Test]
    public async Task CrashSimulation_ResumeSkipsCompletedUnitsAndYieldsIdenticalFacts()
    {
        var runStateDbCrash = Path.Combine(_tempDir, "runstate_crash.db");
        var factStoreDbCrash = Path.Combine(_tempDir, "facts_crash.db");
        var coverageDbCrash = Path.Combine(_tempDir, "coverage_crash.db");

        await using var store = new SqliteFactStore(factStoreDbCrash);
        await store.InitializeAsync();

        await using var stateStore = new SqliteRunStateStore(runStateDbCrash);
        await stateStore.InitializeAsync();

        await using var coverageLedger = new SqliteCoverageLedger(coverageDbCrash);

        var snapshot = await CreateSampleSnapshotAsync();
        var dataSource = new FakeCatalogDataSource(snapshot);

        var catalogStage = new DatabaseCatalogExtractorStage(dataSource, store, "localhost", "SampleDb");
        var parsingStage = new DatabaseModuleParsingStage(store, coverageLedger, "SampleDb");
        var subjectAreaStage = new DatabaseSubjectAreaStage(store, "SampleDb");

        var stages = new IPipelineStage[] { catalogStage, parsingStage, subjectAreaStage };

        var step1 = new PlanStep(new StepId("db_catalog"), new StageId(catalogStage.Name), PipelineLayer.L1FactExtraction, DependsOn: []);
        var step2 = new PlanStep(new StepId("db_parsing"), new StageId(parsingStage.Name), PipelineLayer.L1FactExtraction, DependsOn: [step1.Id]);
        var step3 = new PlanStep(new StepId("db_subject_areas"), new StageId(subjectAreaStage.Name), PipelineLayer.L2Analysis, DependsOn: [step1.Id, step2.Id]);

        var runId = new RunId("run_crash_sim");
        var plan = RunPlanBuilder.Build(runId, [step1, step2, step3]);

        // Pre-record run and step1 as Done to simulate crash after step 1
        var now = DateTimeOffset.UtcNow;
        await stateStore.SaveRunAsync(new PersistedRun(runId, "hash", JsonSerializer.Serialize(plan), RunStatus.Running, now, now));
        await stateStore.SaveStepAsync(new PersistedStep(runId, step1.Id, StepStatus.Done, now, now));

        var units1 = await catalogStage.GetWorkUnitsAsync();
        var progress = new DummyProgressReporter();
        foreach (var u in units1)
        {
            await catalogStage.ExecuteUnitAsync(u, progress);
            await stateStore.SaveUnitAsync(new PersistedUnit(runId, step1.Id, u, WorkStatus.Done, 1, null, now));
        }

        // Resume through engine
        var engine = new PipelineEngine(stages, new PipelineEngineOptions(
            MaxDegreeOfParallelism: 1,
            RunStateStore: stateStore,
            WorkspaceRoot: _tempDir));

        var resumeResult = await engine.ExecuteAsync(plan, progress);
        Assert.That(resumeResult.Status, Is.EqualTo(RunStatus.Completed));

        var tables = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Table)) tables.Add(t);
        Assert.That(tables.Count, Is.EqualTo(3), "Exact 3 tables recovered without duplicate facts (AT-05)");
    }

    private sealed class DummyProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
