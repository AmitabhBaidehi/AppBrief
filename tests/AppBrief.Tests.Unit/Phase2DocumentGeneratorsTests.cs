using AppBrief.Contracts.Facts;
using AppBrief.Documents.Generators;
using AppBrief.Documents.Stages;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class Phase2DocumentGeneratorsTests
{
    [Test]
    public async Task Phase2Generators_BuildValidDocumentsAndExportFiles()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"appbrief_p2docs_{Guid.NewGuid():N}.db");
        var outDir = Path.Combine(Path.GetTempPath(), $"appbrief_p2out_{Guid.NewGuid():N}");
        try
        {
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);

            var loc = new SourceLocation("OrderController.cs", 15);
            var featureId = EntityIdGenerator.Compute(EntityType.Feature, "Sample:entry:OrderController.cs:15:Submit");
            var ruleId = EntityIdGenerator.Compute(EntityType.Rule, "Sample:rule:OrderController.cs:17:Submit");
            var tableId = EntityIdGenerator.Compute(EntityType.Table, "db:table:dbo.Orders");
            var procId = EntityIdGenerator.Compute(EntityType.Procedure, "db:proc:dbo.usp_SaveOrder");
            var m1Id = EntityIdGenerator.Compute(EntityType.Member, "Sample:member:OrderController.Submit");
            var m2Id = EntityIdGenerator.Compute(EntityType.Member, "Sample:member:OrderService.Save");

            await store.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
            {
                (new Fact(featureId, EntityType.Feature, "Sample:entry:OrderController.cs:15:Submit", "OrderController.Submit", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(ruleId, EntityType.Rule, "Sample:rule:OrderController.cs:17:Submit", "GuardCondition: amount <= 0 -> Throw exception", FactKind.Extracted, Confidence.Inferred, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(tableId, EntityType.Table, "db:table:dbo.Orders", "dbo.Orders", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(DatabaseObject: "dbo.Orders"), "SqlServer", "1", "h2", "{}"), null),
                (new Fact(procId, EntityType.Procedure, "db:proc:dbo.usp_SaveOrder", "dbo.usp_SaveOrder", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(DatabaseObject: "dbo.usp_SaveOrder"), "SqlServer", "1", "h2", "{}"),
                    new[] { new Relationship(procId, tableId, "Inserts", "INSERT", FactKind.Extracted, Confidence.Confirmed, "ScriptDom", "1", "h2", new SourceLocation(DatabaseObject: "dbo.usp_SaveOrder")) }),
                (new Fact(m2Id, EntityType.Member, "Sample:member:OrderService.Save", "OrderService.Save", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(m1Id, EntityType.Member, "Sample:member:OrderController.Submit", "OrderController.Submit", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"),
                    new[] { new Relationship(m1Id, m2Id, "Calls", null, FactKind.Extracted, Confidence.Confirmed, "Roslyn", "1", "h1", loc) })
            }, CancellationToken.None);

            foreach (var docNum in new[] { 6, 7, 8, 9, 14 })
            {
                var producer = new ExporterDocumentProducer(docNum, store, null, "SampleApp", "SampleDb");
                var files = await producer.ProduceAsync(outDir, CancellationToken.None);
                Assert.That(files, Has.Count.EqualTo(3), $"Document {docNum} must produce DOCX, PDF, and MD.");
                foreach (var file in files)
                {
                    Assert.That(File.Exists(file), Is.True);
                    Assert.That(new FileInfo(file).Length, Is.GreaterThan(0));
                }
            }
        }
        finally
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch (IOException) { }
        }
    }
}
