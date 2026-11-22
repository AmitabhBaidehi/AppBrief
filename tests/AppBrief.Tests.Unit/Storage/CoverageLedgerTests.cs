using AppBrief.Contracts.Coverage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Storage;

[TestFixture]
public sealed class CoverageLedgerTests
{
    private string _dbPath = null!;
    private SqliteCoverageLedger _ledger = null!;

    [SetUp]
    public void SetUp()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"AppBrief_CoverageTests_{Guid.NewGuid():N}.db");
        _ledger = new SqliteCoverageLedger(_dbPath);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _ledger.DisposeAsync();
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch (IOException) { }
        }
    }

    [Test]
    public async Task CompleteLedger_ProducesCompleteSummary()
    {
        await _ledger.RecordEntryAsync(new CoverageEntry("dbo.Customers", "Table", CoverageItemStatus.Analyzed));
        await _ledger.RecordEntryAsync(new CoverageEntry("dbo.GetCustomer", "StoredProcedure", CoverageItemStatus.Analyzed));

        var summary = await _ledger.GetSummaryAsync();

        Assert.That(summary.TotalItems, Is.EqualTo(2));
        Assert.That(summary.AnalyzedCount, Is.EqualTo(2));
        Assert.That(summary.IsComplete, Is.True);
        Assert.That(summary.SummaryText, Does.Contain("Analysis complete"));
    }

    [Test]
    public async Task PartialLedger_ProducesPartialSummaryWithBreakdown()
    {
        await _ledger.RecordEntryAsync(new CoverageEntry("dbo.Orders", "Table", CoverageItemStatus.Analyzed));
        await _ledger.RecordEntryAsync(new CoverageEntry("dbo.DynamicSearch", "StoredProcedure", CoverageItemStatus.Unsupported, "Dynamic SQL detected"));
        await _ledger.RecordEntryAsync(new CoverageEntry("dbo.EncryptedProc", "StoredProcedure", CoverageItemStatus.Skipped, "WITH ENCRYPTION definition unavailable"));

        var summary = await _ledger.GetSummaryAsync();

        Assert.That(summary.TotalItems, Is.EqualTo(3));
        Assert.That(summary.AnalyzedCount, Is.EqualTo(1));
        Assert.That(summary.UnsupportedCount, Is.EqualTo(1));
        Assert.That(summary.SkippedCount, Is.EqualTo(1));
        Assert.That(summary.IsComplete, Is.False);
        Assert.That(summary.SummaryText, Does.StartWith("Analysis partial"));
        Assert.That(summary.SummaryText, Does.Not.Contain("Complete analysis"));
    }
}
