using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Diagrams;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;
using NUnit.Framework;

namespace AppBrief.Tests.Unit.Documents;

[TestFixture]
public sealed class Phase1MermaidMarkdownTests
{
    private static readonly string[] ExpectedRuleHeaders = ["Method", "Condition", "Outcome", "Location"];
    [Test]
    public async Task MarkdownWriter_NeverEmitsBase64Images_AndEmitsValidMermaidBlocks()
    {
        var graph = new DiagramGraph(
            "System Context",
            "System context caption",
            "Alt text",
            new[]
            {
                new DiagramNode(EntityIdGenerator.Compute(EntityType.Project, "app"), "App [Web] \"Main\" | UI", DiagramLayer.Presentation, "apps"),
                new DiagramNode(EntityIdGenerator.Compute(EntityType.Table, "db"), "SQL Database", DiagramLayer.Data, "data")
            },
            new[] { new DiagramEdge(EntityIdGenerator.Compute(EntityType.Project, "app"), EntityIdGenerator.Compute(EntityType.Table, "db"), "calls (5 calls)") },
            new[]
            {
                new DiagramGroup("apps", "Application [Group]", DiagramLayer.Presentation),
                new DiagramGroup("data", "Data Stores", DiagramLayer.Data)
            },
            DiagramDirection.LeftToRight);

        var mermaid = MermaidDiagramExporter.ToFlowchart(graph);
        var artifact = new DiagramImageArtifact("<svg></svg>", new byte[] { 1, 2, 3 }, "Alt text", 200, 100);
        var model = new DocumentModel(
            new DocumentMetadata("Test Doc", "Proj", "DOC-11", "1.0", DateTimeOffset.UtcNow),
            new[]
            {
                new DocumentSection("Architecture and Flow Diagrams", new DocumentElement[]
                {
                    new HeadingElement("System Context", 2),
                    new DiagramImageElement(artifact, "System context caption", mermaid),
                    new MermaidDiagramElement(MermaidDiagramExporter.ToPieChart("Fact Kinds Distribution", new[] { ("Type", 10), ("Rule", 5) }), "Fact Kinds")
                })
            });

        using var ms = new MemoryStream();
        await MarkdownDocumentWriter.WriteAsync(model, ms);
        var md = Encoding.UTF8.GetString(ms.ToArray());

        Assert.That(md, Does.Not.Contain("data:image"));
        Assert.That(md, Does.Not.Contain("<img"));
        Assert.That(md, Does.Contain("```mermaid"));

        var blocks = ExtractMermaidBlocks(md);
        Assert.That(blocks.Count, Is.EqualTo(2));
        Assert.That(blocks[0], Does.StartWith("flowchart LR"));
        Assert.That(blocks[0], Does.Contain("subgraph "));
        Assert.That(blocks[0], Does.Not.Contain("\"Main\""));
        Assert.That(blocks[1], Does.StartWith("pie title "));
    }

    [Test]
    public void MermaidHygiene_TruncatesLabelsTo60Chars_AndSplitsOver25Nodes()
    {
        var longLabel = new string('A', 90) + " [bracket] | \"quote\"";
        var escaped = MermaidDiagramExporter.EscapeLabel(longLabel);
        Assert.That(escaped.Length, Is.LessThanOrEqualTo(60));
        Assert.That(escaped, Does.Not.Contain("["));
        Assert.That(escaped, Does.Not.Contain("]"));
        Assert.That(escaped, Does.Not.Contain("|"));
        Assert.That(escaped, Does.Not.Contain("\""));

        var nodes = Enumerable.Range(1, 55)
            .Select(i => new DiagramNode(EntityIdGenerator.Compute(EntityType.Type, $"T{i}"), $"Type{i}", DiagramLayer.BusinessAndServices))
            .ToList();
        var graph = new DiagramGraph("Large Graph", "Cap", "Alt", nodes, Array.Empty<DiagramEdge>(), Array.Empty<DiagramGroup>());
        var parts = MermaidDiagramExporter.SplitGraph(graph);

        Assert.That(parts.Count, Is.EqualTo(3));
        Assert.That(parts[0].PartLabel, Is.EqualTo("Part 1/3"));
        Assert.That(parts[1].PartLabel, Is.EqualTo("Part 2/3"));
        Assert.That(parts[2].PartLabel, Is.EqualTo("Part 3/3"));
        Assert.That(parts.All(p => p.Graph.Nodes.Count <= 25), Is.True);
    }

    [Test]
    public void LogicFlowchart_OnlyMethodsWithAtLeast3RulesGetFlowchart_OthersGoToBusinessRulesTable()
    {
        var facts = new List<Fact>();
        for (var i = 1; i <= 3; i++)
        {
            facts.Add(MakeRuleFact($"OrderService.cs", "OrderService", "ValidateOrder", $"cond{i} -> outcome{i}", i));
        }
        facts.Add(MakeRuleFact("OrderService.cs", "OrderService", "SimpleCheck", "x > 0 -> ok", 10));
        facts.Add(MakeRuleFact("OrderService.cs", "OrderService", "SimpleCheck", "y > 0 -> ok2", 11));

        var (flowcharts, rulesTable) = MermaidDiagramExporter.BuildClassLogicFlowchartsAndRules(facts);

        Assert.That(flowcharts.Count, Is.EqualTo(1));
        Assert.That(flowcharts[0].ClassHeading, Is.EqualTo("OrderService"));
        Assert.That(flowcharts[0].MermaidCode, Does.StartWith("flowchart TD"));
        Assert.That(flowcharts[0].MermaidCode, Does.Contain("ValidateOrder"));
        Assert.That(flowcharts[0].MermaidCode, Does.Not.Contain("SimpleCheck"));

        Assert.That(rulesTable, Is.Not.Null);
        Assert.That(rulesTable!.Headers, Is.EqualTo(ExpectedRuleHeaders));
        Assert.That(rulesTable.Rows.Count, Is.EqualTo(2));
        Assert.That(rulesTable.Rows.All(r => r.Cells[0].Text == "SimpleCheck"), Is.True);
    }

    [Test]
    public void PieCharts_ProceduresPerRepository_CapsAtTop10PlusOther()
    {
        var facts = new List<Fact>();
        for (var i = 1; i <= 12; i++)
        {
            for (var j = 0; j < i; j++)
            {
                facts.Add(new Fact(
                    EntityIdGenerator.Compute(EntityType.Procedure, $"schema{i}.sp_{j}"),
                    EntityType.Procedure,
                    $"schema{i}.sp_{j}",
                    $"schema{i}.sp_{j}",
                    FactKind.Extracted,
                    Confidence.Confirmed,
                    new SourceLocation($"repo/schema{i}.sql", 1),
                    "test",
                    "1.0",
                    "hash"));
            }
        }

        var charts = MermaidDiagramExporter.BuildPieCharts(facts);
        var procChart = charts.First(c => c.Title == "Procedures per Repository");
        Assert.That(procChart.Slices.Count, Is.EqualTo(11)); // Top 10 + Other
        Assert.That(procChart.Slices[^1].Label, Is.EqualTo("Other"));
        Assert.That(procChart.MermaidCode, Does.StartWith("pie title Procedures per Repository"));
    }

    private static Fact MakeRuleFact(string file, string typeName, string methodName, string name, int line) =>
        new(
            EntityIdGenerator.Compute(EntityType.Rule, $"{typeName}:{methodName}:{line}"),
            EntityType.Rule,
            $"{typeName}:{methodName}:{line}",
            name,
            FactKind.Extracted,
            Confidence.Confirmed,
            new SourceLocation($"src/{file}", line),
            "test",
            "1.0",
            "hash",
            DisplayDataJson: $"{{\"ContainingType\":\"{typeName}\",\"ContainingMember\":\"{methodName}\"}}");

    private static List<string> ExtractMermaidBlocks(string md)
    {
        var matches = Regex.Matches(md, @"```mermaid\r?\n([\s\S]*?)\r?\n```");
        return matches.Select(m => m.Groups[1].Value.Trim()).ToList();
    }
}
