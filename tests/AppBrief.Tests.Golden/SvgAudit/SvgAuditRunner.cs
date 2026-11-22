using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AppBrief.Tests.Golden.SvgAudit;

public sealed record AuditFinding(
    string CheckId,
    string Message,
    IReadOnlyList<string> ElementIds);

public sealed record SvgAuditReport(
    bool IsSuccess,
    IReadOnlyList<AuditFinding> Findings,
    double MaxDetourRatio,
    int TotalConnectors);

public sealed class SvgAuditRunner
{
    private static readonly char[] ViewBoxSeparators = new[] { ' ', ',' };

    private sealed record Box(double X, double Y, double Width, double Height, string Id, string Role)
    {
        public double Right => X + Width;
        public double Bottom => Y + Height;
    }

    private sealed record Connector(string From, string To, List<(double X, double Y)> Points);

    public SvgAuditReport Audit(string svgContent, string fixtureName = "", string strategyName = "")
    {
        ArgumentNullException.ThrowIfNull(svgContent);

        var doc = XDocument.Parse(svgContent);
        var ns = doc.Root?.Name.Namespace ?? XNamespace.None;
        var findings = new List<AuditFinding>();

        var inv = CultureInfo.InvariantCulture;

        // 1. Canvas Size
        double canvasW = 0, canvasH = 0;
        var viewBoxAttr = doc.Root?.Attribute("viewBox")?.Value;
        if (!string.IsNullOrEmpty(viewBoxAttr))
        {
            var parts = viewBoxAttr.Split(ViewBoxSeparators, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 4)
            {
                double.TryParse(parts[2], NumberStyles.Float, inv, out canvasW);
                double.TryParse(parts[3], NumberStyles.Float, inv, out canvasH);
            }
        }
        if (canvasW <= 0)
        {
            double.TryParse(doc.Root?.Attribute("width")?.Value, NumberStyles.Float, inv, out canvasW);
            double.TryParse(doc.Root?.Attribute("height")?.Value, NumberStyles.Float, inv, out canvasH);
        }

        // 2. Parse Nodes & Groups
        var nodes = new List<Box>();
        var groups = new List<Box>();
        var textBoxes = new List<Box>();
        var edgeLabelPads = new List<Box>();

        foreach (var rect in doc.Descendants(ns + "rect"))
        {
            var role = rect.Attribute("data-role")?.Value;
            if (role == "edge-label-pad")
            {
                double px = double.Parse(rect.Attribute("x")?.Value ?? "0", inv);
                double py = double.Parse(rect.Attribute("y")?.Value ?? "0", inv);
                double pw = double.Parse(rect.Attribute("width")?.Value ?? "0", inv);
                double ph = double.Parse(rect.Attribute("height")?.Value ?? "0", inv);
                var pFrom = rect.Attribute("data-from")?.Value ?? "";
                var pTo = rect.Attribute("data-to")?.Value ?? "";
                edgeLabelPads.Add(new Box(px, py, pw, ph, $"{pFrom}->{pTo}", role));
            }
        }

        foreach (var g in doc.Descendants(ns + "g"))
        {
            var role = g.Attribute("data-role")?.Value;
            var id = g.Attribute("data-id")?.Value ?? g.Attribute("id")?.Value ?? "unknown";
            var rect = g.Element(ns + "rect");

            if (rect != null)
            {
                double rx = double.Parse(rect.Attribute("x")?.Value ?? "0", inv);
                double ry = double.Parse(rect.Attribute("y")?.Value ?? "0", inv);
                double rw = double.Parse(rect.Attribute("width")?.Value ?? "0", inv);
                double rh = double.Parse(rect.Attribute("height")?.Value ?? "0", inv);

                var box = new Box(rx, ry, rw, rh, id, role ?? "box");
                if (role == "group") groups.Add(box);
                else nodes.Add(box);
            }
        }

        // 3. Parse All Text Elements
        foreach (var text in doc.Descendants(ns + "text"))
        {
            var role = text.Attribute("data-role")?.Value ?? "text";
            double tx = double.Parse(text.Attribute("x")?.Value ?? "0", inv);
            double ty = double.Parse(text.Attribute("y")?.Value ?? "0", inv);

            double fontSize = 10.0;
            var fsAttr = text.Attribute("font-size")?.Value;
            if (!string.IsNullOrEmpty(fsAttr))
            {
                var clean = fsAttr.Replace("pt", "", StringComparison.OrdinalIgnoreCase).Replace("px", "", StringComparison.OrdinalIgnoreCase);
                double.TryParse(clean, NumberStyles.Float, inv, out fontSize);
            }

            double textW = 0;
            var tlAttr = text.Attribute("textLength")?.Value;
            if (!string.IsNullOrEmpty(tlAttr))
            {
                double.TryParse(tlAttr, NumberStyles.Float, inv, out textW);
            }
            if (textW <= 0)
            {
                textW = text.Value.Length * (fontSize * 0.65);
            }

            double textH = fontSize * 1.25;
            // In SVG, y is the text baseline, so the bounding box top is approximately y - fontSize
            double textY = ty - (fontSize * 0.9);
            double textX = tx;

            var anchor = text.Attribute("text-anchor")?.Value;
            if (anchor == "middle")
            {
                textX = tx - (textW / 2.0);
            }

            var parentG = text.Ancestors(ns + "g").FirstOrDefault();
            var parentId = parentG?.Attribute("data-id")?.Value ?? parentG?.Attribute("id")?.Value;
            var dataFrom = text.Attribute("data-from")?.Value;
            var dataTo = text.Attribute("data-to")?.Value;
            string boxId;
            if (!string.IsNullOrEmpty(dataFrom) && !string.IsNullOrEmpty(dataTo))
            {
                boxId = $"{dataFrom}->{dataTo}:{text.Value}";
            }
            else
            {
                boxId = $"{parentId ?? "text"}:{text.Value}";
            }

            textBoxes.Add(new Box(textX, textY, textW, textH, boxId, role));
        }

        // 4. Parse Connectors
        var connectors = new List<Connector>();
        foreach (var path in doc.Descendants(ns + "path"))
        {
            var role = path.Attribute("data-role")?.Value;
            if (role != "edge" && path.Attribute("marker-end") == null) continue;

            var from = path.Attribute("data-from")?.Value ?? "unknown";
            var to = path.Attribute("data-to")?.Value ?? "unknown";
            var d = path.Attribute("d")?.Value ?? "";

            var pts = ParsePathData(d, inv);
            if (pts.Count >= 2)
            {
                connectors.Add(new Connector(from, to, pts));
            }
        }

        // --- AUDIT CHECKS ---

        // Check A8: ORTHOGONALITY (strictly horizontal or vertical, tolerance 0.01 px)
        foreach (var conn in connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                var p1 = conn.Points[i];
                var p2 = conn.Points[i + 1];
                double dx = Math.Abs(p1.X - p2.X);
                double dy = Math.Abs(p1.Y - p2.Y);

                if (dx > 0.01 && dy > 0.01)
                {
                    findings.Add(new AuditFinding(
                        "A8-ORTHOGONALITY",
                        $"Connector '{conn.From}->{conn.To}' segment from ({p1.X:F2},{p1.Y:F2}) to ({p2.X:F2},{p2.Y:F2}) is non-orthogonal (dx={dx:F2}, dy={dy:F2}).",
                        new[] { $"{conn.From}->{conn.To}" }));
                }
            }
        }

        // Check A5: Any connector point outside canvas
        foreach (var conn in connectors)
        {
            foreach (var pt in conn.Points)
            {
                if (pt.X < -0.5 || pt.Y < -0.5 || pt.X > canvasW + 0.5 || pt.Y > canvasH + 0.5)
                {
                    findings.Add(new AuditFinding(
                        "A5-OUTSIDE-CANVAS",
                        $"Connector '{conn.From}->{conn.To}' point ({pt.X:F1},{pt.Y:F1}) is outside canvas (0,0 to {canvasW:F1},{canvasH:F1}).",
                        new[] { $"{conn.From}->{conn.To}" }));
                    break;
                }
            }
        }

        // Check A1: Connector touches or crosses text bounding boxes (split into A1a..A1e)
        foreach (var conn in connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                var p1 = conn.Points[i];
                var p2 = conn.Points[i + 1];

                foreach (var tb in textBoxes)
                {
                    if (SegmentIntersectsBoxInterior(p1, p2, tb, padding: -1.0))
                    {
                        string checkId;
                        string kindDesc;

                        if (tb.Role == "edge-label")
                        {
                            bool isOwnEdge = tb.Id.Contains(conn.From, StringComparison.Ordinal) &&
                                             tb.Id.Contains(conn.To, StringComparison.Ordinal);
                            if (isOwnEdge)
                            {
                                bool hasPad = edgeLabelPads.Any(pad => pad.Id.Contains(conn.From, StringComparison.Ordinal) &&
                                                                      pad.Id.Contains(conn.To, StringComparison.Ordinal));
                                if (hasPad)
                                {
                                    checkId = "A1a-LABEL-TOUCH-OWN-PADDED";
                                    kindDesc = "own edge label (padded)";
                                }
                                else
                                {
                                    checkId = "A1a-LABEL-TOUCH-OWN";
                                    kindDesc = "own edge label";
                                }
                            }
                            else
                            {
                                checkId = "A1b-LABEL-TOUCH-OTHER";
                                kindDesc = "another edge label";
                            }
                        }
                        else if (tb.Role == "group-title")
                        {
                            checkId = "A1d-GROUP-TITLE-TOUCH";
                            kindDesc = "group title text";
                        }
                        else if (tb.Role == "legend-text" || tb.Id.Contains("legend_", StringComparison.OrdinalIgnoreCase))
                        {
                            checkId = "A1e-LEGEND-TEXT-TOUCH";
                            kindDesc = "legend text";
                        }
                        else
                        {
                            checkId = "A1c-NODE-TEXT-TOUCH";
                            kindDesc = "node text";
                        }

                        findings.Add(new AuditFinding(
                            checkId,
                            $"Connector '{conn.From}->{conn.To}' collides with {kindDesc} bounding box '{tb.Id}' ({tb.Role}).",
                            new[] { $"{conn.From}->{conn.To}", tb.Id }));
                    }
                }
            }
        }

        // Check A2: Connector passes through interior of node that is not source or target
        foreach (var conn in connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                var p1 = conn.Points[i];
                var p2 = conn.Points[i + 1];

                foreach (var node in nodes)
                {
                    if (node.Id == conn.From || node.Id == conn.To) continue;

                    if (SegmentIntersectsBoxInterior(p1, p2, node, padding: 1.0))
                    {
                        findings.Add(new AuditFinding(
                            "A2-NODE-INTERIOR",
                            $"Connector '{conn.From}->{conn.To}' cuts through interior of node '{node.Id}'.",
                            new[] { $"{conn.From}->{conn.To}", node.Id }));
                    }
                }
            }
        }

        // Check A3: Connector runs collinear along a node border or group border for > 2px
        foreach (var conn in connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                var p1 = conn.Points[i];
                var p2 = conn.Points[i + 1];

                foreach (var border in nodes.Concat(groups))
                {
                    // If it's the connector's own endpoint touching at port, ignore point-touch, check collinear run
                    if (IsCollinearWithBorder(p1, p2, border, minOverlap: 2.5))
                    {
                        findings.Add(new AuditFinding(
                            "A3-COLLINEAR-BORDER",
                            $"Connector '{conn.From}->{conn.To}' runs collinear along border of '{border.Id}'.",
                            new[] { $"{conn.From}->{conn.To}", border.Id }));
                    }
                }
            }
        }

        // Check A4: Two connectors share an overlapping collinear segment longer than 2px
        var allSegments = new List<(string ConnId, (double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var conn in connectors)
        {
            for (int i = 0; i < conn.Points.Count - 1; i++)
            {
                allSegments.Add(($"{conn.From}->{conn.To}", conn.Points[i], conn.Points[i + 1]));
            }
        }

        for (int i = 0; i < allSegments.Count; i++)
        {
            for (int j = i + 1; j < allSegments.Count; j++)
            {
                var s1 = allSegments[i];
                var s2 = allSegments[j];
                if (s1.ConnId == s2.ConnId) continue;

                if (SegmentsOverlapCollinear(s1.P1, s1.P2, s2.P1, s2.P2, minOverlap: 2.5))
                {
                    findings.Add(new AuditFinding(
                        "A4-SHARED-TRACK",
                        $"Connectors '{s1.ConnId}' and '{s2.ConnId}' share overlapping collinear track.",
                        new[] { s1.ConnId, s2.ConnId }));
                }
            }
        }

        // Check A6: Text bounding box not fully inside its owning shape (nodes)
        foreach (var tb in textBoxes.Where(t => t.Role == "node-text"))
        {
            var parts = tb.Id.Split(':');
            var nodeId = parts[0].Replace("shape_", "", StringComparison.Ordinal);
            var parentNode = nodes.FirstOrDefault(n => n.Id == nodeId);

            if (parentNode != null)
            {
                if (tb.X < parentNode.X - 1.0 || tb.Right > parentNode.Right + 1.0 ||
                    tb.Y < parentNode.Y - 1.0 || tb.Bottom > parentNode.Bottom + 1.0)
                {
                    findings.Add(new AuditFinding(
                        "A6-TEXT-OVERFLOW",
                        $"Text '{tb.Id}' overflows node '{nodeId}' boundaries.",
                        new[] { nodeId, tb.Id }));
                }
            }
        }

        // Check A7 & A7s: Detour ratio and Self-loop bounds
        double maxDetour = 1.0;
        foreach (var conn in connectors)
        {
            bool isSelfLoop = !string.IsNullOrEmpty(conn.From) && conn.From == conn.To;

            if (isSelfLoop)
            {
                // Check A7s: Self-loop must be attached at both ends, orthogonal, and stay within 60 px of node border
                var node = nodes.FirstOrDefault(n => n.Id == conn.From);
                if (node != null)
                {
                    double allowedLeft = node.X - 60.0;
                    double allowedRight = node.Right + 60.0;
                    double allowedTop = node.Y - 60.0;
                    double allowedBottom = node.Bottom + 60.0;

                    foreach (var pt in conn.Points)
                    {
                        if (pt.X < allowedLeft || pt.X > allowedRight || pt.Y < allowedTop || pt.Y > allowedBottom)
                        {
                            findings.Add(new AuditFinding(
                                "A7s-SELF-LOOP-BOUNDS",
                                $"Self-loop '{conn.From}' point ({pt.X:F1},{pt.Y:F1}) exceeds 60px node bounding boundary.",
                                new[] { $"{conn.From}->{conn.To}" }));
                            break;
                        }
                    }
                }
                continue; // Self-loops are excluded from A7 detour ratio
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
            if (ratio > maxDetour) maxDetour = ratio;

            if (ratio > 3.0)
            {
                findings.Add(new AuditFinding(
                    "A7-DETOUR-RATIO",
                    $"Connector '{conn.From}->{conn.To}' has excessive detour ratio {ratio:F2} (> 3.0).",
                    new[] { $"{conn.From}->{conn.To}" }));
            }
        }

        bool isSuccess = !findings.Any(f => f.CheckId != "A1a-LABEL-TOUCH-OWN-PADDED" && f.CheckId != "CHK-12a-LABEL-TOUCH-OWN-PADDED");
        return new SvgAuditReport(isSuccess, findings, maxDetour, connectors.Count);
    }

    private static List<(double X, double Y)> ParsePathData(string d, CultureInfo inv)
    {
        var pts = new List<(double X, double Y)>();
        var matches = Regex.Matches(d, @"([ML])\s*([0-9\.\-]+)\s+([0-9\.\-]+)", RegexOptions.IgnoreCase);
        foreach (Match m in matches)
        {
            if (double.TryParse(m.Groups[2].Value, NumberStyles.Float, inv, out double x) &&
                double.TryParse(m.Groups[3].Value, NumberStyles.Float, inv, out double y))
            {
                pts.Add((x, y));
            }
        }
        return pts;
    }

    private static bool SegmentIntersectsBoxInterior((double X, double Y) p1, (double X, double Y) p2, Box b, double padding)
    {
        double minX = b.X + padding;
        double maxX = b.Right - padding;
        double minY = b.Y + padding;
        double maxY = b.Bottom - padding;

        if (minX >= maxX || minY >= maxY) return false;

        double sMinX = Math.Min(p1.X, p2.X);
        double sMaxX = Math.Max(p1.X, p2.X);
        double sMinY = Math.Min(p1.Y, p2.Y);
        double sMaxY = Math.Max(p1.Y, p2.Y);

        if (sMaxX <= minX || sMinX >= maxX || sMaxY <= minY || sMinY >= maxY)
            return false;

        if (Math.Abs(p1.X - p2.X) < 0.5) // Vertical
        {
            return p1.X > minX && p1.X < maxX && sMinY < maxY && sMaxY > minY;
        }
        if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal
        {
            return p1.Y > minY && p1.Y < maxY && sMinX < maxX && sMaxX > minX;
        }

        return false;
    }

    private static bool IsCollinearWithBorder((double X, double Y) p1, (double X, double Y) p2, Box b, double minOverlap)
    {
        bool isVert = Math.Abs(p1.X - p2.X) < 0.5;
        bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.5;
        if (!isVert && !isHoriz) return false;

        if (isVert)
        {
            bool onLeft = Math.Abs(p1.X - b.X) < 1.0;
            bool onRight = Math.Abs(p1.X - b.Right) < 1.0;
            if (onLeft || onRight)
            {
                double sMin = Math.Min(p1.Y, p2.Y);
                double sMax = Math.Max(p1.Y, p2.Y);
                double overlap = Math.Min(sMax, b.Bottom) - Math.Max(sMin, b.Y);
                return overlap >= minOverlap;
            }
        }
        else // Horizontal
        {
            bool onTop = Math.Abs(p1.Y - b.Y) < 1.0;
            bool onBottom = Math.Abs(p1.Y - b.Bottom) < 1.0;
            if (onTop || onBottom)
            {
                double sMin = Math.Min(p1.X, p2.X);
                double sMax = Math.Max(p1.X, p2.X);
                double overlap = Math.Min(sMax, b.Right) - Math.Max(sMin, b.X);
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
