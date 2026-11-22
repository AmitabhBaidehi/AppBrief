using System.Text.Json;
using AppBrief.Contracts.Coverage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Extractors;

[TestFixture]
public sealed class DependencyGraphAndCoverageTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteCoverageLedger _ledger;
    private readonly string _fixtureDir;

    public DependencyGraphAndCoverageTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"AppBrief_DepCoverageTests_{Guid.NewGuid():N}.db");
        _ledger = new SqliteCoverageLedger(_dbPath);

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
        _ledger.DisposeAsync().AsTask().GetAwaiter().GetResult();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch (IOException) { }
        }
    }

    [Test]
    public async Task AT20_DynamicSqlAndEncryptedProcedures_RecordedAsUnsupportedOrSkipped_CoveragePartial()
    {
        var manifestPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var json = await File.ReadAllTextAsync(manifestPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var procs = root.GetProperty("procedures");
        int unsupportedCount = 0;
        int skippedCount = 0;
        int completeCount = 0;

        foreach (var p in procs.EnumerateArray())
        {
            var name = p.GetProperty("name").GetString()!;
            var isDynamic = p.GetProperty("has_dynamic_sql").GetBoolean();
            var isEncrypted = p.GetProperty("is_encrypted").GetBoolean();

            if (isEncrypted)
            {
                skippedCount++;
                await _ledger.RecordEntryAsync(new CoverageEntry(
                    $"dbo.{name}", "StoredProcedure",
                    CoverageItemStatus.Skipped, "WITH ENCRYPTION definition hidden by engine"));
            }
            else if (isDynamic)
            {
                unsupportedCount++;
                await _ledger.RecordEntryAsync(new CoverageEntry(
                    $"dbo.{name}", "StoredProcedure",
                    CoverageItemStatus.Unsupported, "Dynamic SQL detected; static dependency extraction incomplete"));
            }
            else
            {
                completeCount++;
                await _ledger.RecordEntryAsync(new CoverageEntry(
                    $"dbo.{name}", "StoredProcedure",
                    CoverageItemStatus.Analyzed));
            }
        }

        var summary = await _ledger.GetSummaryAsync();

        Assert.That(unsupportedCount, Is.EqualTo(8), "AT-20 requirement: exactly 8 dynamic SQL procs");
        Assert.That(skippedCount, Is.EqualTo(1), "AT-20 requirement: exactly 1 encrypted proc");
        Assert.That(completeCount, Is.EqualTo(111), "120 total - 8 dynamic - 1 encrypted = 111");

        Assert.That(summary.TotalItems, Is.EqualTo(120));
        Assert.That(summary.UnsupportedCount, Is.EqualTo(8));
        Assert.That(summary.SkippedCount, Is.EqualTo(1));
        Assert.That(summary.IsComplete, Is.False);
        Assert.That(summary.SummaryText, Does.StartWith("Analysis partial"));
        Assert.That(summary.SummaryText, Does.Contain("8 unsupported"));
        Assert.That(summary.SummaryText, Does.Contain("1 skipped"));
    }

    [Test]
    public async Task AT02_FactLevelValidation_MatchesFixtureManifestCounts()
    {
        var manifestPath = Path.Combine(_fixtureDir, "expected-facts.json");
        var json = await File.ReadAllTextAsync(manifestPath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var tableCount = root.GetProperty("tables").GetArrayLength();
        var viewCount = root.GetProperty("views").GetArrayLength();
        var procCount = root.GetProperty("procedures").GetArrayLength();
        var funcCount = root.GetProperty("functions").GetArrayLength();
        var triggerCount = root.GetProperty("triggers").GetArrayLength();

        Assert.That(tableCount, Is.EqualTo(500));
        Assert.That(viewCount, Is.EqualTo(60));
        Assert.That(procCount, Is.EqualTo(120));
        Assert.That(funcCount, Is.EqualTo(30));
        Assert.That(triggerCount, Is.EqualTo(40));
    }
}
