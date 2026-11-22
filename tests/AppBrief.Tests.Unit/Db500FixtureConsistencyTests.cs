using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public class Db500FixtureConsistencyTests
{
    private string _repoRoot = null!;
    private string _fixtureDir = null!;

    [OneTimeSetUp]
    public void Setup()
    {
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
        _fixtureDir = Path.Combine(_repoRoot, "tests", "fixtures", "db500");
        Assert.That(Directory.Exists(_fixtureDir), Is.True, $"Fixture directory must exist at {_fixtureDir}");
    }

    [Test]
    public void FixtureManifest_ObjectCounts_MatchExpectedFacts()
    {
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        Assert.That(File.Exists(factsPath), Is.True);

        using var factsDoc = JsonDocument.Parse(File.ReadAllText(factsPath));
        var root = factsDoc.RootElement;

        var schemas = root.GetProperty("schemas").EnumerateArray().Select(s => s.GetString()).ToList();
        var tables = root.GetProperty("tables").EnumerateArray().ToList();
        var views = root.GetProperty("views").EnumerateArray().ToList();
        var procs = root.GetProperty("procedures").EnumerateArray().ToList();
        var funcs = root.GetProperty("functions").EnumerateArray().ToList();
        var triggers = root.GetProperty("triggers").EnumerateArray().ToList();
        var roles = root.GetProperty("roles").EnumerateArray().ToList();
        var plantedNoPk = root.GetProperty("planted_no_pk_tables").EnumerateArray().ToList();
        var plantedFksNoIdx = root.GetProperty("planted_fks_without_index").EnumerateArray().ToList();
        var dynamicSqlProcs = root.GetProperty("at20_dynamic_sql_procedures").EnumerateArray().ToList();

        Assert.That(schemas.Count, Is.EqualTo(12), "Must have exactly 12 schemas / subject areas");
        Assert.That(tables.Count, Is.EqualTo(500), "Must have exactly 500 tables");
        Assert.That(views.Count, Is.EqualTo(60), "Must have exactly 60 views");
        Assert.That(procs.Count, Is.EqualTo(120), "Must have exactly 120 stored procedures");
        Assert.That(funcs.Count, Is.EqualTo(30), "Must have exactly 30 functions");
        Assert.That(triggers.Count, Is.EqualTo(40), "Must have exactly 40 triggers");
        Assert.That(roles.Count, Is.EqualTo(4), "Must have exactly 4 roles");
        Assert.That(plantedNoPk.Count, Is.GreaterThanOrEqualTo(6), "Must have at least 6 tables without PK");
        Assert.That(plantedFksNoIdx.Count, Is.GreaterThanOrEqualTo(12), "Must have at least 12 FKs without supporting index");
        Assert.That(dynamicSqlProcs.Count, Is.EqualTo(8), "Must have 8 dynamic SQL procedures (AT-20)");

        // Every subject area has at least 15 tables
        var tablesPerSchema = tables
            .GroupBy(t => t.GetProperty("schema").GetString()!)
            .ToDictionary(g => g.Key, g => g.Count());

        foreach (var s in schemas)
        {
            Assert.That(tablesPerSchema.ContainsKey(s!), Is.True, $"Schema {s} must be present in tables");
            Assert.That(tablesPerSchema[s!], Is.GreaterThanOrEqualTo(15), $"Schema {s} must have >= 15 tables");
        }
    }

    [Test]
    public void SchemaSql_MatchesModelCounts_AndContainsNoDataInserts()
    {
        var schemaPath = Path.Combine(_fixtureDir, "schema.sql");
        Assert.That(File.Exists(schemaPath), Is.True);

        var sql = File.ReadAllText(schemaPath);

        // Scan DDL statement counts
        var createTableCount = Regex.Count(sql, @"(?m)^CREATE TABLE\b");
        var createViewCount = Regex.Count(sql, @"(?m)^CREATE VIEW\b");
        var createProcCount = Regex.Count(sql, @"(?m)^CREATE PROCEDURE\b");
        var createFuncCount = Regex.Count(sql, @"(?m)^CREATE FUNCTION\b");
        var createTriggerCount = Regex.Count(sql, @"(?m)^CREATE TRIGGER\b");

        Assert.That(createTableCount, Is.EqualTo(500), "CREATE TABLE count must match exactly 500");
        Assert.That(createViewCount, Is.EqualTo(60), "CREATE VIEW count must match exactly 60");
        Assert.That(createProcCount, Is.EqualTo(120), "CREATE PROCEDURE count must match exactly 120");
        Assert.That(createFuncCount, Is.EqualTo(30), "CREATE FUNCTION count must match exactly 30");
        Assert.That(createTriggerCount, Is.EqualTo(40), "CREATE TRIGGER count must match exactly 40");

        // Assert strictly NO INSERT INTO ... VALUES (ignoring header comments)
        var nonCommentSql = string.Join("\n", sql.Split('\n').Where(line => !line.TrimStart().StartsWith("--", StringComparison.Ordinal)));
        Assert.That(Regex.IsMatch(nonCommentSql, @"\bINSERT\s+INTO\b.*?\bVALUES\b", RegexOptions.IgnoreCase), Is.False,
            "schema.sql must contain NO row data inserts (FR-DB-08)");

        // Assert size is under 3MB
        var fileInfo = new FileInfo(schemaPath);
        Assert.That(fileInfo.Length, Is.LessThan(3 * 1024 * 1024), "schema.sql must be under 3 MB");
    }

    [Test]
    public void PlantedSecrets_ExistInSchemaSql_ExactlyAsListed_AT_07()
    {
        var secretsPath = Path.Combine(_fixtureDir, "planted-secrets.json");
        Assert.That(File.Exists(secretsPath), Is.True);

        var schemaPath = Path.Combine(_fixtureDir, "schema.sql");
        var sql = File.ReadAllText(schemaPath);

        using var secretsDoc = JsonDocument.Parse(File.ReadAllText(secretsPath));
        var secrets = secretsDoc.RootElement.EnumerateArray().ToList();

        Assert.That(secrets.Count, Is.EqualTo(6), "Must have exactly 6 planted fake secrets");

        foreach (var sec in secrets)
        {
            var secretVal = sec.GetProperty("secret_value").GetString()!;
            Assert.That(secretVal.StartsWith("FAKE_", StringComparison.Ordinal), Is.True, "Secret must be prefixed with FAKE_");
            Assert.That(sql, Does.Contain(secretVal), $"schema.sql must contain planted secret {secretVal}");
        }
    }

    [Test]
    public void Generator_Is100PercentDeterministic_ByteIdentical()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "AppBrief_GenTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(tempDir);
            var scriptPath = Path.Combine(_repoRoot, "tools", "generate-db500-fixture.py");

            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{scriptPath}\" \"{tempDir}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

            using var proc = Process.Start(psi)!;
            proc.WaitForExit();
            Assert.That(proc.ExitCode, Is.EqualTo(0), "Generator script must succeed");

            // Compare bytes of all generated files
            var files = new[] { "expected-facts.json", "planted-secrets.json", "schema.sql", "apply-db500.ps1", "README.md", Path.Combine("static-samples", "linked-server-direct.sql") };
            foreach (var f in files)
            {
                var committedBytes = File.ReadAllBytes(Path.Combine(_fixtureDir, f));
                var generatedBytes = File.ReadAllBytes(Path.Combine(tempDir, f));

                Assert.That(generatedBytes, Is.EqualTo(committedBytes), $"File {f} must be 100% byte-identical when regenerated.");
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }

    [Test]
    public void StaticSamples_LinkedServerDirect_ExistsAndNotReferencedInSchemaOrApplyScript()
    {
        var staticSamplePath = Path.Combine(_fixtureDir, "static-samples", "linked-server-direct.sql");
        Assert.That(File.Exists(staticSamplePath), Is.True, "Static sample linked-server-direct.sql must exist.");

        // Listed in expected-facts.json manifest
        var factsPath = Path.Combine(_fixtureDir, "expected-facts.json");
        using var factsDoc = JsonDocument.Parse(File.ReadAllText(factsPath));
        var staticSamples = factsDoc.RootElement.GetProperty("static_samples").EnumerateArray().ToList();
        Assert.That(staticSamples, Is.Not.Empty);
        var hasSample = staticSamples.Any(s => s.GetProperty("file").GetString() == "static-samples/linked-server-direct.sql");
        Assert.That(hasSample, Is.True, "linked-server-direct.sql must be cataloged in expected-facts.json static_samples");

        // Must NOT be executed or referenced by schema.sql or apply-db500.ps1
        var schemaSql = File.ReadAllText(Path.Combine(_fixtureDir, "schema.sql"));
        var applyPs1 = File.ReadAllText(Path.Combine(_fixtureDir, "apply-db500.ps1"));

        Assert.That(schemaSql, Does.Not.Contain("linked-server-direct.sql"));
        Assert.That(applyPs1, Does.Not.Contain("linked-server-direct.sql"));
        Assert.That(applyPs1, Does.Not.Contain("static-samples"));
    }
}
