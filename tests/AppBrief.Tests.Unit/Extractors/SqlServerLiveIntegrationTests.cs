using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Database.Catalog;
using AppBrief.Extractors.Database.Connection;
using AppBrief.Extractors.Database.Queries;
using AppBrief.Extractors.Database.Stage;
using AppBrief.FactStore.Storage;
using AppBrief.Pipeline.Engine;
using AppBrief.Pipeline.Planning;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors;

[TestFixture]
[Category("Integration")]
public class SqlServerLiveIntegrationTests
{
    private string? _sqlServerInstance;
    private string _dbName = null!;
    private string _tempDbPath = null!;
    private string _repoRoot = null!;
    private string _schemaSqlPath = null!;
    private string _expectedFactsPath = null!;
    private string _plantedSecretsPath = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _sqlServerInstance = Environment.GetEnvironmentVariable("APPBRIEF_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(_sqlServerInstance))
        {
            _sqlServerInstance = "(localdb)\\MSSQLLocalDB";
        }

        var testDir = TestContext.CurrentContext.TestDirectory;
        var dir = new DirectoryInfo(testDir);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            {
                _repoRoot = dir.FullName;
                break;
            }
            dir = dir.Parent;
        }

        Assert.That(_repoRoot, Is.Not.Null, "Repository root must be discoverable.");
        var fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "db500");
        _schemaSqlPath = Path.Combine(fixtureDir, "schema.sql");
        _expectedFactsPath = Path.Combine(fixtureDir, "expected-facts.json");
        _plantedSecretsPath = Path.Combine(fixtureDir, "planted-secrets.json");

        // Verify SQL Server reachability
        try
        {
            var masterConnStr = new SqlConnectionStringBuilder
            {
                DataSource = _sqlServerInstance,
                InitialCatalog = "master",
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 5
            }.ConnectionString;

            using var conn = new SqlConnection(masterConnStr);
            conn.Open();
        }
        catch (SqlException ex)
        {
            Assert.Ignore($"SQL Server instance '{_sqlServerInstance}' is not reachable: {ex.Message}. Integration tests reported Inconclusive.");
        }
        catch (IOException ex)
        {
            Assert.Ignore($"SQL Server network/named pipe is not reachable: {ex.Message}. Integration tests reported Inconclusive.");
        }
    }

    [SetUp]
    public void SetUp()
    {
        _dbName = "AppBrief_Live_" + Guid.NewGuid().ToString("N")[..8];
        _tempDbPath = Path.Combine(Path.GetTempPath(), "AppBrief_LiveFactStore_" + Guid.NewGuid().ToString("N") + ".db");

        // Apply schema to throwaway database
        CreateThrowawayDatabase(_sqlServerInstance!, _dbName, _schemaSqlPath);
    }

    [TearDown]
    public void TearDown()
    {
        DropThrowawayDatabase(_sqlServerInstance!, _dbName);

        if (File.Exists(_tempDbPath))
        {
            try { File.Delete(_tempDbPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    [Test]
    public async Task LiveExtraction_500TableFixture_MatchesExpectedFactsAndMasksSecrets()
    {
        var options = new SqlConnectionOptions(
            server: _sqlServerInstance!,
            database: _dbName,
            authMode: SqlAuthMode.Windows,
            trustServerCertificate: true,
            connectTimeoutSeconds: 15,
            commandTimeoutSeconds: 60);

        await using var store = new SqliteFactStore(_tempDbPath);
        await store.InitializeAsync();

        var dataSource = new SqlServerCatalogDataSource(options);
        using var stage = new DatabaseCatalogExtractorStage(dataSource, store, _sqlServerInstance!, _dbName);

        var stopwatch = Stopwatch.StartNew();

        var units = await stage.GetWorkUnitsAsync();
        Assert.That(units.Count, Is.GreaterThan(10));

        var progress = new DummyProgressReporter();
        foreach (var unit in units)
        {
            var res = await stage.ExecuteUnitAsync(unit, progress);
            Assert.That(res.Status, Is.EqualTo(WorkStatus.Done), $"Unit {unit} must complete with Done status. Error: {res.ErrorMessage}");
        }

        stopwatch.Stop();
        await TestContext.Progress.WriteLineAsync($"Live extraction of 500-table fixture completed in: {stopwatch.ElapsedMilliseconds} ms ({stopwatch.Elapsed.TotalSeconds:F2} s)");

        // 1. Verify object counts
        var factsJson = await File.ReadAllTextAsync(_expectedFactsPath);
        using var factsDoc = JsonDocument.Parse(factsJson);
        var expectedRoot = factsDoc.RootElement;

        var tables = new List<Fact>();
        await foreach (var t in store.QueryByTypeAsync(EntityType.Table)) tables.Add(t);
        Assert.That(tables.Count, Is.EqualTo(500), "Expected exactly 500 tables extracted.");

        var views = new List<Fact>();
        await foreach (var v in store.QueryByTypeAsync(EntityType.View)) views.Add(v);
        Assert.That(views.Count, Is.EqualTo(60), "Expected exactly 60 views extracted.");

        var procsAndFuncs = new List<Fact>();
        await foreach (var p in store.QueryByTypeAsync(EntityType.Procedure)) procsAndFuncs.Add(p);
        // 120 procs + 30 functions + 40 triggers = 190 programmable objects (or 150 procs/funcs + 40 triggers)
        Assert.That(procsAndFuncs.Count, Is.EqualTo(190), "Expected 120 procedures + 30 functions + 40 triggers = 190 programmable objects.");

        var roles = new List<Fact>();
        await foreach (var r in store.QueryByTypeAsync(EntityType.Role)) roles.Add(r);
        Assert.That(roles.Count, Is.EqualTo(4), "Expected 4 custom roles extracted.");

        // 2. Deep verification of sample of 40 tables against expected-facts.json
        var expectedTablesMap = expectedRoot.GetProperty("tables").EnumerateArray()
            .ToDictionary(el => $"{el.GetProperty("schema").GetString()}.{el.GetProperty("name").GetString()}", el => el, StringComparer.OrdinalIgnoreCase);

        var sampleTables = tables.Take(40).ToList();
        foreach (var st in sampleTables)
        {
            Assert.That(expectedTablesMap.ContainsKey(st.Name), Is.True, $"Table {st.Name} must exist in expected-facts.json");
            var expTable = expectedTablesMap[st.Name];

            using var doc = JsonDocument.Parse(st.DisplayDataJson!);
            var actTable = doc.RootElement;

            // Table attributes
            var expHasPk = expTable.GetProperty("has_pk").GetBoolean();
            var actHasPk = actTable.GetProperty("HasPrimaryKey").GetBoolean();
            Assert.That(actHasPk, Is.EqualTo(expHasPk), $"has_pk mismatch for table {st.Name}");

            // Columns count and attributes
            var expCols = expTable.GetProperty("columns").EnumerateArray().ToList();
            var actCols = actTable.GetProperty("Columns").EnumerateArray().ToList();
            Assert.That(actCols.Count, Is.EqualTo(expCols.Count), $"Column count mismatch for table {st.Name}");

            var expColsMap = expCols.ToDictionary(c => c.GetProperty("name").GetString()!, c => c, StringComparer.OrdinalIgnoreCase);
            foreach (var actCol in actCols)
            {
                var colName = actCol.GetProperty("ColumnName").GetString()!;
                Assert.That(expColsMap.ContainsKey(colName), Is.True, $"Column {colName} must exist in expected table {st.Name}");
                var expCol = expColsMap[colName];

                var expType = expCol.GetProperty("type").GetString()!;
                var actType = actCol.GetProperty("DataTypeName").GetString()!;
                Assert.That(actType, Is.EqualTo(expType), $"Data type mismatch for {st.Name}.{colName}");

                var expNull = expCol.GetProperty("nullable").GetBoolean();
                var actNull = actCol.GetProperty("IsNullable").GetBoolean();
                Assert.That(actNull, Is.EqualTo(expNull), $"Nullable mismatch for {st.Name}.{colName}");

                var expIdent = expCol.GetProperty("is_identity").GetBoolean();
                var actIdent = actCol.GetProperty("IsIdentity").GetBoolean();
                Assert.That(actIdent, Is.EqualTo(expIdent), $"IsIdentity mismatch for {st.Name}.{colName}");

                var expComputed = expCol.GetProperty("is_computed").GetBoolean();
                var actComputed = actCol.GetProperty("IsComputed").GetBoolean();
                Assert.That(actComputed, Is.EqualTo(expComputed), $"IsComputed mismatch for {st.Name}.{colName}");
            }

            // Check constraints count
            var expChecks = expTable.GetProperty("check_constraints").EnumerateArray().ToList();
            var actChecks = actTable.GetProperty("CheckConstraints").EnumerateArray().ToList();
            Assert.That(actChecks.Count, Is.EqualTo(expChecks.Count), $"Check constraints count mismatch for {st.Name}");

            // Foreign keys count
            var expFks = expTable.GetProperty("foreign_keys").EnumerateArray().ToList();
            var actFks = actTable.GetProperty("ForeignKeys").EnumerateArray().ToList();
            Assert.That(actFks.Count, Is.EqualTo(expFks.Count), $"Foreign keys count mismatch for {st.Name}");
        }

        // 3. Verify no-PK tables
        var noPkTables = tables.Where(t => t.DisplayDataJson != null && t.DisplayDataJson.Contains("\"HasPrimaryKey\":false", StringComparison.Ordinal)).ToList();
        Assert.That(noPkTables.Count, Is.EqualTo(6), "Expected exactly 6 tables without primary key.");

        // 4. Verify encrypted procedure recorded as unreadable (FR-DB-12)
        var encProc = procsAndFuncs.FirstOrDefault(p => p.DisplayDataJson != null && p.DisplayDataJson.Contains("WITH ENCRYPTION", StringComparison.Ordinal));
        Assert.That(encProc, Is.Not.Null, "Encrypted procedure must be recorded.");
        Assert.That(encProc!.Confidence, Is.EqualTo(Confidence.NeedsReview));
        Assert.That(encProc.DisplayDataJson, Does.Contain("definition not readable: WITH ENCRYPTION"));

        // 5. Verify all 6 planted fake secrets are NEVER present unmasked (AT-07)
        var secretsJson = await File.ReadAllTextAsync(_plantedSecretsPath);
        using var secretsDoc = JsonDocument.Parse(secretsJson);
        foreach (var sec in secretsDoc.RootElement.EnumerateArray())
        {
            var secretVal = sec.GetProperty("secret_value").GetString()!;

            // Check tables
            foreach (var t in tables)
            {
                Assert.That(t.DisplayDataJson, Does.Not.Contain(secretVal), $"Secret {secretVal} leaked in table {t.Name}");
            }

            // Check procs/views
            foreach (var p in procsAndFuncs)
            {
                Assert.That(p.DisplayDataJson, Does.Not.Contain(secretVal), $"Secret {secretVal} leaked in procedure {p.Name}");
            }
            foreach (var v in views)
            {
                Assert.That(v.DisplayDataJson, Does.Not.Contain(secretVal), $"Secret {secretVal} leaked in view {v.Name}");
            }
        }
    }

    [Test]
    public async Task AT_19_ReadOnlyLeastPrivilegeUser_ExtractionSucceedsWithoutSourceMutation()
    {
        var testLogin = "AppBrief_RO_" + Guid.NewGuid().ToString("N")[..8];
        var testPassword = "ReadOnly_Passw0rd!" + Guid.NewGuid().ToString("N")[..6];

        CreateReadOnlyUser(_sqlServerInstance!, _dbName, testLogin, testPassword);
        try
        {
            // Snapshot sys.objects and checksum before extraction
            var beforeSnapshot = GetDatabaseSnapshot(_sqlServerInstance!, _dbName);

            // Connect using read-only user
            var options = new SqlConnectionOptions(
                server: _sqlServerInstance!,
                database: _dbName,
                authMode: SqlAuthMode.SqlPassword,
                userName: testLogin,
                password: testPassword,
                trustServerCertificate: true,
                connectTimeoutSeconds: 15,
                commandTimeoutSeconds: 60);

            await using var store = new SqliteFactStore(_tempDbPath);
            await store.InitializeAsync();

            var dataSource = new SqlServerCatalogDataSource(options);
            using var stage = new DatabaseCatalogExtractorStage(dataSource, store, _sqlServerInstance!, _dbName);

            var units = await stage.GetWorkUnitsAsync();
            var progress = new DummyProgressReporter();

            // Run sample units across schemas
            var sampleUnits = units.Where(u => u.Contains(".sales.", StringComparison.Ordinal) || u.Contains(".hr.", StringComparison.Ordinal) || string.Equals(u, "catalog.roles_and_permissions", StringComparison.Ordinal)).ToList();
            foreach (var unit in sampleUnits)
            {
                var res = await stage.ExecuteUnitAsync(unit, progress);
                Assert.That(res.Status, Is.EqualTo(WorkStatus.Done), $"Read-only user extraction failed on {unit}: {res.ErrorMessage}");
            }

            // Snapshot sys.objects after extraction
            var afterSnapshot = GetDatabaseSnapshot(_sqlServerInstance!, _dbName);

            Assert.That(afterSnapshot.ObjectCount, Is.EqualTo(beforeSnapshot.ObjectCount), "sys.objects count must remain identical.");
            Assert.That(afterSnapshot.MaxModifyDate, Is.EqualTo(beforeSnapshot.MaxModifyDate), "sys.objects modify_date must remain identical.");
            Assert.That(afterSnapshot.DefinitionsHash, Is.EqualTo(beforeSnapshot.DefinitionsHash), "Definitions hash must remain identical.");

            // Prove read-only user cannot query table rows (FR-DB-08, AT-19)
            var roConnStr = options.BuildConnectionString();
            await using var roConn = new SqlConnection(roConnStr);
            await roConn.OpenAsync();

            using var cmd = roConn.CreateCommand();
            cmd.CommandText = "SELECT TOP 1 * FROM sales.Orders;";

            var ex = Assert.ThrowsAsync<SqlException>(async () =>
            {
                await cmd.ExecuteReaderAsync();
            });

            Assert.That(ex!.Number, Is.EqualTo(229), "SELECT permission on user table rows must be denied (Error 229).");
        }
        finally
        {
            DropReadOnlyUser(_sqlServerInstance!, _dbName, testLogin);
        }
    }

    [Test]
    public async Task LiveEndToEndPipeline_Db500Fixture_MeasuresTimeAndPeakWorkingSet_NFR_PRF_05()
    {
        // Real least-privilege principal setup: SQL Server Login + User with CONNECT + VIEW DEFINITION only
        var testLogin = "AppBrief_E2E_" + Guid.NewGuid().ToString("N")[..8];
        var testPassword = "E2E_Passw0rd!" + Guid.NewGuid().ToString("N")[..6];

        CreateReadOnlyUser(_sqlServerInstance!, _dbName, testLogin, testPassword);

        var e2eTempDir = Path.Combine(Path.GetTempPath(), $"AppBrief_E2E_{Guid.NewGuid():N}");
        Directory.CreateDirectory(e2eTempDir);
        var e2eFactStoreDb = Path.Combine(e2eTempDir, "facts.db");
        var e2eCoverageDb = Path.Combine(e2eTempDir, "coverage.db");
        var e2eRunStateDb = Path.Combine(e2eTempDir, "runstate.db");

        try
        {
            // Snapshot before run for AT-19
            var beforeSnapshot = GetDatabaseSnapshot(_sqlServerInstance!, _dbName);

            var options = new SqlConnectionOptions(
                server: _sqlServerInstance!,
                database: _dbName,
                authMode: SqlAuthMode.SqlPassword,
                userName: testLogin,
                password: testPassword,
                trustServerCertificate: true,
                connectTimeoutSeconds: 15,
                commandTimeoutSeconds: 60);

            await using var factStore = new SqliteFactStore(e2eFactStoreDb);
            await factStore.InitializeAsync();

            await using var coverageLedger = new SqliteCoverageLedger(e2eCoverageDb);
            await using var runStateStore = new SqliteRunStateStore(e2eRunStateDb);
            await runStateStore.InitializeAsync();

            var dataSource = new SqlServerCatalogDataSource(options);
            var catalogStage = new DatabaseCatalogExtractorStage(dataSource, factStore, _sqlServerInstance!, _dbName);
            var parsingStage = new DatabaseModuleParsingStage(factStore, coverageLedger, _dbName);
            var subjectAreaStage = new DatabaseSubjectAreaStage(factStore, _dbName);

            var stages = new IPipelineStage[] { catalogStage, parsingStage, subjectAreaStage };

            var step1 = new PlanStep(new StepId("db_catalog"), new StageId(catalogStage.Name), PipelineLayer.L1FactExtraction, DependsOn: []);
            var step2 = new PlanStep(new StepId("db_parsing"), new StageId(parsingStage.Name), PipelineLayer.L1FactExtraction, DependsOn: [step1.Id]);
            var step3 = new PlanStep(new StepId("db_subject_areas"), new StageId(subjectAreaStage.Name), PipelineLayer.L2Analysis, DependsOn: [step1.Id, step2.Id]);

            var runId = new RunId("run_live_e2e_db500");
            var plan = RunPlanBuilder.Build(runId, [step1, step2, step3]);

            var engine = new PipelineEngine(stages, new PipelineEngineOptions(
                MaxDegreeOfParallelism: 4,
                RunStateStore: runStateStore,
                WorkspaceRoot: e2eTempDir));

            var progress = new DummyProgressReporter();

            // Measure wall time and peak memory
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var currentProc = Process.GetCurrentProcess();
            var sw = Stopwatch.StartNew();

            var result = await engine.ExecuteAsync(plan, progress);

            sw.Stop();
            currentProc.Refresh();
            long peakWorkingSetBytes = currentProc.PeakWorkingSet64;
            double peakWorkingSetMb = peakWorkingSetBytes / (1024.0 * 1024.0);
            double peakWorkingSetGb = peakWorkingSetBytes / (1024.0 * 1024.0 * 1024.0);

            await TestContext.Out.WriteLineAsync($"[Live E2E db500 Benchmark] Wall Time: {sw.Elapsed.TotalSeconds:F2} seconds, Peak Working Set: {peakWorkingSetMb:F2} MB ({peakWorkingSetGb:F3} GB)");

            // NFR-PRF-05: Under 2 minutes (120 seconds)
            Assert.That(sw.Elapsed.TotalSeconds, Is.LessThan(120.0), "Database extraction for 500 tables with procs and views must complete in under 2 minutes (NFR-PRF-05)");

            // NFR-PRF-02: Peak under 4 GB
            Assert.That(peakWorkingSetGb, Is.LessThan(4.0), "Peak working set must remain under 4 GB (NFR-PRF-02)");

            var failedSteps = result.StepResults.Where(s => s.Status != StepStatus.Done).ToList();
            foreach (var fs in failedSteps)
            {
                await TestContext.Out.WriteLineAsync($"Step {fs.StepId.Value} status: {fs.Status}");
                foreach (var ur in fs.UnitResults.Where(u => u.Status != WorkStatus.Done))
                {
                    await TestContext.Out.WriteLineAsync($"  Unit {ur.UnitKey}: {ur.Status} - {ur.ErrorMessage}");
                }
            }

            Assert.That(result.Status, Is.EqualTo(RunStatus.Completed));

            // Verify fact store output
            var tables = new List<Fact>();
            await foreach (var t in factStore.QueryByTypeAsync(EntityType.Table)) tables.Add(t);
            Assert.That(tables.Count, Is.EqualTo(500), "All 500 tables extracted.");

            var areas = new List<Fact>();
            await foreach (var a in factStore.QueryByTypeAsync(EntityType.Diagram)) areas.Add(a);
            Assert.That(areas.Count, Is.GreaterThan(0), "Subject area facts generated.");

            var coverageSummary = await coverageLedger.GetSummaryAsync();
            Assert.That(coverageSummary.TotalItems, Is.EqualTo(250), "All 250 programmable modules parsed (120 procs + 60 views + 30 functions + 40 triggers).");

            // AT-19 evidence for COMPLETE run
            var afterSnapshot = GetDatabaseSnapshot(_sqlServerInstance!, _dbName);
            Assert.That(afterSnapshot.ObjectCount, Is.EqualTo(beforeSnapshot.ObjectCount), "AT-19: sys.objects count unchanged after complete run.");
            Assert.That(afterSnapshot.MaxModifyDate, Is.EqualTo(beforeSnapshot.MaxModifyDate), "AT-19: max modify_date unchanged after complete run.");
            Assert.That(afterSnapshot.DefinitionsHash, Is.EqualTo(beforeSnapshot.DefinitionsHash), "AT-19: definitions hash unchanged after complete run.");

            // User-table SELECT denied on least privilege principal
            var roConnStr = options.BuildConnectionString();
            await using var roConn = new SqlConnection(roConnStr);
            await roConn.OpenAsync();
            using var testCmd = roConn.CreateCommand();
            testCmd.CommandText = "SELECT TOP 1 * FROM sales.Orders;";
            var ex = Assert.ThrowsAsync<SqlException>(async () => await testCmd.ExecuteReaderAsync());
            Assert.That(ex!.Number, Is.EqualTo(229), "AT-19: SELECT denied on user table rows (Error 229).");
        }
        finally
        {
            DropReadOnlyUser(_sqlServerInstance!, _dbName, testLogin);
            if (Directory.Exists(e2eTempDir))
            {
                try { Directory.Delete(e2eTempDir, recursive: true); } catch (IOException) { }
            }
        }
    }

    [Test]
    public async Task CancellationAndTimeout_CommandTimeoutAndCancelLatencyUnderOneSecond()
    {
        var options = new SqlConnectionOptions(
            server: _sqlServerInstance!,
            database: _dbName,
            authMode: SqlAuthMode.Windows,
            trustServerCertificate: true,
            connectTimeoutSeconds: 5,
            commandTimeoutSeconds: 2); // 2 second timeout

        await using var conn = new SqlConnection(options.BuildConnectionString());
        await conn.OpenAsync();

        // 1. Verify Command Timeout fires with timeout error
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandTimeout = 2;
            cmd.CommandText = "WAITFOR DELAY '00:00:05';";

            var ex = Assert.ThrowsAsync<SqlException>(async () =>
            {
                await cmd.ExecuteNonQueryAsync();
            });

            Assert.That(ex!.Number == -2 || ex.Message.Contains("Timeout", StringComparison.OrdinalIgnoreCase), Is.True, "Command timeout must fire.");
        }

        // 2. Verify Cancellation returns in under 1 second
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandTimeout = 30;
            cmd.CommandText = "WAITFOR DELAY '00:00:10';";

            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            var sw = Stopwatch.StartNew();

            var thrown = false;
            try
            {
                await cmd.ExecuteNonQueryAsync(cts.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is SqlException)
            {
                thrown = true;
            }

            sw.Stop();
            Assert.That(thrown, Is.True, "Cancellation should cancel execution and throw OperationCanceledException or SqlException.");
            Assert.That(sw.Elapsed.TotalSeconds, Is.LessThan(1.5), "Cancel must return within ~1 second.");
        }
    }

    private static void CreateThrowawayDatabase(string server, string databaseName, string schemaSqlPath)
    {
        var masterConnStr = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        }.ConnectionString;

        using (var conn = new SqlConnection(masterConnStr))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandTimeout = 60;
            cmd.CommandText = "IF DB_ID(@dbName) IS NOT NULL BEGIN DECLARE @sql NVARCHAR(MAX) = N'ALTER DATABASE [' + REPLACE(@dbName, ']', ']]') + N'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [' + REPLACE(@dbName, ']', ']]') + N'];'; EXEC sp_executesql @sql; END; DECLARE @createSql NVARCHAR(MAX) = N'CREATE DATABASE [' + REPLACE(@dbName, ']', ']]') + N'];'; EXEC sp_executesql @createSql;";
            cmd.Parameters.Add(new SqlParameter("@dbName", System.Data.SqlDbType.NVarChar, 128) { Value = databaseName });
            cmd.ExecuteNonQuery();
        }

        // Apply schema.sql via sqlcmd process to execute multi-batch GO statements reliably with hard timeout
        var psi = new ProcessStartInfo
        {
            FileName = "sqlcmd",
            Arguments = $"-S \"{server}\" -d \"{databaseName}\" -E -i \"{schemaSqlPath}\"",
            RedirectStandardOutput = false,
            RedirectStandardError = false,
            UseShellExecute = false
        };

        using var proc = Process.Start(psi)!;
        var completed = proc.WaitForExit(60000); // 60s hard timeout
        if (!completed)
        {
            try { proc.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            throw new TimeoutException("Timed out waiting for sqlcmd to apply schema.sql within 60 seconds.");
        }

        if (proc.ExitCode != 0)
        {
            throw new InvalidOperationException($"Failed to apply schema.sql: sqlcmd exited with code {proc.ExitCode}");
        }
    }

    private static void DropThrowawayDatabase(string server, string databaseName)
    {
        try
        {
            var masterConnStr = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = "master",
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 10
            }.ConnectionString;

            using var conn = new SqlConnection(masterConnStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandTimeout = 30;
            cmd.CommandText = "IF DB_ID(@dbName) IS NOT NULL BEGIN DECLARE @sql NVARCHAR(MAX) = N'ALTER DATABASE [' + REPLACE(@dbName, ']', ']]') + N'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [' + REPLACE(@dbName, ']', ']]') + N'];'; EXEC sp_executesql @sql; END;";
            cmd.Parameters.Add(new SqlParameter("@dbName", System.Data.SqlDbType.NVarChar, 128) { Value = databaseName });
            cmd.ExecuteNonQuery();
        }
        catch (SqlException) { }
        catch (IOException) { }
    }

    private static void CreateReadOnlyUser(string server, string databaseName, string login, string password)
    {
        var connStr = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        }.ConnectionString;

        using var conn = new SqlConnection(connStr);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
DECLARE @sql NVARCHAR(MAX) = N'CREATE LOGIN [' + REPLACE(@login, ']', ']]') + N'] WITH PASSWORD = ''' + REPLACE(@pwd, '''', '''''') + N''', CHECK_POLICY = OFF;
CREATE USER [' + REPLACE(@login, ']', ']]') + N'] FOR LOGIN [' + REPLACE(@login, ']', ']]') + N'];
GRANT CONNECT TO [' + REPLACE(@login, ']', ']]') + N'];
GRANT VIEW DEFINITION TO [' + REPLACE(@login, ']', ']]') + N'];';
EXEC sp_executesql @sql;";
        cmd.Parameters.Add(new SqlParameter("@login", System.Data.SqlDbType.NVarChar, 128) { Value = login });
        cmd.Parameters.Add(new SqlParameter("@pwd", System.Data.SqlDbType.NVarChar, 128) { Value = password });
        cmd.ExecuteNonQuery();
    }

    private static void DropReadOnlyUser(string server, string databaseName, string login)
    {
        try
        {
            var connStr = new SqlConnectionStringBuilder
            {
                DataSource = server,
                InitialCatalog = databaseName,
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 15
            }.ConnectionString;

            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
DECLARE @sql NVARCHAR(MAX) = N'
IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @login) DROP USER [' + REPLACE(@login, ']', ']]') + N'];
IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @login) DROP LOGIN [' + REPLACE(@login, ']', ']]') + N'];';
EXEC sp_executesql @sql, N'@login sysname', @login = @login;";
            cmd.Parameters.Add(new SqlParameter("@login", System.Data.SqlDbType.NVarChar, 128) { Value = login });
            cmd.ExecuteNonQuery();
        }
        catch (SqlException) { }
        catch (IOException) { }
    }

    private static (int ObjectCount, DateTime MaxModifyDate, string DefinitionsHash) GetDatabaseSnapshot(string server, string databaseName)
    {
        var connStr = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = databaseName,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 15
        }.ConnectionString;

        using var conn = new SqlConnection(connStr);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
SELECT COUNT(*), ISNULL(MAX(modify_date), '1900-01-01')
FROM sys.objects 
WHERE is_ms_shipped = 0;

SELECT definition 
FROM sys.sql_modules 
ORDER BY object_id;";

        using var reader = cmd.ExecuteReader();
        reader.Read();
        var count = reader.GetInt32(0);
        var maxDate = reader.GetDateTime(1);

        reader.NextResult();
        var sb = new StringBuilder();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                sb.Append(reader.GetString(0));
            }
        }

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        return (count, maxDate, hash);
    }

    private sealed class DummyProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
