using AppBrief.Contracts.Facts;
using AppBrief.Core.Review;
using AppBrief.Core.Workspace;
using AppBrief.Documents.Traceability;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Review;

[TestFixture]
public sealed class HumanCorrectionAndRtmTests
{
    [Test]
    public async Task Corrections_SurviveSameHashRerun_AndFlagChangedHashAsNeedsReview()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-review-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var svc = new HumanCorrectionService(tempDir);
            await svc.RecordAsync("ent-1", "k1", "hashA", ReviewAction.Approved, "amitabh", "old", "new", "verified");
            await svc.RecordAsync("ent-2", "k2", "hashB", ReviewAction.Edited, "amitabh", "x", "y");

            var same = await svc.ReconcileWithRerunAsync(new Dictionary<string, string> { ["ent-1"] = "hashA", ["ent-2"] = "hashB2" });
            Assert.That(same["ent-1"].NeedsReview, Is.False);
            Assert.That(same["ent-1"].Layer, Is.EqualTo(FactLayer.HumanApproved));
            Assert.That(same["ent-2"].NeedsReview, Is.True);

            var audit = await svc.LoadAuditTrailAsync();
            Assert.That(audit.Count, Is.EqualTo(2));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task TraceabilityMatrix_DetectsLinkedOrphansAndUndocumentedEntryPoints()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "appbrief-rtm-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var ws = new WorkspaceService();
            var layout = ws.CreateWorkspace(tempDir, "RtmTest");
            using var store = new SqliteFactStore(layout.FactStorePath);
            await store.InitializeAsync();

            var req1 = EntityIdGenerator.Compute(EntityType.Requirement, "REQ-01");
            var req2 = EntityIdGenerator.Compute(EntityType.Requirement, "REQ-02");
            var route1 = EntityIdGenerator.Compute(EntityType.Route, "Orders.Get");
            var route2 = EntityIdGenerator.Compute(EntityType.Route, "Hidden.Debug");
            var tc1 = EntityIdGenerator.Compute(EntityType.TestCase, "OrphanTest");

            await store.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
            {
                (new Fact(route1, EntityType.Route, "Orders.Get", "Orders.Get", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Orders.cs"), "Roslyn", "1.0", "h1"), null),
                (new Fact(route2, EntityType.Route, "Hidden.Debug", "Hidden.Debug", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Hidden.cs"), "Roslyn", "1.0", "h2"), null),
                (new Fact(req1, EntityType.Requirement, "REQ-01", "List orders", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("reqs.md"), "Parser", "1.0", "h3"),
                    new[] { new Relationship(req1, route1, "ImplementedBy", null, FactKind.Extracted, Confidence.Confirmed, "Manual", "1.0", "h3", new SourceLocation("reqs.md")) }),
                (new Fact(req2, EntityType.Requirement, "REQ-02", "Export CSV", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("reqs.md"), "Parser", "1.0", "h4"), null),
                (new Fact(tc1, EntityType.TestCase, "OrphanTest", "OrphanTest", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("Tests.cs"), "Roslyn", "1.0", "h5"), null)
            });

            var matrix = await TraceabilityMatrixBuilder.BuildAsync(store);
            Assert.That(matrix.LinkedCount, Is.EqualTo(1));
            Assert.That(matrix.OrphanRequirementsCount, Is.EqualTo(1));
            Assert.That(matrix.UndocumentedEntryPointsCount, Is.EqualTo(1));
            Assert.That(matrix.OrphanTestsCount, Is.EqualTo(1));

            var csv = TraceabilityMatrixBuilder.ToCsv(matrix);
            Assert.That(csv, Does.Contain("OrphanRequirement"));
            Assert.That(csv, Does.Contain("UndocumentedBehavior"));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch (IOException) { }
        }
    }
}
