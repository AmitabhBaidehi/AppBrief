using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Writers;
using AppBrief.FactStore.Storage;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase2DiagramModelTests
{
    [Test]
    public void PageFit_ClampsLargeDiagramsTo645By85Inches_AndPreservesSmallOnes()
    {
        var (wLarge, hLarge) = DocxDocumentWriter.ComputeFittedSizeInches(1857, 10982);
        var (wSmall, hSmall) = DocxDocumentWriter.ComputeFittedSizeInches(480, 240);

        Assert.Multiple(() =>
        {
            Assert.That(wLarge, Is.LessThanOrEqualTo(6.45));
            Assert.That(hLarge, Is.LessThanOrEqualTo(8.5));
            Assert.That(wSmall, Is.EqualTo(5.0).Within(0.01));
            Assert.That(hSmall, Is.EqualTo(2.5).Within(0.01));
        });
    }

    [Test]
    public async Task ContainerView_DeduplicatesContainers_AndShowsCallCounts()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-P2-Container-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            await store.SaveFactAsync(MakeFact(EntityType.Project, "ITM.Web", "ITM.Web", "ITM.Web/ITM.Web.csproj"));
            await store.SaveFactAsync(MakeFact(EntityType.Table, "dbo.Users", "Users", "db"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:ext:A.cs:10:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/A.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:ext:B.cs:20:Mail:SmtpClient", "Mail:SmtpClient", "ITM.Web/B.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:ext:C.cs:30:File:Write", "File:Write", "ITM.Web/C.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.ServiceOperation, "ChatBotService.asmx:Ask", "ChatBotService.Ask", "ITM.Web/ChatBotService.asmx.cs"));

            var graph = await Phase2DiagramBuilder.BuildContainerViewAsync(store, "ITM");

            Assert.Multiple(() =>
            {
                Assert.That(graph.Nodes.Count(n => n.Label.Contains("SMTP", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));
                Assert.That(graph.Nodes.Count(n => n.Label.Contains("SQL Database", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));
                Assert.That(graph.Nodes.Count(n => n.Label.Contains("File Share", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));
                Assert.That(graph.Nodes.Count(n => n.Label.Contains("ChatBot", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));
                Assert.That(graph.Edges.Any(e => e.Label is not null && e.Label.Contains("2 calls", StringComparison.Ordinal)), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task LayerView_HidesZeroTypeLayers_AndShowsDirectWebSqlEdge()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-P2-Layer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            var webProj = MakeFact(EntityType.Project, "ITM.Web", "ITM.Web", "ITM.Web/ITM.Web.csproj");
            var bizProj = MakeFact(EntityType.Project, "ITM.Business", "ITM.Business", "ITM.Business/ITM.Business.csproj");
            await store.SaveFactAsync(bizProj);
            await store.SaveFactAsync(webProj, new[] { new Relationship(webProj.Id, bizProj.Id, "References") });

            await store.SaveFactAsync(MakeFact(EntityType.Type, "ITM.Web.HomePage", "HomePage", "ITM.Web/HomePage.aspx.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Type, "ITM.Business.OrderService", "OrderService", "ITM.Business/OrderService.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Integration, "ITM.Web:data:HomePage.aspx.cs:12:Orders", "SqlCommand:SELECT", "ITM.Web/HomePage.aspx.cs"));

            var graph = await Phase2DiagramBuilder.BuildLayerDiagramAsync(store, "ITM");

            Assert.Multiple(() =>
            {
                Assert.That(graph.Nodes.Any(n => n.Label.Contains("0 types", StringComparison.Ordinal)), Is.False);
                Assert.That(graph.Nodes.Any(n => n.Label.StartsWith("Integration", StringComparison.Ordinal)), Is.False);
                Assert.That(graph.Edges.Any(e => e.Label == "depends on"), Is.True);
                Assert.That(graph.Edges.Any(e => e.Label == "presentation -> data (direct SQL)"), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task ClassDiagram_WrapsIntoRows_SplitsPages_AndRetitlesDtoCatalogueWhenNoMembersOrEdges()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-P2-Class-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            for (var i = 1; i <= 15; i++)
            {
                await store.SaveFactAsync(MakeFact(EntityType.Type, $"ITM.Models.Dto{i:D2}", $"Dto{i:D2}", $"ITM.Models/Dto{i:D2}.cs"));
            }

            var pages = await Phase2DiagramBuilder.BuildClassDiagramPagesAsync(store, "ITM");

            Assert.Multiple(() =>
            {
                Assert.That(pages, Has.Count.EqualTo(2));
                Assert.That(pages[0].Title, Does.Contain("DTO Catalogue"));
                Assert.That(pages[0].Title, Does.Contain("(1/2)"));
                Assert.That(pages[1].Title, Does.Contain("(2/2)"));
                Assert.That(pages[0].Groups, Has.Count.EqualTo(3)); // 12 items / 4 per row = 3 rows
                Assert.That(pages[1].Nodes, Has.Count.EqualTo(3));  // remaining 3 items
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    [Test]
    public async Task LogicFlowchart_SplitsByRuleGroup_ShowsYesNoBranches_AndNamesUseCase()
    {
        var root = Path.Combine(Path.GetTempPath(), "AppBrief-P2-Flow-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await using var store = new SqliteFactStore(Path.Combine(root, "facts.db"));
            await store.InitializeAsync();

            await store.SaveFactAsync(MakeFact(EntityType.Rule, "ITM:rule:A.cs:10:SubmitOrder", "If: amount > 0 -> AcceptOrder", "A.cs"));
            await store.SaveFactAsync(MakeFact(EntityType.Rule, "ITM:rule:B.cs:20:CancelOrder", "If: status == Open -> Cancel", "B.cs"));

            var pages = await Phase2DiagramBuilder.BuildLogicFlowchartPagesAsync(store, "ITM");

            Assert.Multiple(() =>
            {
                Assert.That(pages, Has.Count.EqualTo(2));
                Assert.That(pages[0].Caption, Does.Contain("CancelOrder").Or.Contain("SubmitOrder"));
                Assert.That(pages[0].Edges.Any(e => e.Label == "Yes"), Is.True);
                Assert.That(pages[0].Edges.Any(e => e.Label == "No"), Is.True);
            });
        }
        finally
        {
            try { Directory.Delete(root, true); } catch (IOException) { }
        }
    }

    private static Fact MakeFact(EntityType type, string key, string name, string filePath) =>
        new(
            EntityIdGenerator.Compute(type, key),
            type,
            key,
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation(FilePath: filePath, LineNumber: 10),
            "TestExtractor",
            "1.0",
            "h");
}
