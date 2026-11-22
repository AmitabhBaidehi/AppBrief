using System.Text.Json;
using System.Text.Json.Serialization;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Engine;
using AppBrief.Diagrams.Formatting;
using AppBrief.Diagrams.Layout;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Styling;
using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using NUnit.Framework;
using MsaglGeometryGraph = Microsoft.Msagl.Core.Layout.GeometryGraph;
using MsaglNode = Microsoft.Msagl.Core.Layout.Node;

namespace AppBrief.Tests.Golden;

internal sealed record CompactionConfig(
    string Name,
    double NodePaddingHorizontal = 28.0,
    double ColumnLineSpacing = 18.0,
    double LabelWrapWidth = 240.0,
    double BaseFontTitlePt = 10.0,
    double BaseFontBodyPt = 9.0,
    double MinNodeSpacing = 28.0,
    double LayerSpacing = 55.0
);

[TestFixture]
public class CompactionMeasurementSpikeTests
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Test]
    [Category("Slow")]
    public void MeasureCompactionOptions_Ref04_and_Ref06()
    {
        var testDir = TestContext.CurrentContext.TestDirectory;
        var fixtures = new[] { "ref-04-erd-subject-area", "ref-06-stress" };

        var configs = new[]
        {
            new CompactionConfig("Baseline"),
            new CompactionConfig("Option 1: Reduced node padding (16px vs 28px)", NodePaddingHorizontal: 16.0),
            new CompactionConfig("Option 2: Tighter column-line spacing (14px vs 18px)", ColumnLineSpacing: 14.0),
            new CompactionConfig("Option 3: Label wrap width 180px (vs 240px)", LabelWrapWidth: 180.0),
            new CompactionConfig("Option 4: Base font 11px (Title 9.5pt, Body 8.25pt)", BaseFontTitlePt: 9.5, BaseFontBodyPt: 8.25),
            new CompactionConfig("Option 5: Min node/layer spacing (node=18px, layer=35px)", MinNodeSpacing: 18.0, LayerSpacing: 35.0),
            new CompactionConfig("Combined: All compaction options",
                NodePaddingHorizontal: 16.0,
                ColumnLineSpacing: 14.0,
                LabelWrapWidth: 180.0,
                BaseFontTitlePt: 9.5,
                BaseFontBodyPt: 8.25,
                MinNodeSpacing: 18.0,
                LayerSpacing: 35.0)
        };

        var measurer = new SkiaTextMeasurer();

        foreach (var fixtureName in fixtures)
        {
            var fixturePath = Path.Combine(testDir, "Diagrams", "reference", $"{fixtureName}.json");
            var json = File.ReadAllText(fixturePath);
            var graph = JsonSerializer.Deserialize<DiagramGraph>(json, ReadOptions)!;

            TestContext.Out.WriteLine($"=== COMPACTION ANALYSIS: {fixtureName} ===");

            foreach (var cfg in configs)
            {
                var (inHouseW, inHouseH) = ComputeInHouseDimensions(graph, cfg, measurer);
                var (hybridW, hybridH) = ComputeMsaglDimensions(graph, cfg, measurer);
                var (rawW, rawH) = ComputeMsaglDimensions(graph, cfg, measurer);

                LogOptionResult(fixtureName, "InHouse", cfg.Name, inHouseW, inHouseH, cfg.BaseFontTitlePt);
                LogOptionResult(fixtureName, "MsaglHybrid", cfg.Name, hybridW, hybridH, cfg.BaseFontTitlePt);
                LogOptionResult(fixtureName, "MsaglRaw", cfg.Name, rawW, rawH, cfg.BaseFontTitlePt);
            }
        }
    }

    private static void LogOptionResult(string fixture, string strategy, string optName, double w, double h, double baseFontPt)
    {
        double a4BudgetPt = (257.0 / 25.4) * 72.0;   // 728.50 pt
        double wideBudgetPt = (380.0 / 25.4) * 72.0; // 1077.17 pt

        double scaleA4 = Math.Min(1.0, a4BudgetPt / w);
        double minPtA4 = baseFontPt * scaleA4;
        bool fitsA4 = minPtA4 >= 9.0 - 0.01;

        double scaleWide = Math.Min(1.0, wideBudgetPt / w);
        double minPtWide = baseFontPt * scaleWide;
        bool fitsWide = minPtWide >= 9.0 - 0.01;

        double pctOverWide = Math.Max(0.0, ((w - wideBudgetPt) / wideBudgetPt) * 100.0);
        double pctOverA4 = Math.Max(0.0, ((w - a4BudgetPt) / a4BudgetPt) * 100.0);

        TestContext.Out.WriteLine($"COMPACTION|{fixture}|{strategy}|{optName}|CanvasW:{w:F1}|CanvasH:{h:F1}|BudgetWIDE:{wideBudgetPt:F1}|ScaleWIDE:{scaleWide:F3}|MinPtWIDE:{minPtWide:F2}|OverWide%:{pctOverWide:F1}%|FitsWIDE:{fitsWide}|FitsA4:{fitsA4}");
    }

    private static (double Width, double Height) ComputeInHouseDimensions(DiagramGraph graph, CompactionConfig cfg, ITextMeasurer measurer)
    {
        var nodeMap = graph.Nodes.ToDictionary(
            n => n.Id.Value,
            n => new LayoutNode(n.Id.Value, n.Label, n.BodyLines, n.GroupId, n.Layer),
            StringComparer.Ordinal);

        var layoutNodes = nodeMap.Values.ToList();

        foreach (var node in layoutNodes)
        {
            var wrappedLines = LabelWrapper.WrapLabel(
                node.Title,
                measurer,
                cfg.BaseFontTitlePt,
                isBold: true,
                maxWidthPx: cfg.LabelWrapWidth,
                maxLines: 3);
            node.WrappedTitleLines = wrappedLines;

            double maxW = 110.0;
            foreach (var line in wrappedLines)
            {
                var (lw, _) = measurer.MeasureText(line, cfg.BaseFontTitlePt, isBold: true);
                if (lw + cfg.NodePaddingHorizontal > maxW) maxW = lw + cfg.NodePaddingHorizontal;
            }

            double totalH = 20.0 + (wrappedLines.Count * cfg.ColumnLineSpacing);
            foreach (var body in node.BodyLines)
            {
                var (bw, _) = measurer.MeasureText(body, cfg.BaseFontBodyPt, isBold: false);
                if (bw + cfg.NodePaddingHorizontal > maxW) maxW = bw + cfg.NodePaddingHorizontal;
                totalH += cfg.ColumnLineSpacing;
            }

            node.Width = maxW;
            node.Height = totalH;
        }

        var layoutEdges = new List<LayoutEdge>();
        int edgeIdx = 0;
        foreach (var edge in graph.Edges)
        {
            if (nodeMap.TryGetValue(edge.SourceId.Value, out var src) &&
                nodeMap.TryGetValue(edge.TargetId.Value, out var tgt))
            {
                layoutEdges.Add(new LayoutEdge($"e_{edgeIdx++}", src, tgt, edge.Label, edge.IsDashed));
            }
        }

        CycleRemovalPhase.Execute(layoutNodes, layoutEdges);
        var layers = LayeringPhase.Execute(layoutNodes, layoutEdges);
        CrossingMinimizationPhase.Execute(layers, layoutEdges);

        var coordRes = CoordinateAssignmentPhase.Execute(
            layers,
            graph.Direction,
            maxWidthBudgetPx: 9999.0,
            minNodeSpacing: cfg.MinNodeSpacing,
            layerSpacing: cfg.LayerSpacing);

        return (coordRes.TotalWidth, coordRes.TotalHeight);
    }

    private static (double Width, double Height) ComputeMsaglDimensions(DiagramGraph graph, CompactionConfig cfg, ITextMeasurer measurer)
    {
        var msaglGraph = new MsaglGeometryGraph();
        var nodeMap = new Dictionary<EntityId, (MsaglNode Node, double Width, double Height)>();

        foreach (var node in graph.Nodes)
        {
            var wrappedTitles = LabelWrapper.WrapLabel(node.Label, measurer, cfg.BaseFontTitlePt, isBold: true, maxWidthPx: cfg.LabelWrapWidth);
            double maxW = 110.0;
            double nodeH = 16.0;

            foreach (var t in wrappedTitles)
            {
                var (tw, th) = measurer.MeasureText(t, cfg.BaseFontTitlePt, isBold: true);
                if (tw + cfg.NodePaddingHorizontal > maxW) maxW = tw + cfg.NodePaddingHorizontal;
                nodeH += th + 4.0;
            }

            var bodyLines = node.BodyLines ?? Array.Empty<string>();
            foreach (var line in bodyLines)
            {
                var (lw, lh) = measurer.MeasureText(line, cfg.BaseFontBodyPt, isBold: false);
                if (lw + cfg.NodePaddingHorizontal > maxW) maxW = lw + cfg.NodePaddingHorizontal;
                nodeH += lh + 4.0;
            }

            maxW = Math.Max(maxW, 110.0);
            nodeH = Math.Max(nodeH, 48.0);

            var msaglNode = new MsaglNode(CurveFactory.CreateRectangle(maxW, nodeH, new Point(0, 0)));
            msaglGraph.Nodes.Add(msaglNode);
            nodeMap[node.Id] = (msaglNode, maxW, nodeH);
        }

        foreach (var edge in graph.Edges)
        {
            if (nodeMap.TryGetValue(edge.SourceId, out var src) && nodeMap.TryGetValue(edge.TargetId, out var tgt))
            {
                msaglGraph.Edges.Add(new Microsoft.Msagl.Core.Layout.Edge(src.Node, tgt.Node));
            }
        }

        var settings = new SugiyamaLayoutSettings
        {
            Transformation = graph.Direction == DiagramDirection.LeftToRight
                ? PlaneTransformation.Rotation(Math.PI / 2)
                : PlaneTransformation.UnitTransformation,
            NodeSeparation = cfg.MinNodeSpacing,
            LayerSeparation = cfg.LayerSpacing
        };

        var layoutOp = new LayeredLayout(msaglGraph, settings);
        layoutOp.Run();

        double headerMarginY = 85.0;
        double marginX = 35.0;
        double totalW = msaglGraph.BoundingBox.Width + (marginX * 2.0);
        double totalH = msaglGraph.BoundingBox.Height + headerMarginY + 50.0;

        return (totalW, totalH);
    }
}
