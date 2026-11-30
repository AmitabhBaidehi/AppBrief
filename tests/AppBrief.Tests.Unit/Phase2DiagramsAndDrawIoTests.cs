using System.Xml.Linq;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Engine;
using AppBrief.Diagrams.Rendering;
using AppBrief.Documents.Diagrams;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit;

[TestFixture]
public sealed class Phase2DiagramsAndDrawIoTests
{
    [Test]
    public async Task Phase2DiagramBuilders_And_DrawIoExporter_ProduceValidLayoutsAndMxGraphXml()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"appbrief_p2dgm_{Guid.NewGuid():N}.db");
        try
        {
            using var store = new SqliteFactStore(dbPath);
            await store.InitializeAsync(CancellationToken.None);

            var loc = new SourceLocation("OrderController.cs", 15);
            var projId = EntityIdGenerator.Compute(EntityType.Project, "proj:Sample");
            var typeId = EntityIdGenerator.Compute(EntityType.Type, "Sample:type:OrderController");
            var featId = EntityIdGenerator.Compute(EntityType.Feature, "Sample:feat:SubmitOrder");
            var pageId = EntityIdGenerator.Compute(EntityType.Page, "Sample:page:Order.aspx");
            var roleId = EntityIdGenerator.Compute(EntityType.Role, "Sample:role:Admin");
            var ruleId = EntityIdGenerator.Compute(EntityType.Rule, "Sample:rule:AmountPositive");
            var tableId = EntityIdGenerator.Compute(EntityType.Table, "db:table:dbo.Orders");
            var m2Id = EntityIdGenerator.Compute(EntityType.Member, "Sample:m:OrderService.Save");
            var m1Id = EntityIdGenerator.Compute(EntityType.Member, "Sample:m:OrderController.Submit");

            await store.SaveBatchAsync(new (Fact, IEnumerable<Relationship>?)[]
            {
                (new Fact(projId, EntityType.Project, "proj:Sample", "Sample.Web", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(typeId, EntityType.Type, "Sample:type:OrderController", "OrderController", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{\"Layer\":\"Presentation\"}"), null),
                (new Fact(featId, EntityType.Feature, "Sample:feat:SubmitOrder", "SubmitOrder", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(pageId, EntityType.Page, "Sample:page:Order.aspx", "Order.aspx", FactKind.Extracted, Confidence.Confirmed, loc, "WebForms", "1", "h1", "{}"), null),
                (new Fact(roleId, EntityType.Role, "Sample:role:Admin", "Admin", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(ruleId, EntityType.Rule, "Sample:rule:AmountPositive", "amount > 0", FactKind.Extracted, Confidence.Inferred, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(tableId, EntityType.Table, "db:table:dbo.Orders", "dbo.Orders", FactKind.Extracted, Confidence.Confirmed, new SourceLocation(DatabaseObject: "dbo.Orders"), "SqlServer", "1", "h2", "{}"), null),
                (new Fact(m2Id, EntityType.Member, "Sample:m:OrderService.Save", "OrderService.Save", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"), null),
                (new Fact(m1Id, EntityType.Member, "Sample:m:OrderController.Submit", "OrderController.Submit", FactKind.Extracted, Confidence.Confirmed, loc, "Roslyn", "1", "h1", "{}"),
                    new[] { new Relationship(m1Id, m2Id, "Calls", null, FactKind.Extracted, Confidence.Confirmed, "Roslyn", "1", "h1", loc) })
            }, CancellationToken.None);

            var graphs = new[]
            {
                await Phase2DiagramBuilder.BuildLayerDiagramAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildContainerViewAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildDeploymentViewAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildFeatureTreeAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildScreenNavigationAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildUseCaseDiagramAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildStateDiagramAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildClassDiagramAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildSequenceDiagramAsync(store, "SampleApp"),
                await Phase2DiagramBuilder.BuildLogicFlowchartAsync(store, "SampleApp")
            };

            var orchestrator = new LayoutOrchestrator();
            foreach (var graph in graphs)
            {
                Assert.That(graph.Nodes, Is.Not.Empty, $"Diagram '{graph.Title}' must have nodes.");
                var res = orchestrator.Orchestrate(graph);
                var drawIoXml = DrawIoExporter.Export(res.Scene);
                var xdoc = XDocument.Parse(drawIoXml);
                Assert.That(xdoc.Root?.Name.LocalName, Is.EqualTo("mxfile"));
                Assert.That(xdoc.Descendants("mxCell").Count(), Is.GreaterThanOrEqualTo(2 + res.Scene.Shapes.Count));
            }
        }
        finally
        {
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch (IOException) { }
        }
    }
}
