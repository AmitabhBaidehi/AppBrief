using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Diagrams.Measurement;
using AppBrief.Diagrams.Scene;
using AppBrief.Diagrams.Styling;
using Microsoft.Msagl.Core.Geometry;
using Microsoft.Msagl.Core.Geometry.Curves;
using Microsoft.Msagl.Core.Layout;
using Microsoft.Msagl.Core.Routing;
using Microsoft.Msagl.Layout.Layered;
using MsaglEdge = Microsoft.Msagl.Core.Layout.Edge;
using MsaglGeometryGraph = Microsoft.Msagl.Core.Layout.GeometryGraph;
using MsaglNode = Microsoft.Msagl.Core.Layout.Node;

namespace AppBrief.Diagrams.Engine;

/// <summary>
/// MSAGL-backed layered layout engine implementing ILayoutEngine (FR-DGM-02, AT-04).
/// </summary>
public sealed class MsaglLayoutEngine : ILayoutEngine
{
    private readonly ITextMeasurer _measurer;
    private readonly DiagramTheme _theme;

    public MsaglLayoutEngine(ITextMeasurer? measurer = null, DiagramTheme? theme = null)
    {
        _measurer = measurer ?? new SkiaTextMeasurer();
        _theme = theme ?? DiagramTheme.Default;
    }

    /// <inheritdoc />
    public ValueTask<PositionedDiagram> ComputeLayoutAsync(DiagramGraph graph, CancellationToken cancellationToken = default)
    {
        var scene = BuildScene(graph);

        // Convert Scene into PositionedDiagram (to satisfy ILayoutEngine contract)
        var posNodes = scene.Shapes.Select(s => new PositionedNode(
            graph.Nodes.First(n => n.Id == s.Id),
            s.X, s.Y, s.Width, s.Height)).ToList();

        var posEdges = scene.Connectors.Select(c => new PositionedEdge(
            graph.Edges.First(e => e.SourceId == c.SourceId && e.TargetId == c.TargetId),
            c.Points)).ToList();

        var result = new PositionedDiagram(graph, scene.TotalWidth, scene.TotalHeight, posNodes, posEdges);
        return ValueTask.FromResult(result);
    }

    /// <summary>
    /// Builds a fully positioned DiagramScene using MSAGL's layered layout.
    /// </summary>
    public DiagramScene BuildScene(DiagramGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);

        var msaglGraph = new MsaglGeometryGraph();
        var nodeMap = new Dictionary<EntityId, (MsaglNode Node, double Width, double Height, IReadOnlyList<string> Lines)>();

        // 1. Measure and create MSAGL nodes
        foreach (var node in graph.Nodes)
        {
            var (titleW, titleH) = _measurer.MeasureText(node.Label, _theme.NodeTitleFontSizePt, true);
            double maxW = titleW + 32.0;
            double nodeH = titleH + 24.0;

            var bodyLines = node.BodyLines ?? Array.Empty<string>();
            foreach (var line in bodyLines)
            {
                var (lw, lh) = _measurer.MeasureText(line, _theme.NodeBodyFontSizePt, false);
                if (lw + 28.0 > maxW) maxW = lw + 28.0;
                nodeH += lh + 6.0;
            }

            maxW = Math.Max(maxW, 110.0);
            nodeH = Math.Max(nodeH, 46.0);

            var msaglNode = new MsaglNode(CurveFactory.CreateRectangle(maxW, nodeH, new Point(0, 0)));
            msaglGraph.Nodes.Add(msaglNode);
            nodeMap[node.Id] = (msaglNode, maxW, nodeH, bodyLines);
        }

        // 2. Add Edges
        var edgeMap = new List<(DiagramEdge GraphEdge, MsaglEdge MsaglEdge)>();
        foreach (var edge in graph.Edges)
        {
            if (nodeMap.TryGetValue(edge.SourceId, out var src) && nodeMap.TryGetValue(edge.TargetId, out var tgt))
            {
                var msEdge = new MsaglEdge(src.Node, tgt.Node)
                {
                    LineWidth = 1.5
                };
                msaglGraph.Edges.Add(msEdge);
                edgeMap.Add((edge, msEdge));
            }
        }

        // 3. Configure Layered Layout Settings
        var settings = new SugiyamaLayoutSettings
        {
            Transformation = graph.Direction == DiagramDirection.LeftToRight
                ? PlaneTransformation.Rotation(Math.PI / 2)
                : PlaneTransformation.UnitTransformation,
            EdgeRoutingSettings = { EdgeRoutingMode = EdgeRoutingMode.Rectilinear },
            NodeSeparation = 30,
            LayerSeparation = 45
        };

        // 4. Run MSAGL Layout
        var layoutOp = new LayeredLayout(msaglGraph, settings);
        layoutOp.Run();

        // 5. Transform coordinates to non-negative origin with margin
        double headerMarginY = 85.0; // Margin for Title and Caption
        double marginX = 35.0;
        double minX = msaglGraph.BoundingBox.Left;
        double minY = msaglGraph.BoundingBox.Bottom;

        double totalW = msaglGraph.BoundingBox.Width + (marginX * 2.0);
        double totalH = msaglGraph.BoundingBox.Height + headerMarginY + 50.0;

        // 6. Build SceneShapes
        var shapes = new List<SceneShape>();
        foreach (var node in graph.Nodes)
        {
            var (mNode, width, height, bodyLines) = nodeMap[node.Id];
            double left = mNode.BoundingBox.Left - minX + marginX;
            // Invert MSAGL Y (Cartesian to Canvas)
            double top = (msaglGraph.BoundingBox.Top - mNode.BoundingBox.Top) + headerMarginY;

            var style = _theme.GetLayerStyle(node.Layer);
            var textRuns = new List<SceneText>
            {
                new SceneText(node.Label, left + 12.0, top + 18.0, _theme.NodeTitleFontSizePt, style.TextHex, true)
            };

            double curY = top + 34.0;
            foreach (var line in bodyLines)
            {
                textRuns.Add(new SceneText(line, left + 14.0, curY, _theme.NodeBodyFontSizePt, _theme.TextMuted, false));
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
        }

        // 7. Build SceneConnectors
        var connectors = new List<SceneConnector>();
        foreach (var (gEdge, mEdge) in edgeMap)
        {
            var points = new List<(double X, double Y)>();
            if (mEdge.Curve != null)
            {
                // Extract polyline waypoints from curve segments
                if (mEdge.Curve is Curve composite)
                {
                    points.Add(MapPoint(composite.Segments[0].Start, minX, msaglGraph.BoundingBox.Top, marginX, headerMarginY));
                    foreach (var seg in composite.Segments)
                    {
                        points.Add(MapPoint(seg.End, minX, msaglGraph.BoundingBox.Top, marginX, headerMarginY));
                    }
                }
                else
                {
                    points.Add(MapPoint(mEdge.Curve.Start, minX, msaglGraph.BoundingBox.Top, marginX, headerMarginY));
                    points.Add(MapPoint(mEdge.Curve.End, minX, msaglGraph.BoundingBox.Top, marginX, headerMarginY));
                }
            }

            // Fallback straight orthogonal route if curve was empty
            if (points.Count < 2)
            {
                var sShape = shapes.First(s => s.Id == gEdge.SourceId);
                var tShape = shapes.First(s => s.Id == gEdge.TargetId);
                points.Add((sShape.X + sShape.Width / 2, sShape.Y + sShape.Height));
                points.Add((tShape.X + tShape.Width / 2, tShape.Y));
            }

            SceneText? labelText = null;
            if (!string.IsNullOrWhiteSpace(gEdge.Label))
            {
                var midPoint = points[points.Count / 2];
                labelText = new SceneText(gEdge.Label, midPoint.X, midPoint.Y - 4.0, _theme.EdgeLabelFontSizePt, _theme.InkPrimary);
            }

            connectors.Add(new SceneConnector(
                gEdge.SourceId,
                gEdge.TargetId,
                points,
                _theme.InkPrimary,
                gEdge.IsDashed,
                labelText));
        }

        // 8. Legend Generation (UI-02, SRS Section 9)
        var usedLayers = graph.Nodes.Select(n => n.Layer).Distinct().OrderBy(l => (int)l).ToList();
        var legendShapes = new List<SceneShape>();
        if (usedLayers.Count > 1)
        {
            double legendY = totalH - 30.0;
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

                var (tw, _) = _measurer.MeasureText(layerName, _theme.LegendFontSizePt);
                double itemW = 16.0 + 8.0 + tw + 16.0;

                var textRuns = new[]
                {
                    new SceneText(layerName, legendX + 22.0, legendY + 11.0, _theme.LegendFontSizePt, _theme.InkPrimary, false)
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

                legendX += itemW + 12.0;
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

    private static (double X, double Y) MapPoint(Point p, double minX, double maxMsaglY, double marginX, double headerMarginY)
    {
        double x = p.X - minX + marginX;
        double y = (maxMsaglY - p.Y) + headerMarginY;
        return (x, y);
    }
}
