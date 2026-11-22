using AppBrief.Diagrams.Rendering;
using AppBrief.Diagrams.Scene;

namespace AppBrief.Diagrams.Checking;

/// <summary>
/// Severity level of a diagram validation check.
/// </summary>
public enum CheckSeverity
{
    Warning,
    Error
}

/// <summary>
/// Individual finding produced by diagram automated checks.
/// </summary>
public sealed record CheckFinding(
    string CheckId,
    CheckSeverity Severity,
    IReadOnlyList<string> ElementIds,
    string Message);

/// <summary>
/// Summary metrics computed across the diagram layout.
/// </summary>
public sealed record DiagramMetrics(
    int EdgeCrossings,
    int TotalBends,
    double AspectRatio,
    double LayoutTimeMs);

/// <summary>
/// Aggregated report of automated checks and metrics for a diagram.
/// </summary>
public sealed record DiagramCheckReport(
    bool IsSuccess,
    IReadOnlyList<CheckFinding> Findings,
    DiagramMetrics Metrics);

/// <summary>
/// Automated diagram validation checker implementing the SRS Section 9 visual rules.
/// </summary>
public sealed class DiagramChecker
{
    private readonly PageTarget _pageTarget;

    public DiagramChecker(PageTarget? pageTarget = null)
    {
        _pageTarget = pageTarget ?? PageTarget.A4Landscape;
    }

    public DiagramCheckReport Check(DiagramScene scene, double layoutTimeMs = 0.0)
    {
        ArgumentNullException.ThrowIfNull(scene);

        var findings = new List<CheckFinding>();

        // Check 1: Overlapping shapes
        for (int i = 0; i < scene.Shapes.Count; i++)
        {
            var s1 = scene.Shapes[i];
            for (int j = i + 1; j < scene.Shapes.Count; j++)
            {
                var s2 = scene.Shapes[j];
                if (IsOverlapping(s1.X, s1.Y, s1.Width, s1.Height, s2.X, s2.Y, s2.Width, s2.Height))
                {
                    findings.Add(new CheckFinding(
                        "CHK-01-OVERLAP",
                        CheckSeverity.Error,
                        new[] { s1.Id.Value, s2.Id.Value },
                        $"Shapes '{s1.Id.Value}' and '{s2.Id.Value}' overlap."));
                }
            }
        }

        // Check 2: Elements outside diagram/canvas bounds
        foreach (var shape in scene.Shapes)
        {
            if (shape.X < 0 || shape.Y < 0 ||
                (shape.X + shape.Width) > scene.TotalWidth ||
                (shape.Y + shape.Height) > scene.TotalHeight)
            {
                findings.Add(new CheckFinding(
                    "CHK-02-BOUNDS",
                    CheckSeverity.Error,
                    new[] { shape.Id.Value },
                    $"Shape '{shape.Id.Value}' extends beyond diagram bounds."));
            }
        }

        // Check 2b: Connector points outside canvas bounds
        foreach (var conn in scene.Connectors)
        {
            for (int pIdx = 0; pIdx < conn.Points.Count; pIdx++)
            {
                var pt = conn.Points[pIdx];
                if (pt.X < -0.5 || pt.Y < -0.5 ||
                    pt.X > scene.TotalWidth + 0.5 ||
                    pt.Y > scene.TotalHeight + 0.5)
                {
                    findings.Add(new CheckFinding(
                        "CHK-02-BOUNDS",
                        CheckSeverity.Error,
                        new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}" },
                        $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' point ({pt.X:F1},{pt.Y:F1}) extends beyond diagram bounds (0,0 to {scene.TotalWidth:F1},{scene.TotalHeight:F1})."));
                    break;
                }
            }
        }

        // Check 3: Text below 9 pt at target page size
        foreach (var shape in scene.Shapes)
        {
            foreach (var text in shape.TextRuns)
            {
                double effectivePt = _pageTarget.ComputeEffectiveFontSizePt(scene.TotalWidth, text.FontSizePt);
                if (effectivePt < 9.0 - 0.01) // slight float tolerance
                {
                    findings.Add(new CheckFinding(
                        "CHK-03-FONTSIZE",
                        CheckSeverity.Error,
                        new[] { shape.Id.Value },
                        $"Text '{text.Text}' on shape '{shape.Id.Value}' renders at {effectivePt:F1}pt (< 9pt) on {_pageTarget.Name}."));
                }
            }
        }

        // Check 4 & 5: Connector attachment and orthogonality
        int totalBends = 0;
        foreach (var conn in scene.Connectors)
        {
            if (conn.Points.Count < 2) continue;

            // Orthogonality: each segment must be horizontal or vertical
            for (int p = 0; p < conn.Points.Count - 1; p++)
            {
                var p1 = conn.Points[p];
                var p2 = conn.Points[p + 1];
                double dx = Math.Abs(p1.X - p2.X);
                double dy = Math.Abs(p1.Y - p2.Y);

                if (dx > 0.5 && dy > 0.5)
                {
                    findings.Add(new CheckFinding(
                        "CHK-05-ORTHOGONAL",
                        CheckSeverity.Error,
                        new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}" },
                        $"Connector between '{conn.SourceId.Value}' and '{conn.TargetId.Value}' has non-orthogonal segment ({p1.X:F1},{p1.Y:F1})->({p2.X:F1},{p2.Y:F1})."));
                }
            }

            totalBends += Math.Max(0, conn.Points.Count - 2);

            // Shape attachment
            var startPt = conn.Points[0];
            var endPt = conn.Points[^1];

            var srcShape = scene.Shapes.FirstOrDefault(s => s.Id == conn.SourceId);
            var tgtShape = scene.Shapes.FirstOrDefault(s => s.Id == conn.TargetId);

            if (srcShape != null && !IsOnBoundary(startPt, srcShape, 1.0))
            {
                findings.Add(new CheckFinding(
                    "CHK-04-ATTACHMENT",
                    CheckSeverity.Error,
                    new[] { conn.SourceId.Value },
                    $"Connector origin does not touch shape boundary '{conn.SourceId.Value}'."));
            }

            if (tgtShape != null && !IsOnBoundary(endPt, tgtShape, 1.0))
            {
                findings.Add(new CheckFinding(
                    "CHK-04-ATTACHMENT",
                    CheckSeverity.Error,
                    new[] { conn.TargetId.Value },
                    $"Connector target does not touch shape boundary '{conn.TargetId.Value}'."));
            }
        }

        // Check 6: Edge labels crossing shapes
        foreach (var conn in scene.Connectors)
        {
            if (conn.Label != null)
            {
                // Simple label box estimation
                double labelW = conn.Label.Text.Length * 6.5;
                double labelH = 14.0;
                double labelX = conn.Label.X - labelW / 2.0;
                double labelY = conn.Label.Y - labelH;

                foreach (var shape in scene.Shapes)
                {
                    if (IsOverlapping(labelX, labelY, labelW, labelH, shape.X, shape.Y, shape.Width, shape.Height))
                    {
                        findings.Add(new CheckFinding(
                            "CHK-06-LABELCROSS",
                            CheckSeverity.Error,
                            new[] { shape.Id.Value, conn.Label.Text },
                            $"Edge label '{conn.Label.Text}' crosses over shape '{shape.Id.Value}'."));
                    }
                }
            }
        }

        // Check 7: Label overflow (CHK-07-LABEL-OVERFLOW)
        var allCheckedShapes = scene.Shapes.Concat(scene.LegendShapes);
        if (scene.Groups != null) allCheckedShapes = allCheckedShapes.Concat(scene.Groups);

        foreach (var shape in allCheckedShapes)
        {
            foreach (var text in shape.TextRuns)
            {
                double rightBound = text.X + (text.MeasuredWidth > 0 ? text.MeasuredWidth : text.Text.Length * 6.0);
                if (rightBound > (shape.X + shape.Width + 1.0)) // 1px float tolerance
                {
                    findings.Add(new CheckFinding(
                        "CHK-07-LABEL-OVERFLOW",
                        CheckSeverity.Error,
                        new[] { shape.Id.Value, text.Text },
                        $"Text '{text.Text}' on shape '{shape.Id.Value}' overflows shape boundary (Right: {rightBound:F1} > ShapeRight: {shape.X + shape.Width:F1})."));
                }
            }
        }

        // Check 8: Edge passing through non-endpoint node interior (CHK-08-EDGE-THROUGH-NODE)
        foreach (var conn in scene.Connectors)
        {
            if (conn.Points.Count < 2) continue;

            for (int p = 0; p < conn.Points.Count - 1; p++)
            {
                var p1 = conn.Points[p];
                var p2 = conn.Points[p + 1];

                foreach (var shape in scene.Shapes)
                {
                    // Skip if shape is the source or target of this connector
                    if (shape.Id == conn.SourceId || shape.Id == conn.TargetId)
                        continue;

                    if (SegmentIntersectsRectInterior(p1, p2, shape.X, shape.Y, shape.Width, shape.Height))
                    {
                        findings.Add(new CheckFinding(
                            "CHK-08-EDGE-THROUGH-NODE",
                            CheckSeverity.Error,
                            new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", shape.Id.Value },
                            $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' passes through interior of node '{shape.Id.Value}'."));
                    }
                }
            }
        }

        // Check 10: Connector crossing group title strips (CHK-10-GROUP-TITLE)
        if (scene.Groups != null)
        {
            foreach (var group in scene.Groups)
            {
                // Group title bar strip is top 32px of the group rectangle
                double titleX = group.X;
                double titleY = group.Y;
                double titleW = group.Width;
                double titleH = Math.Min(32.0, group.Height);

                foreach (var conn in scene.Connectors)
                {
                    if (conn.Points.Count < 2) continue;

                    for (int p = 0; p < conn.Points.Count - 1; p++)
                    {
                        var p1 = conn.Points[p];
                        var p2 = conn.Points[p + 1];

                        if (SegmentIntersectsRectInterior(p1, p2, titleX, titleY, titleW, titleH))
                        {
                            findings.Add(new CheckFinding(
                                "CHK-10-GROUP-TITLE",
                                CheckSeverity.Error,
                                new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", group.Id.Value },
                                $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' crosses title bar of group '{group.Id.Value}'."));
                        }
                    }
                }
            }
        }

        // Check 11: Connector runs along shape or group border (CHK-11-COLLINEAR-BORDER)
        foreach (var conn in scene.Connectors)
        {
            for (int p = 0; p < conn.Points.Count - 1; p++)
            {
                var p1 = conn.Points[p];
                var p2 = conn.Points[p + 1];

                var allBorders = scene.Shapes.Select(s => (X: s.X, Y: s.Y, Width: s.Width, Height: s.Height, Id: s.Id.Value))
                    .Concat(scene.Groups?.Select(g => (X: g.X, Y: g.Y, Width: g.Width, Height: g.Height, Id: g.Id.Value)) ?? Enumerable.Empty<(double X, double Y, double Width, double Height, string Id)>());

                foreach (var b in allBorders)
                {
                    if (IsSegmentCollinearWithBorder(p1, p2, b.X, b.Y, b.Width, b.Height, 2.5))
                    {
                        findings.Add(new CheckFinding(
                            "CHK-11-COLLINEAR-BORDER",
                            CheckSeverity.Error,
                            new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", b.Id },
                            $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' runs collinear along border of '{b.Id}'."));
                    }
                }
            }
        }

        // Check 12: Connector touches any text bounding box (split into CHK-12a..CHK-12e)
        foreach (var conn in scene.Connectors)
        {
            for (int p = 0; p < conn.Points.Count - 1; p++)
            {
                var p1 = conn.Points[p];
                var p2 = conn.Points[p + 1];

                // Check edge label collisions (12a: own edge label, 12b: other edge label)
                foreach (var otherConn in scene.Connectors)
                {
                    if (otherConn.Label != null)
                    {
                        var lbl = otherConn.Label;
                        double lblW = lbl.MeasuredWidth > 0 ? lbl.MeasuredWidth : (lbl.Text.Length * 6.5);
                        double lblH = lbl.FontSizePt * 1.25;
                        double lblY = lbl.Y - (lbl.FontSizePt * 0.9);
                        double lblX = lbl.X - (lblW / 2.0); // text-anchor="middle"

                        if (SegmentIntersectsRectInterior(p1, p2, lblX, lblY, lblW, lblH, padding: -1.0))
                        {
                            bool isOwnEdge = conn.SourceId == otherConn.SourceId && conn.TargetId == otherConn.TargetId;
                            if (isOwnEdge && lbl.IsPadded)
                            {
                                findings.Add(new CheckFinding(
                                    "CHK-12a-LABEL-TOUCH-OWN-PADDED",
                                    CheckSeverity.Warning,
                                    new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", lbl.Text },
                                    $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' sits on its own padded edge label '{lbl.Text}'."));
                            }
                            else
                            {
                                string chkId = isOwnEdge ? "CHK-12a-LABEL-TOUCH-OWN" : "CHK-12b-LABEL-TOUCH-OTHER";
                                string kindDesc = isOwnEdge ? "its own edge label" : $"edge label of '{otherConn.SourceId.Value}->{otherConn.TargetId.Value}'";

                                findings.Add(new CheckFinding(
                                    chkId,
                                    CheckSeverity.Error,
                                    new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", $"{otherConn.SourceId.Value}->{otherConn.TargetId.Value}", lbl.Text },
                                    $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches {kindDesc} '{lbl.Text}'."));
                            }
                        }
                    }
                }

                // Check node text collisions (12c)
                foreach (var shape in scene.Shapes)
                {
                    foreach (var text in shape.TextRuns)
                    {
                        double textW = text.MeasuredWidth > 0 ? text.MeasuredWidth : (text.Text.Length * 6.5);
                        double textH = text.FontSizePt * 1.25;
                        double textY = text.Y - (text.FontSizePt * 0.9);
                        double textX = text.X;

                        if (SegmentIntersectsRectInterior(p1, p2, textX, textY, textW, textH, padding: -1.0))
                        {
                            findings.Add(new CheckFinding(
                                "CHK-12c-NODE-TEXT-TOUCH",
                                CheckSeverity.Error,
                                new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", shape.Id.Value, text.Text },
                                $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches node text '{text.Text}' of '{shape.Id.Value}'."));
                        }
                    }
                }

                // Check group title text collisions (12d)
                if (scene.Groups != null)
                {
                    foreach (var group in scene.Groups)
                    {
                        foreach (var text in group.TextRuns)
                        {
                            double textW = text.MeasuredWidth > 0 ? text.MeasuredWidth : (text.Text.Length * 7.5);
                            double textH = text.FontSizePt * 1.25;
                            double textY = text.Y - (text.FontSizePt * 0.9);
                            double textX = text.X;

                            if (SegmentIntersectsRectInterior(p1, p2, textX, textY, textW, textH, padding: -1.0))
                            {
                                findings.Add(new CheckFinding(
                                    "CHK-12d-GROUP-TITLE-TOUCH",
                                    CheckSeverity.Error,
                                    new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", group.Id.Value, text.Text },
                                    $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches group title text '{text.Text}' of '{group.Id.Value}'."));
                            }
                        }
                    }
                }

                // Check legend text collisions (12e)
                foreach (var legend in scene.LegendShapes)
                {
                    foreach (var text in legend.TextRuns)
                    {
                        double textW = text.MeasuredWidth > 0 ? text.MeasuredWidth : (text.Text.Length * 6.5);
                        double textH = text.FontSizePt * 1.25;
                        double textY = text.Y - (text.FontSizePt * 0.9);
                        double textX = text.X;

                        if (SegmentIntersectsRectInterior(p1, p2, textX, textY, textW, textH, padding: -1.0))
                        {
                            findings.Add(new CheckFinding(
                                "CHK-12e-LEGEND-TEXT-TOUCH",
                                CheckSeverity.Error,
                                new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}", legend.Id.Value, text.Text },
                                $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' touches legend text '{text.Text}' of '{legend.Id.Value}'."));
                        }
                    }
                }
            }
        }

        // Check 14: Detour ratio & Self-loop bounds (CHK-14-DETOUR-RATIO and CHK-14s-SELF-LOOP-BOUNDS)
        foreach (var conn in scene.Connectors)
        {
            bool isSelfLoop = conn.SourceId == conn.TargetId;
            if (isSelfLoop)
            {
                var shape = scene.Shapes.FirstOrDefault(s => s.Id == conn.SourceId);
                if (shape != null)
                {
                    double allowedLeft = shape.X - 60.0;
                    double allowedRight = shape.X + shape.Width + 60.0;
                    double allowedTop = shape.Y - 60.0;
                    double allowedBottom = shape.Y + shape.Height + 60.0;

                    foreach (var pt in conn.Points)
                    {
                        if (pt.X < allowedLeft || pt.X > allowedRight || pt.Y < allowedTop || pt.Y > allowedBottom)
                        {
                            findings.Add(new CheckFinding(
                                "CHK-14s-SELF-LOOP-BOUNDS",
                                CheckSeverity.Error,
                                new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}" },
                                $"Self-loop '{conn.SourceId.Value}' point ({pt.X:F1},{pt.Y:F1}) exceeds 60px node bounding boundary."));
                            break;
                        }
                    }
                }
                continue;
            }

            double actualLen = 0;
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                actualLen += Math.Abs(conn.Points[i].X - conn.Points[i + 1].X) +
                             Math.Abs(conn.Points[i].Y - conn.Points[i + 1].Y);
            }

            var pStart = conn.Points[0];
            var pEnd = conn.Points[^1];
            double manhattan = Math.Abs(pStart.X - pEnd.X) + Math.Abs(pStart.Y - pEnd.Y);
            if (manhattan < 5.0) manhattan = 5.0;

            double ratio = actualLen / manhattan;
            if (ratio > 3.0)
            {
                findings.Add(new CheckFinding(
                    "CHK-14-DETOUR-RATIO",
                    CheckSeverity.Error,
                    new[] { $"{conn.SourceId.Value}->{conn.TargetId.Value}" },
                    $"Connector '{conn.SourceId.Value}->{conn.TargetId.Value}' has excessive detour ratio {ratio:F2} (> 3.0)."));
            }
        }
        var segments = new List<(string ConnId, (double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var conn in scene.Connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                segments.Add(($"{conn.SourceId.Value}->{conn.TargetId.Value}", conn.Points[i], conn.Points[i + 1]));
            }
        }

        for (int i = 0; i < segments.Count; i++)
        {
            for (int j = i + 1; j < segments.Count; j++)
            {
                var s1 = segments[i];
                var s2 = segments[j];
                if (s1.ConnId == s2.ConnId) continue;

                if (SegmentsOverlapCollinear(s1.P1, s1.P2, s2.P1, s2.P2, 2.5))
                {
                    findings.Add(new CheckFinding(
                        "CHK-13-SHARED-TRACK",
                        CheckSeverity.Error,
                        new[] { s1.ConnId, s2.ConnId },
                        $"Connectors '{s1.ConnId}' and '{s2.ConnId}' share overlapping collinear track."));
                }
            }
        }

        // Metrics: Edge Crossings
        int edgeCrossings = CountEdgeCrossings(scene.Connectors);
        double aspectRatio = scene.TotalHeight > 0 ? Math.Round(scene.TotalWidth / scene.TotalHeight, 2) : 1.0;

        var metrics = new DiagramMetrics(edgeCrossings, totalBends, aspectRatio, layoutTimeMs);
        bool isSuccess = findings.All(f => f.Severity != CheckSeverity.Error);

        return new DiagramCheckReport(isSuccess, findings, metrics);
    }

    private static bool IsOverlapping(double x1, double y1, double w1, double h1, double x2, double y2, double w2, double h2)
    {
        return !(x1 + w1 <= x2 || x2 + w2 <= x1 || y1 + h1 <= y2 || y2 + h2 <= y1);
    }

    private static bool IsOnBoundary((double X, double Y) pt, SceneShape s, double tol)
    {
        bool onLeftOrRight = (Math.Abs(pt.X - s.X) <= tol || Math.Abs(pt.X - (s.X + s.Width)) <= tol) &&
                             (pt.Y >= s.Y - tol && pt.Y <= s.Y + s.Height + tol);
        bool onTopOrBottom = (Math.Abs(pt.Y - s.Y) <= tol || Math.Abs(pt.Y - (s.Y + s.Height)) <= tol) &&
                             (pt.X >= s.X - tol && pt.X <= s.X + s.Width + tol);
        return onLeftOrRight || onTopOrBottom;
    }

    private static int CountEdgeCrossings(IReadOnlyList<SceneConnector> connectors)
    {
        var segments = new List<((double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var c in connectors)
        {
            for (int i = 0; i < c.Points.Count - 1; i++)
            {
                segments.Add((c.Points[i], c.Points[i + 1]));
            }
        }

        int crossings = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            for (int j = i + 1; j < segments.Count; j++)
            {
                if (SegmentsIntersect(segments[i].P1, segments[i].P2, segments[j].P1, segments[j].P2))
                {
                    crossings++;
                }
            }
        }
        return crossings;
    }

    private static bool SegmentsIntersect((double X, double Y) a1, (double X, double Y) a2, (double X, double Y) b1, (double X, double Y) b2)
    {
        // Ignore consecutive sharing segments
        if (PointsEqual(a1, b1) || PointsEqual(a1, b2) || PointsEqual(a2, b1) || PointsEqual(a2, b2))
            return false;

        double d1 = Direction(b1, b2, a1);
        double d2 = Direction(b1, b2, a2);
        double d3 = Direction(a1, a2, b1);
        double d4 = Direction(a1, a2, b2);

        if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
            ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
            return true;

        return false;
    }

    private static double Direction((double X, double Y) pi, (double X, double Y) pj, (double X, double Y) pk)
    {
        return (pk.X - pi.X) * (pj.Y - pi.Y) - (pj.X - pi.X) * (pk.Y - pi.Y);
    }

    private static bool PointsEqual((double X, double Y) p1, (double X, double Y) p2)
    {
        return Math.Abs(p1.X - p2.X) < 0.1 && Math.Abs(p1.Y - p2.Y) < 0.1;
    }

    private static bool SegmentIntersectsRectInterior((double X, double Y) p1, (double X, double Y) p2, double rx, double ry, double rw, double rh, double padding = 1.0)
    {
        double minX = rx + padding;
        double maxX = rx + rw - padding;
        double minY = ry + padding;
        double maxY = ry + rh - padding;

        if (minX >= maxX || minY >= maxY) return false;

        // Bounding box of segment
        double segMinX = Math.Min(p1.X, p2.X);
        double segMaxX = Math.Max(p1.X, p2.X);
        double segMinY = Math.Min(p1.Y, p2.Y);
        double segMaxY = Math.Max(p1.Y, p2.Y);

        if (segMaxX <= minX || segMinX >= maxX || segMaxY <= minY || segMinY >= maxY)
            return false;

        // For orthogonal segments:
        if (Math.Abs(p1.X - p2.X) < 0.5) // Vertical segment
        {
            return p1.X > minX && p1.X < maxX && segMinY < maxY && segMaxY > minY;
        }
        if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal segment
        {
            return p1.Y > minY && p1.Y < maxY && segMinX < maxX && segMaxX > minX;
        }

        return false;
    }

    private static bool IsSegmentCollinearWithBorder((double X, double Y) p1, (double X, double Y) p2, double bx, double by, double bw, double bh, double minOverlap)
    {
        bool isVert = Math.Abs(p1.X - p2.X) < 0.5;
        bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.5;
        if (!isVert && !isHoriz) return false;

        double bRight = bx + bw;
        double bBottom = by + bh;

        if (isVert)
        {
            bool onLeft = Math.Abs(p1.X - bx) < 1.0;
            bool onRight = Math.Abs(p1.X - bRight) < 1.0;
            if (onLeft || onRight)
            {
                double sMin = Math.Min(p1.Y, p2.Y);
                double sMax = Math.Max(p1.Y, p2.Y);
                double overlap = Math.Min(sMax, bBottom) - Math.Max(sMin, by);
                return overlap >= minOverlap;
            }
        }
        else // Horizontal
        {
            bool onTop = Math.Abs(p1.Y - by) < 1.0;
            bool onBottom = Math.Abs(p1.Y - bBottom) < 1.0;
            if (onTop || onBottom)
            {
                double sMin = Math.Min(p1.X, p2.X);
                double sMax = Math.Max(p1.X, p2.X);
                double overlap = Math.Min(sMax, bRight) - Math.Max(sMin, bx);
                return overlap >= minOverlap;
            }
        }

        return false;
    }

    private static bool SegmentsOverlapCollinear(
        (double X, double Y) a1, (double X, double Y) a2,
        (double X, double Y) b1, (double X, double Y) b2,
        double minOverlap)
    {
        bool aVert = Math.Abs(a1.X - a2.X) < 0.5;
        bool bVert = Math.Abs(b1.X - b2.X) < 0.5;
        if (aVert != bVert) return false;

        if (aVert)
        {
            if (Math.Abs(a1.X - b1.X) > 1.0) return false;
            double aMin = Math.Min(a1.Y, a2.Y);
            double aMax = Math.Max(a1.Y, a2.Y);
            double bMin = Math.Min(b1.Y, b2.Y);
            double bMax = Math.Max(b1.Y, b2.Y);
            double overlap = Math.Min(aMax, bMax) - Math.Max(aMin, bMin);
            return overlap >= minOverlap;
        }
        else
        {
            if (Math.Abs(a1.Y - b1.Y) > 1.0) return false;
            double aMin = Math.Min(a1.X, a2.X);
            double aMax = Math.Max(a1.X, a2.X);
            double bMin = Math.Min(b1.X, b2.X);
            double bMax = Math.Max(b1.X, b2.X);
            double overlap = Math.Min(aMax, bMax) - Math.Max(aMin, bMin);
            return overlap >= minOverlap;
        }
    }
}
