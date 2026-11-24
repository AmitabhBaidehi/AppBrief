using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Documents.Coverage;
using AppBrief.Documents.Generators;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

/// <summary>
/// Entity coverage ledger and report: sections record the entities they mention, counts are derived from the Fact
/// Store, entities mentioned nowhere are flagged and exclusions keep their reasons (FR-FACT-05, FR-QG-03).
/// </summary>
[TestFixture]
public sealed class EntityCoverageTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);

    private string _tempDir = null!;

    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "AppBrief_Coverage_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TearDown]
    public void TearDown()
    {
        if (!Directory.Exists(_tempDir))
        {
            return;
        }

        try
        {
            Directory.Delete(_tempDir, true);
        }
        catch (IOException)
        {
            // A locked temporary file never fails the test result.
        }
    }

    [Test]
    public async Task Sections_RecordTheirFactIds_AndReportCountsComeFromTheStore()
    {
        await using var env = await CoverageEnvironment.CreateAsync(_tempDir);
        var document = await env.GenerateDocumentOneAsync();

        Assert.That(document.Sections.All(section => section.FactIds is not null), Is.True,
            "Every generated section must carry the fact identifiers it relies on");
        Assert.That(document.Sections.Sum(section => section.FactIds!.Count), Is.GreaterThan(0));

        await DocumentMentionRecorder.RecordAsync(1, document, env.Mentions);

        var report = await env.BuildReportAsync();

        var documentedIds = document.Sections.SelectMany(section => section.FactIds!).ToHashSet(StringComparer.Ordinal);
        var expectedDocumented = 0;
        foreach (var fact in await env.ReadFactsAsync())
        {
            if (documentedIds.Contains(fact.Id.Value))
            {
                expectedDocumented++;
            }
        }

        Assert.That(report.TotalDocumented, Is.EqualTo(expectedDocumented),
            "Documented counts must be derived from the facts, not typed constants");
        Assert.That(report.TotalFound, Is.EqualTo((await env.ReadFactsAsync()).Count));
        Assert.That(report.Rows, Is.Not.Empty);
    }

    [Test]
    public async Task EntityMentionedNowhere_IsFlaggedWithTypeAndLocation()
    {
        await using var env = await CoverageEnvironment.CreateAsync(_tempDir);
        var document = await env.GenerateDocumentOneAsync();
        await DocumentMentionRecorder.RecordAsync(1, document, env.Mentions);

        await env.FactStore.EnsureUnresolvedAsync(
            EntityType.Table,
            "table:never-mentioned",
            "OrphanTable",
            new SourceLocation("Database", null, "dbo.OrphanTable"),
            "The table could not be read.",
            CancellationToken.None);

        var report = await env.BuildReportAsync();

        var flagged = report.Unmentioned.SingleOrDefault(item => item.Name == "OrphanTable");
        Assert.That(flagged, Is.Not.Null, "An entity no section mentions must be flagged");
        Assert.That(flagged!.Type, Is.EqualTo(EntityType.UnresolvedReference));
        Assert.That(flagged.Location, Is.EqualTo("Database"));
        Assert.That(report.IsComplete, Is.False);
    }

    [Test]
    public async Task ExcludedItems_KeepTheirReasons()
    {
        await using var env = await CoverageEnvironment.CreateAsync(_tempDir);
        var document = await env.GenerateDocumentOneAsync();
        await DocumentMentionRecorder.RecordAsync(1, document, env.Mentions);

        await env.Coverage.RecordEntryAsync(new CoverageEntry(
            "Views/Shared/_Layout.cshtml",
            nameof(EntityType.Page),
            CoverageItemStatus.Skipped,
            "Excluded by the default exclusion rules (generated file).",
            null));

        var entries = new List<CoverageEntry>();
        await foreach (var entry in env.Coverage.GetAllEntriesAsync())
        {
            entries.Add(entry);
        }

        var excluded = entries.Single(item => item.ItemIdentifier == "Views/Shared/_Layout.cshtml");
        Assert.That(excluded.Reason, Does.Contain("default exclusion rules"));

        var report = await env.BuildReportAsync();
        var pageRow = report.Rows.SingleOrDefault(row => row.Type == EntityType.Page);
        Assert.That(pageRow, Is.Not.Null, "A type with only exclusions must still appear in the report");
        Assert.That(pageRow!.Excluded, Is.EqualTo(1));
        Assert.That(report.TotalExcluded, Is.EqualTo(1));
    }

    [Test]
    public async Task RecordingTheSameMentionsTwice_LeavesOneRowEach()
    {
        await using var env = await CoverageEnvironment.CreateAsync(_tempDir);
        var document = await env.GenerateDocumentOneAsync();

        await DocumentMentionRecorder.RecordAsync(1, document, env.Mentions);
        var firstCount = await env.CountMentionsAsync();

        await DocumentMentionRecorder.RecordAsync(1, document, env.Mentions);
        var secondCount = await env.CountMentionsAsync();

        Assert.That(firstCount, Is.GreaterThan(0));
        Assert.That(secondCount, Is.EqualTo(firstCount));
    }

    private sealed class CoverageEnvironment : IAsyncDisposable
    {
        private CoverageEnvironment(SqliteFactStore factStore, SqliteCoverageLedger coverage, SqliteEntityCoverageLedger mentions)
        {
            FactStore = factStore;
            Coverage = coverage;
            Mentions = mentions;
        }

        public SqliteFactStore FactStore { get; }

        public SqliteCoverageLedger Coverage { get; }

        public SqliteEntityCoverageLedger Mentions { get; }

        public static async Task<CoverageEnvironment> CreateAsync(string tempDir)
        {
            var fixtureDir = Path.Combine(FindRepoRoot(), "tests", "fixtures", "golden-webforms");
            var store = new SqliteFactStore(Path.Combine(tempDir, "facts.db"));
            await store.InitializeAsync();
            var coverage = new SqliteCoverageLedger(Path.Combine(tempDir, "coverage.db"));
            await coverage.InitializeAsync();
            var mentions = new SqliteEntityCoverageLedger(Path.Combine(tempDir, "mentions.db"));
            await mentions.InitializeAsync();

            var inventory = new CodeInventoryStage(store, coverage, fixtureDir);
            var status = await inventory.ExecuteAsync(new NullReporter());
            Assert.That(status, Is.EqualTo(WorkStatus.Done));

            return new CoverageEnvironment(store, coverage, mentions);
        }

        public Task<AppBrief.Documents.Model.DocumentModel> GenerateDocumentOneAsync() =>
            new InventoryAndTechnologyStackGenerator(FactStore, new FixedTimeProvider(FixedNow))
                .BuildDocumentAsync("Fixture Project", "1.0");

        public async Task<List<Fact>> ReadFactsAsync()
        {
            var facts = new List<Fact>();
            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.Project))
            {
                facts.Add(fact);
            }

            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.Document))
            {
                facts.Add(fact);
            }

            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.Module))
            {
                facts.Add(fact);
            }

            await foreach (var fact in FactStore.QueryByTypeAsync(EntityType.ConfigurationSetting))
            {
                facts.Add(fact);
            }

            await foreach (var fact in FactStore.QueryUnresolvedAsync())
            {
                facts.Add(fact);
            }

            return facts;
        }

        public async Task<int> CountMentionsAsync()
        {
            var count = 0;
            await foreach (var _ in Mentions.GetMentionsAsync())
            {
                count++;
            }

            return count;
        }

        public ValueTask<EntityCoverageReport> BuildReportAsync() =>
            new EntityCoverageReportBuilder(FactStore, Mentions, Coverage).BuildAsync();

        public async ValueTask DisposeAsync()
        {
            await Mentions.DisposeAsync();
            await Coverage.DisposeAsync();
            await FactStore.DisposeAsync();
        }

        private static string FindRepoRoot()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Directory.Build.props")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Repository root not found from the test directory.");
        }
    }

    private sealed class NullReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) => _ = snapshot;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now) => _now = now;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
