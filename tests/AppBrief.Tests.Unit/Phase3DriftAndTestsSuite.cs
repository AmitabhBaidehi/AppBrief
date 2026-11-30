using AppBrief.Contracts.Facts;
using AppBrief.Core.Analysis;
using AppBrief.Documents.Stages;
using AppBrief.Documents.Traceability;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class Phase3DriftAndTestsSuite
{
    private static readonly string[] DesignedSteps = ["Login", "Validate Order", "Legacy Approval"];
    private static readonly string[] ImplementedSteps = ["Login", "Validate Order", "Audit Log"];

    [Test]
    public void DriftAnalyzer_IdentifiesMatchedInDesignOnlyAndInCodeOnly()
    {
        var report = DriftAnalyzer.Compare(DesignedSteps, ImplementedSteps);

        Assert.Multiple(() =>
        {
            Assert.That(report.MatchedCount, Is.EqualTo(2));
            Assert.That(report.InDesignOnlyCount, Is.EqualTo(1));
            Assert.That(report.InCodeOnlyCount, Is.EqualTo(1));
            Assert.That(report.Items.Single(i => i.Kind == DriftKind.InDesignOnly).StepName, Is.EqualTo("Legacy Approval"));
            Assert.That(report.Items.Single(i => i.Kind == DriftKind.InCodeOnly).StepName, Is.EqualTo("Audit Log"));
        });
    }

    [Test]
    public void RunComparisonService_DetectsAddedModifiedRemovedAndUnchanged()
    {
        var loc = new SourceLocation("A.cs", 1);
        var idKeep = EntityIdGenerator.Compute(EntityType.Type, "keep");
        var idMod = EntityIdGenerator.Compute(EntityType.Type, "mod");
        var idRem = EntityIdGenerator.Compute(EntityType.Type, "rem");
        var idAdd = EntityIdGenerator.Compute(EntityType.Type, "add");

        var baseline = new[]
        {
            new Fact(idKeep, EntityType.Type, "keep", "Keep", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"),
            new Fact(idMod, EntityType.Type, "mod", "Mod", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"),
            new Fact(idRem, EntityType.Type, "rem", "Rem", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}")
        };
        var current = new[]
        {
            new Fact(idKeep, EntityType.Type, "keep", "Keep", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "2", "h1", "{}"),
            new Fact(idMod, EntityType.Type, "mod", "Mod", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "2", "h2", "{}"),
            new Fact(idAdd, EntityType.Type, "add", "Add", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "2", "h1", "{}")
        };

        var diff = RunComparisonService.Compare(baseline, current);

        Assert.Multiple(() =>
        {
            Assert.That(diff.UnchangedCount, Is.EqualTo(1));
            Assert.That(diff.Added.Select(f => f.Id), Is.EqualTo(new[] { idAdd }));
            Assert.That(diff.Modified.Select(f => f.Id), Is.EqualTo(new[] { idMod }));
            Assert.That(diff.Removed.Select(f => f.Id), Is.EqualTo(new[] { idRem }));
        });
    }

    [Test]
    public async Task TestDocumentationGenerator_ProducesDoc13WithDerivedAndSuppliedTests()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"appbrief_doc13_{Guid.NewGuid():N}.db");
        var outDir = Path.Combine(Path.GetTempPath(), $"appbrief_doc13out_{Guid.NewGuid():N}");
        try
        {
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);
            var loc = new SourceLocation("OrderController.cs", 12);

            await store.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
            {
                (new Fact(EntityIdGenerator.Compute(EntityType.Feature, "f:Submit"), EntityType.Feature, "f:Submit", "OrderController.Submit", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(EntityIdGenerator.Compute(EntityType.Rule, "r:Qty"), EntityType.Rule, "r:Qty", "qty > 0", FactKind.Extracted, Confidence.Inferred, loc, "Roslyn", "1", "h1", "{}"), null)
            }, CancellationToken.None);

            var producer = new ExporterDocumentProducer(13, store, null, "SampleApp", null);
            var files = await producer.ProduceAsync(outDir, CancellationToken.None);

            Assert.That(files, Has.Count.EqualTo(3));
            var md = await File.ReadAllTextAsync(files.Single(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)));
            Assert.That(md, Does.Contain("TC-001"));
            Assert.That(md, Does.Contain("TC-002"));
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch (IOException) { }
        }
    }
}
