using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Routing;
using AppBrief.Diagrams.Scene;
using AppBrief.Diagrams.Styling;
using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Layout.Layered;
using MsaglGeometryGraph = Microsoft.Msagl.Core.Layout.GeometryGraph;
using MsaglNode = Microsoft.Msagl.Core.Layout.Node;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// Hybrid placement engine: uses MSAGL layered layout for node coordinates ONLY,
/// completely discards MSAGL edges, and routes all connectors via the obstacle-aware router (IEdgeRouter).
/// Guarantees zero 45° corner chamfers and zero connectors through node interiors.
/// </summary>
public sealed class MsaglPlacementEngine : ILayoutEngine
{
    private readonly ITextMeasurer _measurer;
    private readonly DiagramTheme _theme;
    private readonly IEdgeRouter _router;

    public MsaglPlacementEngine(ITextMeasurer? measurer = null, DiagramTheme? theme = null, IEdgeRouter? router = null)
    {
        _measurer = measurer ?? new SkiaTextMeasurer();
        _theme = theme ?? DiagramTheme.Default;
        _router = router ?? new ObstacleAwareRouter();
    }

    /// <inheritdoc />
    public ValueTask<PositionedDiagram> ComputeLayoutAsync(DiagramGraph graph, CancellationToken cancellationToken = default)
    {
        var scene = BuildScene(graph);

        var posNodes = scene.Shapes.Select(s => new PositionedNode(
            graph.Nodes.First(n => n.Id == s.Id),
            s.X, s.Y, s.Width, s.Height)).ToList();

        var posEdges = scene.Connectors.Select(c => new PositionedEdge(
            graph.Edges.First(e => e.SourceId == c.SourceId && e.TargetId == c.TargetId),
            c.Points)).ToList();

        var result = new PositionedDiagram(graph, scene.TotalWidth, scene.TotalHeight, posNodes, posEdges);
        return ValueTask.FromResult(result);
    }

    public DiagramScene BuildScene(DiagramGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var msaglGraph = new MsaglGeometryGraph();
        var nodeInfo = new Dictionary<EntityId, (MsaglNode Node, double Width, double Height, IReadOnlyList<string> WrappedTitles, IReadOnlyList<string> BodyLines)>();

        // 1. Measure and create MSAGL nodes
        foreach (var node in graph.Nodes)
        {
            var wrappedTitles = Formatting.LabelWrapper.WrapLabel(node.Label, _measurer, _theme.NodeTitleFontSizePt, isBold: true, maxWidthPx: 220.0);
            double maxW = 120.0;
            double nodeH = 16.0;

            foreach (var t in wrappedTitles)
            {
                var (tw, th) = _measurer.MeasureText(t, _theme.NodeTitleFontSizePt, isBold: true);
                if (tw + 28.0 > maxW) maxW = tw + 28.0;
                nodeH += th + 4.0;
            }

            var bodyLines = node.BodyLines ?? Array.Empty<string>();
            foreach (var line in bodyLines)
            {
                var (lw, lh) = _measurer.MeasureText(line, _theme.NodeBodyFontSizePt, isBold: false);
                if (lw + 28.0 > maxW) maxW = lw + 28.0;
                nodeH += lh + 4.0;
            }

            maxW = Math.Max(maxW, 110.0);
            nodeH = Math.Max(nodeH, 48.0);

            var msaglNode = new MsaglNode(CurveFactory.CreateRectangle(maxW, nodeH, new Point(0, 0)));
            msaglGraph.Nodes.Add(msaglNode);
            nodeInfo[node.Id] = (msaglNode, maxW, nodeH, wrappedTitles, bodyLines);
        }

        // 2. Add virtual edges for MSAGL relative ranking
        foreach (var edge in graph.Edges)
        {
            if (nodeInfo.TryGetValue(edge.SourceId, out var src) && nodeInfo.TryGetValue(edge.TargetId, out var tgt))
            {
                msaglGraph.Edges.Add(new Microsoft.Msagl.Core.Layout.Edge(src.Node, tgt.Node));
            }
        }

        // 3. Configure Layered Layout Settings
        var settings = new SugiyamaLayoutSettings
        {
            Transformation = graph.Direction == DiagramDirection.LeftToRight
                ? PlaneTransformation.Rotation(Math.PI / 2)
                : PlaneTransformation.UnitTransformation,
            NodeSeparation = 100,
            LayerSeparation = 160
        };

        var layoutOp = new LayeredLayout(msaglGraph, settings);
        layoutOp.Run();

        // 4. Transform coordinates
        double headerMarginY = 85.0;
        double marginX = 35.0;
        double minX = msaglGraph.BoundingBox.Left;
        double totalW = msaglGraph.BoundingBox.Width + (marginX * 2.0);
        double totalH = msaglGraph.BoundingBox.Height + headerMarginY + 50.0;

        // 5. Build SceneShapes and RoutingBoxes
        var shapes = new List<SceneShape>();
        var shapeBoxes = new Dictionary<EntityId, RoutingBox>();

        foreach (var node in graph.Nodes)
        {
            var (mNode, width, height, wrappedTitles, bodyLines) = nodeInfo[node.Id];
            double left = mNode.BoundingBox.Left - minX + marginX;
            double top = (msaglGraph.BoundingBox.Top - mNode.BoundingBox.Top) + headerMarginY;

            var style = _theme.GetLayerStyle(node.Layer);
            var textRuns = new List<SceneText>();
            double curY = top + 16.0;

            foreach (var t in wrappedTitles)
            {
                var (tw, _) = _measurer.MeasureText(t, _theme.NodeTitleFontSizePt, isBold: true);
                textRuns.Add(new SceneText(t, left + 12.0, curY, _theme.NodeTitleFontSizePt, style.TextHex, true, tw));
                curY += 16.0;
            }

            curY += 2.0;
            foreach (var line in bodyLines)
            {
                var (bw, _) = _measurer.MeasureText(line, _theme.NodeBodyFontSizePt, isBold: false);
                textRuns.Add(new SceneText(line, left + 14.0, curY, _theme.NodeBodyFontSizePt, _theme.TextMuted, false, bw));
                curY += 16.0;
            }

            shapes.Add(new SceneShape(
                node.Id,
                left,
                top,
                width,
                height,
                style.FillHex,
                style.BorderHex,
                _theme.NodeCornerRadius,
                textRuns));

            shapeBoxes[node.Id] = new RoutingBox(left, top, width, height);
        }

        // 6. Route all edges via ObstacleAwareRouter
        var routeRequests = new List<RouteRequest>();
        foreach (var edge in graph.Edges)
        {
            if (shapeBoxes.TryGetValue(edge.SourceId, out var sBox) && shapeBoxes.TryGetValue(edge.TargetId, out var tBox))
            {
                routeRequests.Add(new RouteRequest(edge.SourceId, edge.TargetId, sBox, tBox, edge.Label, edge.IsDashed));
            }
        }

        var obstacles = shapeBoxes.Values.ToList();
        var routeResults = _router.Route(routeRequests, obstacles, Array.Empty<RoutingBox>(), totalW, totalH);

        // 7. Build SceneConnectors
        var connectors = new List<SceneConnector>();
        foreach (var rr in routeResults)
        {
            var origEdge = graph.Edges.FirstOrDefault(e => e.SourceId == rr.SourceId && e.TargetId == rr.TargetId);
            SceneText? labelText = null;

            if (rr.LabelPosition != null && !string.IsNullOrWhiteSpace(origEdge?.Label))
            {
                var (lw, _) = _measurer.MeasureText(origEdge.Label, _theme.EdgeLabelFontSizePt, isBold: false);
                labelText = new SceneText(
                    origEdge.Label,
                    rr.LabelPosition.Value.X,
                    rr.LabelPosition.Value.Y,
                    _theme.EdgeLabelFontSizePt,
                    _theme.InkPrimary,
                    false,
                    lw,
                    IsPadded: rr.IsLabelPadded);
            }

            connectors.Add(new SceneConnector(
                rr.SourceId,
                rr.TargetId,
                rr.Points,
                _theme.InkPrimary,
                origEdge?.IsDashed ?? false,
                labelText));
        }

        // 8. Legend
        var usedLayers = graph.Nodes.Select(n => n.Layer).Distinct().OrderBy(l => (int)l).ToList();
        var legendShapes = new List<SceneShape>();
        if (usedLayers.Count > 1)
        {
            double legendY = totalH - 28.0;
            double legendX = 35.0;

            foreach (var layer in usedLayers)
            {
                var style = _theme.GetLayerStyle(layer);
                string layerName = layer switch
                {
                    DiagramLayer.Presentation => "Presentation",
                    DiagramLayer.BusinessAndServices => "Business & Services",
                    DiagramLayer.Data => "Data",
                    DiagramLayer.Integration => "Integration",
                    DiagramLayer.Infrastructure => "Infrastructure",
                    _ => layer.ToString()
                };

                var (tw, _) = _measurer.MeasureText(layerName, _theme.LegendFontSizePt, false);
                double itemW = 20.0 + 8.0 + tw + 16.0;

                var textRuns = new[]
                {
                    new SceneText(layerName, legendX + 24.0, legendY + 11.0, _theme.LegendFontSizePt, _theme.InkPrimary, false, tw)
                };

                legendShapes.Add(new SceneShape(
                    new EntityId($"legend_{layer}"),
                    legendX,
                    legendY,
                    itemW,
                    16.0,
                    style.FillHex,
                    style.BorderHex,
                    4.0,
                    textRuns));

                legendX += itemW + 14.0;
            }
            totalH += 25.0;
            totalW = Math.Max(totalW, legendX + marginX + 60.0);
        }

        var (titleWidth, _) = _measurer.MeasureText(graph.Title, _theme.TitleFontSizePt, true);
        var (captionWidth, _) = string.IsNullOrWhiteSpace(graph.Caption)
            ? (0.0, 0.0)
            : _measurer.MeasureText(graph.Caption, _theme.CaptionFontSizePt, false);
        totalW = Math.Max(totalW, (Math.Max(titleWidth, captionWidth) * 1.38) + (marginX * 2.0) + 20.0);

        return new DiagramScene(
            graph.Title,
            graph.Caption,
            graph.AltText,
            totalW,
            totalH,
            shapes,
            connectors,
            legendShapes);
    }
}
