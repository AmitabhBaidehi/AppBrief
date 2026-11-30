using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Engine;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Ingestion;
using AppBrief.Documents.Traceability;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class Phase3DiagramsAndMediaTests
{
    private static readonly string[] Designed = ["Start", "Approve", "Notify"];
    private static readonly string[] Implemented = ["Start", "Approve", "Audit"];

    [Test]
    public async Task Phase3Diagrams_BuildAndLayoutCleanly()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"appbrief_p3dgm_{Guid.NewGuid():N}.db");
        try
        {
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);
            var reqId = EntityIdGenerator.Compute(EntityType.Requirement, "REQ-1");
            await store.SaveFactAsync(new Fact(reqId, EntityType.Requirement, "REQ-1", "Validate order", FactKind.Extracted, Confidence.Confirmed, new SourceLocation("srs.md", 1), "Supplied", "1", "h1", "{}"));

            var drift = DriftAnalyzer.Compare(Designed, Implemented);
            var graphs = new[]
            {
                Phase3DiagramBuilder.BuildAsDesignedFlow("SampleApp", Designed),
                Phase3DiagramBuilder.BuildDriftComparison("SampleApp", drift),
                await Phase3DiagramBuilder.BuildTraceabilityViewAsync(store, "SampleApp")
            };

            var orchestrator = new LayoutOrchestrator();
            foreach (var g in graphs)
            {
                Assert.That(g.Nodes, Is.Not.Empty);
                var res = orchestrator.Orchestrate(g);
                Assert.That(res.Scene.Shapes, Is.Not.Empty);
            }
        }
        finally
        {
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch (IOException) { }
        }
    }

    [Test]
    public void SuppliedMediaReviewGate_BlocksUnconfirmedProposals_UntilUserConfirms()
    {
        var gate = new SuppliedMediaReviewGate("scan.png", new[]
        {
            new VisionProposedElement("N1", "Node", "Submit Order"),
            new VisionProposedElement("N2", "Node", "Spurious Noise")
        });

        Assert.That(gate.ConfidenceLevel, Is.EqualTo(Confidence.NeedsReview));
        Assert.That(gate.GetApprovedItems(), Is.Empty);

        gate.Confirm("N1");
        gate.Reject("N2");

        var approved = gate.GetApprovedItems();
        Assert.That(approved, Has.Count.EqualTo(1));
        Assert.That(approved[0].Label, Is.EqualTo("Submit Order"));
    }
}
