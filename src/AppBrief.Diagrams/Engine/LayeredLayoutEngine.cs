using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Scene;
using AppBrief.Diagrams.Styling;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// In-house layered Sugiyama + pure 90° Manhattan orthogonal layout engine (FR-DGM-02, AT-04).
/// Completely deterministic, zero native binary dependencies, strict orthogonal routing without chamfers.
/// </summary>
public sealed class LayeredLayoutEngine : ILayoutEngine
{
    private readonly ITextMeasurer _measurer;
    private readonly DiagramTheme _theme;

    public LayeredLayoutEngine(ITextMeasurer? measurer = null, DiagramTheme? theme = null)
    {
        _measurer = measurer ?? new SkiaTextMeasurer();
        _theme = theme ?? DiagramTheme.Default;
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

        var result = new PositionedDiagram(
            graph,
            scene.TotalWidth,
            scene.TotalHeight,
            posNodes,
            posEdges,
            scene.ExceedsBudget,
            scene.BudgetExceededReason);

        return ValueTask.FromResult(result);
    }

    public DiagramScene BuildScene(DiagramGraph graph, double maxWidthBudgetPx = 1400.0)
    {
        ArgumentNullException.ThrowIfNull(graph);

        // 1. Convert to layout data structures
        var nodeMap = graph.Nodes.ToDictionary(
            n => n.Id.Value,
            n => new Layout.LayoutNode(n.Id.Value, n.Label, n.BodyLines, n.GroupId, n.Layer),
            StringComparer.Ordinal);

        var layoutNodes = nodeMap.Values.ToList();

        var layoutEdges = new List<Layout.LayoutEdge>();
        int edgeIdx = 0;
        foreach (var edge in graph.Edges)
        {
            if (nodeMap.TryGetValue(edge.SourceId.Value, out var src) &&
                nodeMap.TryGetValue(edge.TargetId.Value, out var tgt))
            {
                layoutEdges.Add(new Layout.LayoutEdge($"e_{edgeIdx++}", src, tgt, edge.Label, edge.IsDashed));
            }
        }

        // Phase 1: Node Sizing
        Layout.NodeSizingPhase.Execute(layoutNodes, _measurer, _theme);

        double totalW, totalH;
        bool exceedsBudget = false;
        string? budgetReason = null;
        List<SceneShape>? groupShapes = null;

        if (graph.Mode == LayoutMode.Bands)
        {
            // Phase 8: Band Mode
            var bandRes = Layout.BandLayoutPhase.Execute(layoutNodes, graph.Groups, _theme, maxBandWidthPx: 1100.0);
            totalW = bandRes.TotalWidth;
            totalH = bandRes.TotalHeight;
            groupShapes = bandRes.Groups;
        }
        else
        {
            // Phase 2: Cycle Removal
            Layout.CycleRemovalPhase.Execute(layoutNodes, layoutEdges);

            // Phase 3 & 4: Layering
            var layers = Layout.LayeringPhase.Execute(layoutNodes, layoutEdges);

            // Phase 5: Crossing Minimization
            Layout.CrossingMinimizationPhase.Execute(layers, layoutEdges);

            // Phase 6 & 7: Coordinate Assignment
            var coordRes = Layout.CoordinateAssignmentPhase.Execute(
                layers,
                graph.Direction,
                maxWidthBudgetPx: maxWidthBudgetPx);

            totalW = coordRes.TotalWidth;
            totalH = coordRes.TotalHeight;
            exceedsBudget = coordRes.ExceedsBudget;
            budgetReason = coordRes.Reason;
        }

        // Phase 9 & 10: Pure 90° Manhattan Orthogonal Routing
        Layout.OrthogonalRoutingPhase.Execute(layoutEdges, layoutNodes, graph.Direction);

        // Build SceneShapes
        var shapes = new List<SceneShape>();
        foreach (var node in graph.Nodes)
        {
            var lNode = nodeMap[node.Id.Value];
            var style = _theme.GetLayerStyle(node.Layer);

            var textRuns = new List<SceneText>();
            double curY = lNode.Y + 16.0;

            foreach (var titleLine in lNode.WrappedTitleLines)
            {
                var (tw, _) = _measurer.MeasureText(titleLine, _theme.NodeTitleFontSizePt, isBold: true);
                textRuns.Add(new SceneText(
                    titleLine,
                    lNode.X + 12.0,
                    curY,
                    _theme.NodeTitleFontSizePt,
                    style.TextHex,
                    IsBold: true,
                    MeasuredWidth: tw));
                curY += 16.0;
            }

            curY += 4.0;
            foreach (var body in lNode.BodyLines)
            {
                var (bw, _) = _measurer.MeasureText(body, _theme.NodeBodyFontSizePt, isBold: false);
                textRuns.Add(new SceneText(
                    body,
                    lNode.X + 14.0,
                    curY,
                    _theme.NodeBodyFontSizePt,
                    _theme.TextMuted,
                    IsBold: false,
                    MeasuredWidth: bw));
                curY += 16.0;
            }

            shapes.Add(new SceneShape(
                node.Id,
                lNode.X,
                lNode.Y,
                lNode.Width,
                lNode.Height,
                style.FillHex,
                style.BorderHex,
                _theme.NodeCornerRadius,
                textRuns));
        }

        // Build SceneConnectors
        var connectors = new List<SceneConnector>();
        foreach (var edge in layoutEdges)
        {
            SceneText? labelText = null;
            if (!string.IsNullOrWhiteSpace(edge.Label) && edge.Waypoints.Count >= 2)
            {
                int midIdx = edge.Waypoints.Count / 2;
                var pMid = edge.Waypoints[midIdx];
                var (lw, _) = _measurer.MeasureText(edge.Label, _theme.EdgeLabelFontSizePt, isBold: false);

                labelText = new SceneText(
                    edge.Label,
                    pMid.X,
                    pMid.Y - 6.0,
                    _theme.EdgeLabelFontSizePt,
                    _theme.InkPrimary,
                    IsBold: false,
                    MeasuredWidth: lw);
            }

            connectors.Add(new SceneConnector(
                new EntityId(edge.Source.Id),
                new EntityId(edge.Target.Id),
                edge.Waypoints,
                _theme.InkPrimary,
                edge.IsDashed,
                labelText));
        }

        // Legend generation (sized from measured text)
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

                var (tw, _) = _measurer.MeasureText(layerName, _theme.LegendFontSizePt, isBold: false);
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
        }

        return new DiagramScene(
            graph.Title,
            graph.Caption,
            graph.AltText,
            totalW,
            totalH,
            shapes,
            connectors,
            legendShapes,
            groupShapes,
            exceedsBudget,
            budgetReason);
    }
}
