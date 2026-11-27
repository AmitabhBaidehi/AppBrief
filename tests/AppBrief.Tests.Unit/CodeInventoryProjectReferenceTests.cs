using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;
using AppBrief.Contracts.Pipeline;
using AppBrief.Extractors.Code.Stage;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class CodeInventoryProjectReferenceTests
{
    [Test]
    public async Task Inventory_ExternalProjectReferenceDoesNotAbortAndRecordsWarning()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_UnresolvedProject_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Alpha"));
        await File.WriteAllTextAsync(Path.Combine(root, "Alpha", "Alpha.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"..\\Outside\\External.csproj\" /></ItemGroup></Project>");
            {
                var dbPath = Path.Combine(root, "facts.db");
                using var store = new SqliteFactStore(dbPath);
                await store.InitializeAsync();
                await using var coverage = new SqliteCoverageLedger(Path.Combine(root, "coverage.db"));
                await coverage.InitializeAsync();

                var stage = new CodeInventoryStage(store, coverage, root);
                var status = await stage.ExecuteAsync(new NoOpProgressReporter());
                var projects = new List<Fact>();
                await foreach (var fact in store.QueryByTypeAsync(EntityType.Project)) projects.Add(fact);
                var entries = new List<CoverageEntry>();
                await foreach (var entry in coverage.GetAllEntriesAsync()) entries.Add(entry);

                Assert.Multiple(() =>
                {
                    Assert.That(status, Is.EqualTo(WorkStatus.Done));
                    Assert.That(projects.Count, Is.EqualTo(1));
                    Assert.That(projects.Single().NaturalKey, Is.EqualTo("Alpha"));
                    Assert.That(entries.Any(entry => entry.Status == CoverageItemStatus.Unresolved
                        && entry.ItemType == "ProjectReference"
                        && entry.Reason == "Unresolved project reference: Alpha -> External"), Is.True);
                });
        }
    }

    [Test]
    public async Task Inventory_ProjectReferenceToLaterSortedProjectPersists()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_ProjectOrder_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Alpha"));
        Directory.CreateDirectory(Path.Combine(root, "Zulu"));
        await File.WriteAllTextAsync(Path.Combine(root, "Alpha", "Alpha.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><ProjectReference Include=\"..\\Zulu\\Zulu.csproj\" /></ItemGroup></Project>");
            await File.WriteAllTextAsync(Path.Combine(root, "Zulu", "Zulu.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>");
            {
                var dbPath = Path.Combine(root, "facts.db");
                using var store = new SqliteFactStore(dbPath);
                await store.InitializeAsync();
                await using var coverage = new SqliteCoverageLedger(Path.Combine(root, "coverage.db"));
                await coverage.InitializeAsync();

                var stage = new CodeInventoryStage(store, coverage, root);
                var status = await stage.ExecuteAsync(new NoOpProgressReporter());
                var projects = new List<Fact>();
                await foreach (var fact in store.QueryByTypeAsync(EntityType.Project)) projects.Add(fact);
                var alpha = projects.Single(fact => fact.NaturalKey == "Alpha");
                var zulu = projects.Single(fact => fact.NaturalKey == "Zulu");
                var relationships = new List<Relationship>();
                await foreach (var relationship in store.QueryOutgoingRelationshipsAsync(alpha.Id)) relationships.Add(relationship);

                Assert.Multiple(() =>
                {
                    Assert.That(status, Is.EqualTo(WorkStatus.Done));
                    Assert.That(projects.Count, Is.EqualTo(2));
                    Assert.That(relationships.Any(relationship => relationship.RelationshipType == "References" && relationship.TargetId == zulu.Id), Is.True);
                });
        }
    }

    [Test]
    public async Task Inventory_FileWithoutOwningProjectDoesNotAbortAndRecordsWarning()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief_OrphanFile_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(Path.Combine(root, "Loose.cs"), "public sealed class Loose { }");
        {
            var dbPath = Path.Combine(root, "facts.db");
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync();
            await using var coverage = new SqliteCoverageLedger(Path.Combine(root, "coverage.db"));
            await coverage.InitializeAsync();

            var stage = new CodeInventoryStage(store, coverage, root);
            var status = await stage.ExecuteAsync(new NoOpProgressReporter());
            var files = new List<Fact>();
            await foreach (var fact in store.QueryByTypeAsync(EntityType.Document)) files.Add(fact);
            var entries = new List<CoverageEntry>();
            await foreach (var entry in coverage.GetAllEntriesAsync()) entries.Add(entry);

            Assert.Multiple(() =>
            {
                Assert.That(status, Is.EqualTo(WorkStatus.Done));
                Assert.That(files.Single().NaturalKey, Is.EqualTo("Loose.cs"));
                Assert.That(entries.Any(entry => entry.Status == CoverageItemStatus.Unresolved
                    && entry.ItemType == "ProjectFileOwnership"
                    && entry.Reason == "Unresolved project ownership: Loose.cs -> Root"), Is.True);
            });
        }
    }

    private sealed class NoOpProgressReporter : IRunProgressReporter
    {
        public void ReportProgress(RunProgressSnapshot snapshot) { }
    }
}
