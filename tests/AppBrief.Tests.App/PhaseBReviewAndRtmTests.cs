using System.IO;
using AppBrief.App.ViewModels;
using AppBrief.Contracts.Facts;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.App;

[TestFixture]
public sealed class PhaseBReviewAndRtmTests
{
    [Test]
    public async Task DocumentsViewModel_LoadsRtm_ExportsCsv_AndRecordsHumanApproval()
    {
        using var harness = new TestHarness();
        var wsDir = Path.Combine(harness.Root, "ws");
        var layout = harness.Workspace.CreateWorkspace(wsDir, "PhaseBTest");

        using (var store = new SqliteFactStore(layout.FactStorePath))
        {
            await store.InitializeAsync();
            var req = EntityIdGenerator.Compute(EntityType.Requirement, "REQ-1");
            await store.SaveFactAsync(new Fact(req, EntityType.Requirement, "REQ-1", "User login", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("reqs.md"), "Parser", "1.0", "h1"));
        }

        harness.ViewModel.WorkspaceFolder = wsDir;
        harness.ViewModel.ProjectName = "PhaseBTest";
        var docs = new DocumentsViewModel(harness.ViewModel);

        Assert.That(docs.TraceabilityRows.Count, Is.EqualTo(1));
        Assert.That(docs.TraceabilitySummary, Does.Contain("Orphan reqs: 1"));

        await docs.ExportRtmCsvCommand.ExecuteAsync(null);
        var csvPath = Path.Combine(layout.OutputsDirectory, "1.0", "traceability-matrix.csv");
        Assert.That(File.Exists(csvPath), Is.True);

        var firstDoc = docs.DeliverablePlanRows[0];
        await docs.OpenDeliverableCommand.ExecuteAsync(firstDoc);
        docs.ReviewComment = "Looks accurate";
        await docs.ApproveSelectedCommand.ExecuteAsync(null);

        Assert.That(File.Exists(Path.Combine(wsDir, "corrections.jsonl")), Is.True);
        Assert.That(File.Exists(Path.Combine(wsDir, "audit-trail.jsonl")), Is.True);
    }
}
