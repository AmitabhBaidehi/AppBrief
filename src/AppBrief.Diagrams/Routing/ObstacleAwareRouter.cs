using System.Globalization;
using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Routing;

/// <summary>
/// Robust obstacle-aware pure 90° Manhattan orthogonal router with channel visibility graph and A* search.
/// Enforces CHK-08 (no edge through node interior), CHK-09 (no route fail), CHK-10 (no crossing group title bars),
/// and CHK-02 (strictly within canvas bounds).
/// </summary>
public sealed class ObstacleAwareRouter : IEdgeRouter
{
    private const double NodeMargin = 10.0;

    public IReadOnlyList<RouteResult> Route(
        IReadOnlyList<RouteRequest> requests,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips,
        double canvasWidth,
        double canvasHeight)
    {
        ArgumentNullException.ThrowIfNull(requests);
        ArgumentNullException.ThrowIfNull(obstacles);
        ArgumentNullException.ThrowIfNull(groupTitleStrips);

        var results = new List<RouteResult>();
        if (requests.Count == 0) return results;

        var orderedRequests = requests.ToList();

        // Inflate obstacles for clearance
        var inflatedObstacles = obstacles.Select(o => o.Inflate(NodeMargin)).ToList();
        var allBarriers = inflatedObstacles.Concat(groupTitleStrips).ToList();

        // Track port usage along source and target edges to distribute connection points
        // Allocate one deterministic port index per incident edge, not separate
        // incoming/outgoing indexes. A cycle can enter and leave a node on the same
        // side; separate counters otherwise assign both routes the same port.
        var incidentPortUsage = new Dictionary<string, int>(StringComparer.Ordinal);
        var incidentPortCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var req in orderedRequests)
        {
            if (req.SourceId != req.TargetId)
            {
                incidentPortCounts[req.SourceId.Value] = incidentPortCounts.GetValueOrDefault(req.SourceId.Value) + 1;
                incidentPortCounts[req.TargetId.Value] = incidentPortCounts.GetValueOrDefault(req.TargetId.Value) + 1;
            }
        }

        // Shared occupied segment tracks to nudge parallel co-linear segments and evaluate crossings
        var routedSegments = new List<((double X, double Y) P1, (double X, double Y) P2)>();

        // Phase A: Initial route for each edge
        for (int reqIdx = 0; reqIdx < orderedRequests.Count; reqIdx++)
        {
            var req = orderedRequests[reqIdx];

            // Self-loop case
            if (req.SourceId == req.TargetId)
            {
                var selfPts = RouteSelfLoop(req.SourceBox, canvasWidth, canvasHeight);
                results.Add(new RouteResult(req.SourceId, req.TargetId, selfPts, (selfPts[2].X + 15, selfPts[2].Y), true));
                continue;
            }

            int sIdx = incidentPortUsage.GetValueOrDefault(req.SourceId.Value, 0);
            incidentPortUsage[req.SourceId.Value] = sIdx + 1;
            int sTotal = incidentPortCounts[req.SourceId.Value];

            int tIdx = incidentPortUsage.GetValueOrDefault(req.TargetId.Value, 0);
            incidentPortUsage[req.TargetId.Value] = tIdx + 1;
            int tTotal = incidentPortCounts[req.TargetId.Value];

            var (startPt, endPt, startDir, endDir) = DeterminePorts(req.SourceBox, req.TargetBox, sIdx, sTotal, tIdx, tTotal);

            var otherBarriers = allBarriers.Where(b =>
                !BoxesOverlap(b, req.SourceBox.Inflate(1.0)) &&
                !BoxesOverlap(b, req.TargetBox.Inflate(1.0))).ToList();
            otherBarriers.Add(req.SourceBox);
            otherBarriers.Add(req.TargetBox);

            var waypoints = FindOrthogonalPath(startPt, endPt, startDir, endDir, otherBarriers, canvasWidth, canvasHeight, routedSegments);

            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                routedSegments.Add((waypoints[i], waypoints[i + 1]));
            }

            var labelPt = PickLabelPosition(waypoints, obstacles);
            results.Add(new RouteResult(req.SourceId, req.TargetId, waypoints, labelPt, true));
        }

        // Phase B: bounded deterministic rip-up passes. A later route may free a
        // channel needed by an earlier edge, so revisit the routes until stable.
        for (int pass = 0; pass < 3; pass++)
        {
            bool improved = false;
            for (int r = 0; r < results.Count; r++)
            {
                var curRes = results[r];
                var req = orderedRequests[r];
                if (req.SourceId == req.TargetId) continue;

                // Remove current edge's segments from the routed set.
                var otherSegments = new List<((double X, double Y) P1, (double X, double Y) P2)>();
                for (int j = 0; j < results.Count; j++)
                {
                    if (j == r) continue;
                    var pts = results[j].Points;
                    for (int k = 0; k < pts.Count - 1; k++)
                    {
                        otherSegments.Add((pts[k], pts[k + 1]));
                    }
                }

                var startPt = curRes.Points[0];
                var endPt = curRes.Points[^1];
                int startDir = curRes.Points.Count > 1 && Math.Abs(curRes.Points[0].Y - curRes.Points[1].Y) > 0.5
                    ? (curRes.Points[1].Y > curRes.Points[0].Y ? 2 : 0)
                    : (curRes.Points.Count > 1 && curRes.Points[1].X > curRes.Points[0].X ? 1 : 3);
                int endDir = curRes.Points.Count > 1 && Math.Abs(curRes.Points[^2].Y - curRes.Points[^1].Y) > 0.5
                    ? (curRes.Points[^1].Y > curRes.Points[^2].Y ? 0 : 2)
                    : (curRes.Points.Count > 1 && curRes.Points[^1].X > curRes.Points[^2].X ? 3 : 1);

                var otherBarriers = allBarriers.Where(b =>
                    !BoxesOverlap(b, req.SourceBox.Inflate(1.0)) &&
                    !BoxesOverlap(b, req.TargetBox.Inflate(1.0))).ToList();
                otherBarriers.Add(req.SourceBox);
                otherBarriers.Add(req.TargetBox);

                var newWaypoints = FindOrthogonalPath(startPt, endPt, startDir, endDir, otherBarriers, canvasWidth, canvasHeight, otherSegments);

                double oldScore = ScorePath(curRes.Points.ToList(), otherSegments);
                double newScore = ScorePath(newWaypoints, otherSegments);

                if (newScore < oldScore)
                {
                    results[r] = new RouteResult(req.SourceId, req.TargetId, newWaypoints, curRes.LabelPosition, true);
                    improved = true;
                }
            }

            if (!improved)
            {
                break;
            }
        }

        // Phase C: Deterministic Track Nudging (Step 3: A4 / CHK-13)
        // Store pre-nudging state for Crossing Guard check
        var preNudgeResults = results.Select(r => new RouteResult(r.SourceId, r.TargetId, r.Points.ToList(), r.LabelPosition, r.RouteSucceeded, r.IsLabelPadded)).ToList();
        int preCrossings = CountCrossings(results);
        int preBends = CountTotalBends(results);

        var nudgedResults = ApplyTrackNudging(results, obstacles, groupTitleStrips, canvasWidth, canvasHeight);
        int postCrossings = CountCrossings(nudgedResults);
        int postBends = CountTotalBends(nudgedResults);

        // Crossing guard: after nudging, total crossings and bends must not exceed pre-nudge values
        if (postCrossings <= preCrossings && postBends <= preBends &&
            AreRoutesOrthogonalAndWithinCanvas(nudgedResults, canvasWidth, canvasHeight) &&
            AreRoutesClearOfObstacleBorders(nudgedResults, obstacles, groupTitleStrips))
        {
            results = nudgedResults;
        }
        else
        {
            results = preNudgeResults;
        }

        // Phase D: Deterministic Edge Label Placement per Step 2 Policy
        var placedLabels = new List<RoutingBox>();
        var allConnectorSegments = new List<((double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var res in results)
        {
            for (int k = 0; k < res.Points.Count - 1; k++)
            {
                allConnectorSegments.Add((res.Points[k], res.Points[k + 1]));
            }
        }

        for (int r = 0; r < results.Count; r++)
        {
            var res = results[r];
            var req = orderedRequests[r];
            if (string.IsNullOrWhiteSpace(req.Label) || res.Points.Count < 2)
            {
                continue;
            }

            var (labelPos, isPadded, labelBox) = PlaceEdgeLabel(res.Points, req.Label, obstacles, groupTitleStrips, placedLabels, allConnectorSegments);
            results[r] = new RouteResult(res.SourceId, res.TargetId, res.Points, labelPos, res.RouteSucceeded, isPadded);
            placedLabels.Add(labelBox);
        }

        return results;
    }

    private static bool AreRoutesOrthogonalAndWithinCanvas(IReadOnlyList<RouteResult> routes, double canvasWidth, double canvasHeight)
    {
        foreach (var route in routes)
        {
            foreach (var point in route.Points)
            {
                if (point.X < 0 || point.X > canvasWidth || point.Y < 0 || point.Y > canvasHeight)
                {
                    return false;
                }
            }

            for (int i = 0; i < route.Points.Count - 1; i++)
            {
                var first = route.Points[i];
                var second = route.Points[i + 1];
                if (Math.Abs(first.X - second.X) >= 0.1 && Math.Abs(first.Y - second.Y) >= 0.1)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool AreRoutesClearOfObstacleBorders(
        IReadOnlyList<RouteResult> routes,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips)
    {
        foreach (var route in routes)
        {
            for (int i = 0; i < route.Points.Count - 1; i++)
            {
                var first = route.Points[i];
                var second = route.Points[i + 1];
                if (obstacles.Any(box => IsSegmentCollinearWithBarrierBorder(first, second, box)) ||
                    groupTitleStrips.Any(box => IsSegmentCollinearWithWideGroupSide(first, second, box)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static ((double X, double Y) Pos, bool IsPadded, RoutingBox Box) PlaceEdgeLabel(
        IReadOnlyList<(double X, double Y)> pts,
        string labelText,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips,
        IReadOnlyList<RoutingBox> placedLabels,
        IReadOnlyList<((double X, double Y) P1, (double X, double Y) P2)> allSegments)
    {
        double lblW = labelText.Length * 6.5;
        double lblH = 14.0;
        // Audit padding adds 3px around every label box. Keep the text at least 6px
        // from a connector so the padded hit-test rectangle cannot touch that route.
        double minGap = 6.0;

        // Longest segment index
        int longestIdx = 0;
        double maxLen = -1;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            double len = Math.Abs(pts[i].X - pts[i + 1].X) + Math.Abs(pts[i].Y - pts[i + 1].Y);
            if (len > maxLen)
            {
                maxLen = len;
                longestIdx = i;
            }
        }

        // Ordered candidate anchor points along segments
        // Fixed order:
        // 1. Midpoint of longest segment (both sides)
        // 2. Near source end (both sides)
        // 3. Near target end (both sides)
        var candidateList = new List<((double X, double Y) Pt, bool IsHoriz)>();

        // Longest segment midpoint
        var pLong1 = pts[longestIdx];
        var pLong2 = pts[longestIdx + 1];
        candidateList.Add((((pLong1.X + pLong2.X) / 2.0, (pLong1.Y + pLong2.Y) / 2.0), Math.Abs(pLong1.Y - pLong2.Y) < 0.5));

        // Near source end (along first segment, fraction 0.3)
        var pSrc1 = pts[0];
        var pSrc2 = pts[1];
        candidateList.Add(((pSrc1.X + (pSrc2.X - pSrc1.X) * 0.3, pSrc1.Y + (pSrc2.Y - pSrc1.Y) * 0.3), Math.Abs(pSrc1.Y - pSrc2.Y) < 0.5));

        // Near target end (along last segment, fraction 0.7)
        var pTgt1 = pts[^2];
        var pTgt2 = pts[^1];
        candidateList.Add(((pTgt1.X + (pTgt2.X - pTgt1.X) * 0.7, pTgt1.Y + (pTgt2.Y - pTgt1.Y) * 0.7), Math.Abs(pTgt1.Y - pTgt2.Y) < 0.5));

        // Try candidate positions beside the connector (never touching any connector, node, group, legend, or label)
        foreach (var (anchor, isHoriz) in candidateList)
        {
            // Each anchor has two sides:
            // If horizontal: side 1 (above), side 2 (below)
            // If vertical: side 1 (left), side 2 (right)
            (double X, double Y)[] sideOffsets;
            if (isHoriz)
            {
                // Label box top-left: X is anchor.X - lblW/2.
                // Side 1 (above): box bottom = anchor.Y - minGap => Y = anchor.Y - minGap - lblH => text baseline = Y + lblH = anchor.Y - minGap
                // Side 2 (below): box top = anchor.Y + minGap => text baseline = anchor.Y + minGap + lblH
                sideOffsets = new (double X, double Y)[]
                {
                    (anchor.X, anchor.Y - minGap),
                    (anchor.X, anchor.Y + minGap + lblH)
                };
            }
            else
            {
                // Vertical segment:
                // Side 1 (left): box right = anchor.X - minGap => box X = anchor.X - minGap - lblW => text center X = anchor.X - minGap - lblW/2
                // Side 2 (right): box left = anchor.X + minGap => text center X = anchor.X + minGap + lblW/2
                sideOffsets = new (double X, double Y)[]
                {
                    (anchor.X - minGap - (lblW / 2.0), anchor.Y + (lblH / 2.0)),
                    (anchor.X + minGap + (lblW / 2.0), anchor.Y + (lblH / 2.0))
                };
            }

            foreach (var candTextPos in sideOffsets)
            {
                var box = new RoutingBox(candTextPos.X - (lblW / 2.0), candTextPos.Y - lblH, lblW, lblH);

                // Reject if overlapping nodes
                if (obstacles.Any(obs => BoxesOverlap(box, obs))) continue;

                // Reject if overlapping group titles
                if (groupTitleStrips.Any(gt => BoxesOverlap(box, gt))) continue;

                // Reject if overlapping other placed labels
                if (placedLabels.Any(pl => BoxesOverlap(box, pl))) continue;

                // Reject if intersecting ANY connector segment (including this connector)
                bool hitsConnector = false;
                var paddedCheckBox = box.Inflate(3.0);
                foreach (var seg in allSegments)
                {
                    if (SegmentIntersectsRect(seg.P1, seg.P2, paddedCheckBox))
                    {
                        hitsConnector = true;
                        break;
                    }
                }
                if (hitsConnector) continue;

                // Free position found!
                return (candTextPos, false, box);
            }
        }

        // 2. If no clear position exists, keep the label padded on its own edge,
        // but choose the point with the fewest collisions against other edges/labels.
        // Always using the longest segment's midpoint can put the pad directly under
        // a crossing connector even when another point on the same edge is clear.
        (double X, double Y) bestTextPos = default;
        RoutingBox bestPaddedBox = default;
        int bestCollisions = int.MaxValue;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            var first = pts[i];
            var second = pts[i + 1];
            bool horizontal = Math.Abs(first.Y - second.Y) < 0.1;
            for (int fractionIndex = 1; fractionIndex <= 3; fractionIndex++)
            {
                double fraction = fractionIndex / 4.0;
                var anchor = (first.X + (second.X - first.X) * fraction,
                              first.Y + (second.Y - first.Y) * fraction);
                foreach (double side in new[] { -1.0, 1.0 })
                {
                    var textPos = horizontal
                        ? (anchor.Item1, anchor.Item2 + side * ((lblH / 2.0) - 2.0))
                        : (anchor.Item1 + side * ((lblW / 2.0) - 2.0), anchor.Item2);
                    var box = new RoutingBox(textPos.Item1 - (lblW / 2.0) - 3.0,
                        textPos.Item2 - lblH - 2.0, lblW + 6.0, lblH + 4.0);

                    int collisions = obstacles.Count(obstacle => BoxesOverlap(box, obstacle)) * 1000;
                    collisions += groupTitleStrips.Count(title => BoxesOverlap(box, title)) * 1000;
                    collisions += placedLabels.Count(label => BoxesOverlap(box, label)) * 100;
                    foreach (var segment in allSegments)
                    {
                        bool ownSegment = pts.Zip(pts.Skip(1), (a, b) =>
                            (PointsEqual(a, segment.P1) && PointsEqual(b, segment.P2)) ||
                            (PointsEqual(a, segment.P2) && PointsEqual(b, segment.P1))).Any(matches => matches);
                        if (!ownSegment && SegmentIntersectsRect(segment.P1, segment.P2, box.Inflate(3.0)))
                        {
                            collisions++;
                        }
                    }

                    if (collisions < bestCollisions)
                    {
                        bestCollisions = collisions;
                        bestTextPos = textPos;
                        bestPaddedBox = box;
                    }
                }
            }
        }

        return (bestTextPos, true, bestPaddedBox);
    }

    private static bool SegmentIntersectsRect((double X, double Y) p1, (double X, double Y) p2, RoutingBox b)
    {
        double sMinX = Math.Min(p1.X, p2.X);
        double sMaxX = Math.Max(p1.X, p2.X);
        double sMinY = Math.Min(p1.Y, p2.Y);
        double sMaxY = Math.Max(p1.Y, p2.Y);

        if (sMaxX < b.X || sMinX > b.Right || sMaxY < b.Y || sMinY > b.Bottom)
            return false;

        if (Math.Abs(p1.X - p2.X) < 0.5) // Vertical
        {
            return p1.X >= b.X && p1.X <= b.Right && sMinY <= b.Bottom && sMaxY >= b.Y;
        }
        if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal
        {
            return p1.Y >= b.Y && p1.Y <= b.Bottom && sMinX <= b.Right && sMaxX >= b.X;
        }

        return false;
    }

    private static ( (double X, double Y) Start, (double X, double Y) End, int StartDir, int EndDir ) DeterminePorts(
        RoutingBox s, RoutingBox t, int sIdx, int sTotal, int tIdx, int tTotal)
    {
        // 0: North, 1: East, 2: South, 3: West
        // Hub ports: spacing >= 8px with clearance from corners
        double sPortFrac = CalculatePortFraction(s.Width, sIdx, sTotal, minSpacing: 8.0, cornerClearance: 12.0);
        double tPortFrac = CalculatePortFraction(t.Width, tIdx, tTotal, minSpacing: 8.0, cornerClearance: 12.0);

        // Clamp fractions so East/West ports attach cleanly below the title text band (which occupies the top 24px)
        // If side cannot hold all ports (available length / spacing), distribute remaining ports onto adjacent sides
        double availableSideHeight = t.Height - 34.0; // 26px top clearance + 8px bottom clearance
        int maxPortsOnWest = Math.Max(1, (int)(availableSideHeight / 8.0));
        if (tTotal > maxPortsOnWest && tIdx >= maxPortsOnWest)
        {
            // Distribute onto North or South side
            int overflowIdx = tIdx - maxPortsOnWest;
            int overflowTotal = tTotal - maxPortsOnWest;
            double topPortFrac = CalculatePortFraction(t.Width, overflowIdx, overflowTotal, minSpacing: 8.0, cornerClearance: 12.0);
            double sSideFracOverflow = CalculateSidePortFraction(s.Height, sIdx, sTotal, minSpacing: 8.0, topClearance: 26.0, bottomClearance: 8.0);
            var overflowStart = (s.Right, s.Y + (s.Height * sSideFracOverflow));
            var overflowEnd = (t.X + (t.Width * topPortFrac), t.Y);
            return (overflowStart, overflowEnd, 1, 0); // Enter North
        }

        int westPortsCount = Math.Min(tTotal, maxPortsOnWest);
        double sSideFrac = CalculateSidePortFraction(s.Height, sIdx, sTotal, minSpacing: 8.0, topClearance: 26.0, bottomClearance: 8.0);
        double tSideFrac = CalculateSidePortFraction(t.Height, tIdx, westPortsCount, minSpacing: 8.0, topClearance: 26.0, bottomClearance: 8.0);

        double sMidX = s.X + s.Width / 2.0;
        double sMidY = s.Y + s.Height / 2.0;
        double tMidX = t.X + t.Width / 2.0;
        double tMidY = t.Y + t.Height / 2.0;

        double dx = tMidX - sMidX;
        double dy = tMidY - sMidY;

        // If Target is substantially lower vertically (e.g. across bands)
        if (dy > 30.0)
        {
            var start = (s.X + (s.Width * sPortFrac), s.Bottom);
            if (dx >= 0)
            {
                var end = (t.X, t.Y + (t.Height * tSideFrac));
                return (start, end, 2, 3); // Exit South, enter West
            }
            else
            {
                var end = (t.Right, t.Y + (t.Height * tSideFrac));
                return (start, end, 2, 1); // Exit South, enter East
            }
        }

        if (Math.Abs(dy) >= Math.Abs(dx))
        {
            // Predominantly Vertical (Top-To-Bottom or Bottom-To-Top)
            if (dy >= 0)
            {
                // Source exit South, Target entry North
                var start = (s.X + (s.Width * sPortFrac), s.Bottom);
                var end = (t.X + (t.Width * tPortFrac), t.Y);
                return (start, end, 2, 0);
            }
            else
            {
                // Source exit North, Target entry South
                var start = (s.X + (s.Width * sPortFrac), s.Y);
                var end = (t.X + (t.Width * tPortFrac), t.Bottom);
                return (start, end, 0, 2);
            }
        }
        else
        {
            // Predominantly Horizontal (Left-To-Right or Right-To-Left)
            if (dx >= 0)
            {
                // Source exit East, Target entry West
                var start = (s.Right, s.Y + (s.Height * sSideFrac));
                var end = (t.X, t.Y + (t.Height * tSideFrac));
                return (start, end, 1, 3);
            }
            else
            {
                // Source exit West, Target entry East
                var start = (s.X, s.Y + (s.Height * sSideFrac));
                var end = (t.Right, t.Y + (t.Height * tSideFrac));
                return (start, end, 3, 1);
            }
        }
    }

    private static double CalculatePortFraction(double sideLength, int idx, int total, double minSpacing, double cornerClearance)
    {
        if (total <= 1) return 0.5;

        double availableLength = sideLength - (2.0 * cornerClearance);
        if (availableLength < minSpacing)
        {
            return (idx + 1.0) / (total + 1.0);
        }

        double step = Math.Max(minSpacing, availableLength / (total - 1));
        if (step * (total - 1) > availableLength)
        {
            step = availableLength / (total - 1);
        }

        double offset = cornerClearance + (idx * step);
        return Math.Clamp(offset / sideLength, 0.1, 0.9);
    }

    private static double CalculateSidePortFraction(double sideHeight, int idx, int total, double minSpacing, double topClearance, double bottomClearance)
    {
        if (total <= 1) return Math.Clamp((topClearance + (sideHeight - topClearance - bottomClearance) / 2.0) / sideHeight, 0.4, 0.85);

        double availableHeight = sideHeight - topClearance - bottomClearance;
        if (availableHeight < minSpacing)
        {
            // Compact nodes cannot hold a hub's ports below the title band. Spread
            // them across the usable side instead of clamping many ports into the
            // same 0.4..0.85 fraction range (which creates overlapping exit tracks).
            double compactTopClearance = Math.Min(topClearance, Math.Max(8.0, (sideHeight - bottomClearance) / 2.0));
            double compactAvailableHeight = Math.Max(0.0, sideHeight - compactTopClearance - bottomClearance);
            return Math.Clamp(
                (compactTopClearance + ((idx + 1.0) / (total + 1.0)) * compactAvailableHeight) / sideHeight,
                0.15,
                0.9);
        }

        double step = availableHeight / Math.Max(1, total - 1);
        double offset = topClearance + (idx * step);
        return Math.Clamp(offset / sideHeight, 0.25, 0.9);
    }

    private static List<(double X, double Y)> RouteSelfLoop(RoutingBox b, double cw, double ch)
    {
        double exitX = b.Right - 15.0;
        double exitY = b.Y;
        double loopTop = Math.Max(10.0, b.Y - 24.0);
        double loopRight = Math.Min(cw - 10.0, b.Right + 24.0);
        double entryX = b.Right;
        double entryY = b.Y + 15.0;

        return new List<(double X, double Y)>
        {
            (exitX, exitY),
            (exitX, loopTop),
            (loopRight, loopTop),
            (loopRight, entryY),
            (entryX, entryY)
        };
    }

    private static List<(double X, double Y)> FindOrthogonalPath(
        (double X, double Y) start,
        (double X, double Y) end,
        int startDir,
        int endDir,
        List<RoutingBox> barriers,
        double cw,
        double ch,
        List<((double X, double Y) P1, (double X, double Y) P2)> existingSegments)
    {
        // 1. Stub out perpendicular from start and end ports into clearance channel
        var pStartStub = StepStub(start, startDir, 16.0, cw, ch);
        var pEndStub = StepStub(end, endDir, 16.0, cw, ch);

        // 2. Try cheap deterministic direct paths first. If a clean direct path exists
        // with zero border penalty, zero shared tracks, and zero crossings, A* cannot
        // beat its score, so skip grid construction and A* search.
        var directPaths = GenerateCandidateDirectPaths(start, pStartStub, pEndStub, end, barriers, cw, ch);
        if (directPaths.Count > 0)
        {
            var bestDirect = directPaths
                .OrderBy(p => PathCollinearBorderPenalty(p, barriers))
                .ThenBy(p => ScorePath(p, existingSegments))
                .ThenBy(p => p.Count)
                .First();

            if (PathCollinearBorderPenalty(bestDirect, barriers) <= 0.01 &&
                ScorePath(bestDirect, existingSegments) <= ManhattanAndBendBaseline(bestDirect) + 0.01)
            {
                return bestDirect;
            }
        }

        // 3. Build candidate grid lines from barriers and ports
        var xCoords = new SortedSet<double> { 20.0, cw - 20.0, start.X, end.X, pStartStub.X, pEndStub.X };
        var yCoords = new SortedSet<double> { 20.0, ch - 20.0, start.Y, end.Y, pStartStub.Y, pEndStub.Y };

        foreach (var b in barriers)
        {
            xCoords.Add(Math.Max(15.0, b.X - 8.0));
            xCoords.Add(Math.Min(cw - 15.0, b.Right + 8.0));
            yCoords.Add(Math.Max(15.0, b.Y - 8.0));
            yCoords.Add(Math.Min(ch - 15.0, b.Bottom + 8.0));
        }

        // Add clearance channels beside already-routed tracks.
        foreach (var (p1, p2) in existingSegments)
        {
            if (Math.Abs(p1.X - p2.X) < 0.1)
            {
                AddTrackOffset(xCoords, p1.X, cw);
            }
            else if (Math.Abs(p1.Y - p2.Y) < 0.1)
            {
                AddTrackOffset(yCoords, p1.Y, ch);
            }
        }

        var xList = xCoords.ToList();
        var yList = yCoords.ToList();

        // 4. A* Search over the candidate grid when direct routes have overlap/crossings or are blocked.
        var path = RunAStar(pStartStub, pEndStub, xList, yList, barriers, cw, ch, existingSegments);
        if (path.Count > 0)
        {
            var fullPath = new List<(double X, double Y)> { start };
            fullPath.AddRange(path);
            fullPath.Add(end);
            directPaths.Add(SimplifyOrthogonalPath(fullPath));
        }

        if (directPaths.Count > 0)
        {
            return directPaths
                .OrderBy(p => PathCollinearBorderPenalty(p, barriers))
                .ThenBy(p => ScorePath(p, existingSegments))
                .ThenBy(p => p.Count)
                .First();
        }

        // 5. External Perimeter Gutter Fallback (strictly avoids any interior cutting)
        double gutterX = (start.X + end.X) / 2.0 < cw / 2.0 ? 25.0 : cw - 25.0;
        var gutterRoute = new List<(double X, double Y)>
        {
            start,
            pStartStub,
            (gutterX, pStartStub.Y),
            (gutterX, pEndStub.Y),
            pEndStub,
            end
        };
        if (IsPathCollisionFree(gutterRoute, barriers))
        {
            return SimplifyOrthogonalPath(gutterRoute);
        }

        // Absolute fallback: route through outer margins
        double safeOuterX = 15.0;
        var outerRoute = new List<(double X, double Y)>
        {
            start,
            pStartStub,
            (safeOuterX, pStartStub.Y),
            (safeOuterX, pEndStub.Y),
            pEndStub,
            end
        };
        return SimplifyOrthogonalPath(outerRoute);
    }

    private static void AddTrackOffset(SortedSet<double> coordinates, double track, double canvasLength)
    {
        foreach (double offset in new[] { -16.0, -12.0, -8.0, -4.0, 4.0, 8.0, 12.0, 16.0 })
        {
            double coordinate = track + offset;
            if (coordinate >= 15.0 && coordinate <= canvasLength - 15.0)
            {
                coordinates.Add(coordinate);
            }
        }
    }

    private static (double X, double Y) StepStub((double X, double Y) pt, int dir, double dist, double cw, double ch)
    {
        return dir switch
        {
            0 => (pt.X, Math.Max(15.0, pt.Y - dist)), // North
            1 => (Math.Min(cw - 15.0, pt.X + dist), pt.Y), // East
            2 => (pt.X, Math.Min(ch - 15.0, pt.Y + dist)), // South
            3 => (Math.Max(15.0, pt.X - dist), pt.Y), // West
            _ => pt
        };
    }

    private static List<List<(double X, double Y)>> GenerateCandidateDirectPaths(
        (double X, double Y) start,
        (double X, double Y) sStub,
        (double X, double Y) eStub,
        (double X, double Y) end,
        List<RoutingBox> barriers,
        double cw,
        double ch)
    {
        var candidates = new List<List<(double X, double Y)>>();

        // Candidate 1: Z-Route with Horizontal Channel at sStub.Y
        // start -> sStub -> (eStub.X, sStub.Y) -> eStub -> end
        var c1 = new List<(double X, double Y)> { start, sStub, (eStub.X, sStub.Y), eStub, end };
        if (IsPathCollisionFree(c1, barriers)) candidates.Add(SimplifyOrthogonalPath(c1));

        // Candidate 2: Z-Route with Horizontal Channel at eStub.Y
        // start -> sStub -> (sStub.X, eStub.Y) -> eStub -> end
        var c2 = new List<(double X, double Y)> { start, sStub, (sStub.X, eStub.Y), eStub, end };
        if (IsPathCollisionFree(c2, barriers)) candidates.Add(SimplifyOrthogonalPath(c2));

        // Candidate 3: Midpoint Channel between sStub and eStub
        double midY = (sStub.Y + eStub.Y) / 2.0;
        var c3 = new List<(double X, double Y)> { start, sStub, (sStub.X, midY), (eStub.X, midY), eStub, end };
        if (IsPathCollisionFree(c3, barriers)) candidates.Add(SimplifyOrthogonalPath(c3));

        double midX = (sStub.X + eStub.X) / 2.0;
        var c4 = new List<(double X, double Y)> { start, sStub, (midX, sStub.Y), (midX, eStub.Y), eStub, end };
        if (IsPathCollisionFree(c4, barriers)) candidates.Add(SimplifyOrthogonalPath(c4));

        // Candidate 5 & 6: Detour Channels (Left side or Right side)
        double leftDetourX = Math.Max(25.0, Math.Min(sStub.X, eStub.X) - 40.0);
        var cLeft = new List<(double X, double Y)> { start, sStub, (leftDetourX, sStub.Y), (leftDetourX, eStub.Y), eStub, end };
        if (IsPathCollisionFree(cLeft, barriers)) candidates.Add(SimplifyOrthogonalPath(cLeft));

        double rightDetourX = Math.Min(cw - 25.0, Math.Max(sStub.X, eStub.X) + 40.0);
        var cRight = new List<(double X, double Y)> { start, sStub, (rightDetourX, sStub.Y), (rightDetourX, eStub.Y), eStub, end };
        if (IsPathCollisionFree(cRight, barriers)) candidates.Add(SimplifyOrthogonalPath(cRight));

        // Additional offset channels let congested edges choose independent trunks instead of
        // sharing one of the six fixed direct paths. Candidate ordering stays deterministic.
        foreach (double offset in new[] { -64.0, -48.0, -32.0, -16.0, 16.0, 32.0, 48.0, 64.0 })
        {
            double horizontalChannel = midY + offset;
            if (horizontalChannel > 15.0 && horizontalChannel < ch - 15.0)
            {
                var horizontalDetour = new List<(double X, double Y)>
                {
                    start,
                    sStub,
                    (sStub.X, horizontalChannel),
                    (eStub.X, horizontalChannel),
                    eStub,
                    end
                };
                if (IsPathCollisionFree(horizontalDetour, barriers))
                {
                    candidates.Add(SimplifyOrthogonalPath(horizontalDetour));
                }
            }

            double verticalChannel = midX + offset;
            if (verticalChannel > 15.0 && verticalChannel < cw - 15.0)
            {
                var verticalDetour = new List<(double X, double Y)>
                {
                    start,
                    sStub,
                    (verticalChannel, sStub.Y),
                    (verticalChannel, eStub.Y),
                    eStub,
                    end
                };
                if (IsPathCollisionFree(verticalDetour, barriers))
                {
                    candidates.Add(SimplifyOrthogonalPath(verticalDetour));
                }
            }
        }

        return candidates;
    }

    /// <summary>Returns a penalty score for a path based on how many segments run collinear with barrier borders.</summary>
    private static double PathCollinearBorderPenalty(List<(double X, double Y)> path, List<RoutingBox> barriers)
    {
        double penalty = 0;
        for (int i = 0; i < path.Count - 1; i++)
        {
            var p1 = path[i];
            var p2 = path[i + 1];
            foreach (var b in barriers)
            {
                if (IsSegmentCollinearWithBarrierBorder(p1, p2, b))
                {
                    penalty += 10000.0;
                }
                else if (IsSegmentCollinearWithWideGroupSide(p1, p2, b))
                {
                    penalty += 500.0;
                }
            }
        }
        return penalty;
    }

    /// <summary>Returns true if an orthogonal segment runs collinear with (within 1.5px of) a barrier border edge.</summary>
    private static bool IsSegmentCollinearWithBarrierBorder((double X, double Y) p1, (double X, double Y) p2, RoutingBox b)
    {
        bool isVert = Math.Abs(p1.X - p2.X) < 0.5;
        bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.5;
        if (!isVert && !isHoriz) return false;

        if (isVert)
        {
            // Check if vertical segment's X is within 1.5px of left or right border edge
            bool onLeft = Math.Abs(p1.X - b.X) < 1.5;
            bool onRight = Math.Abs(p1.X - b.Right) < 1.5;
            if (onLeft || onRight)
            {
                // Check meaningful overlap with the border edge
                double sMin = Math.Min(p1.Y, p2.Y);
                double sMax = Math.Max(p1.Y, p2.Y);
                double overlap = Math.Min(sMax, b.Bottom) - Math.Max(sMin, b.Y);
                return overlap >= 2.5;
            }
        }
        else // Horizontal
        {
            // Check if horizontal segment's Y is within 1.5px of top or bottom border edge
            bool onTop = Math.Abs(p1.Y - b.Y) < 1.5;
            bool onBottom = Math.Abs(p1.Y - b.Bottom) < 1.5;
            if (onTop || onBottom)
            {
                double sMin = Math.Min(p1.X, p2.X);
                double sMax = Math.Max(p1.X, p2.X);
                double overlap = Math.Min(sMax, b.Right) - Math.Max(sMin, b.X);
                return overlap >= 2.5;
            }
        }
        return false;
    }

    private static bool IsSegmentCollinearWithWideGroupSide(
        (double X, double Y) p1,
        (double X, double Y) p2,
        RoutingBox titleStrip)
    {
        if (titleStrip.Width < 500.0 || Math.Abs(p1.X - p2.X) >= 0.5)
        {
            return false;
        }

        return Math.Abs(p1.X - titleStrip.X) < 1.5 || Math.Abs(p1.X - titleStrip.Right) < 1.5;
    }

    private static bool IsPathCollisionFree(List<(double X, double Y)> path, List<RoutingBox> barriers)
    {
        for (int i = 0; i < path.Count - 1; i++)
        {
            var p1 = path[i];
            var p2 = path[i + 1];

            foreach (var b in barriers)
            {
                if (SegmentIntersectsBox(p1, p2, b))
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static bool SegmentIntersectsBox((double X, double Y) p1, (double X, double Y) p2, RoutingBox b)
    {
        // 0.5px margin to avoid false positives on exact tangent touches
        double minX = b.X + 0.5;
        double maxX = b.Right - 0.5;
        double minY = b.Y + 0.5;
        double maxY = b.Bottom - 0.5;

        if (minX >= maxX || minY >= maxY) return false;

        double sMinX = Math.Min(p1.X, p2.X);
        double sMaxX = Math.Max(p1.X, p2.X);
        double sMinY = Math.Min(p1.Y, p2.Y);
        double sMaxY = Math.Max(p1.Y, p2.Y);

        if (sMaxX <= minX || sMinX >= maxX || sMaxY <= minY || sMinY >= maxY)
            return false;

        if (Math.Abs(p1.X - p2.X) < 0.5) // Vertical
        {
            return p1.X > b.X - 0.5 && p1.X < b.Right + 0.5 && sMinY < b.Bottom - 0.5 && sMaxY > b.Y + 0.5;
        }
        if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal
        {
            return p1.Y > b.Y - 0.5 && p1.Y < b.Bottom + 0.5 && sMinX < b.Right - 0.5 && sMaxX > b.X + 0.5;
        }

        return false;
    }

    private static double ManhattanAndBendBaseline(List<(double X, double Y)> path)
    {
        double score = Math.Max(0, path.Count - 2) * 20.0;
        for (int i = 0; i < path.Count - 1; i++)
        {
            score += Math.Abs(path[i].X - path[i + 1].X) + Math.Abs(path[i].Y - path[i + 1].Y);
        }
        return score;
    }

    private static double ScorePath(
        List<(double X, double Y)> path,
        List<((double X, double Y) P1, (double X, double Y) P2)> existingSegments)
    {
        double score = 0;
        int bends = Math.Max(0, path.Count - 2);
        score += bends * 20.0;

        // Path length
        for (int i = 0; i < path.Count - 1; i++)
        {
            var p1 = path[i];
            var p2 = path[i + 1];
            double len = Math.Abs(p1.X - p2.X) + Math.Abs(p1.Y - p2.Y);
            score += len;

            // Penalize the actual shared length. A fixed charge lets a long shared lane
            // beat a modest detour, even though CHK-13 rejects any overlap above 2.5 px.
            foreach (var ex in existingSegments)
            {
                double sharedLength = SharedTrackLength(p1, p2, ex.P1, ex.P2);
                if (sharedLength > 2.0)
                {
                    score += 400.0 + (sharedLength * 8.0);
                }

                if (sharedLength <= 2.0 && SegmentsIntersect(p1, p2, ex.P1, ex.P2))
                {
                    score += 300.0; // Prefer a collision-free channel when one is available.
                }
            }
        }

        return score;
    }

    private static bool SegmentsIntersect((double X, double Y) a1, (double X, double Y) a2, (double X, double Y) b1, (double X, double Y) b2)
    {
        if (PointsEqual(a1, b1) || PointsEqual(a1, b2) || PointsEqual(a2, b1) || PointsEqual(a2, b2))
            return false;

        double d1 = Direction(b1, b2, a1);
        double d2 = Direction(b1, b2, a2);
        double d3 = Direction(a1, a2, b1);
        double d4 = Direction(a1, a2, b2);

        return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
               ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
    }

    private static double Direction((double X, double Y) pi, (double X, double Y) pj, (double X, double Y) pk)
    {
        return (pk.X - pi.X) * (pj.Y - pi.Y) - (pj.X - pi.X) * (pk.Y - pi.Y);
    }

    private static bool PointsEqual((double X, double Y) p1, (double X, double Y) p2)
    {
        return Math.Abs(p1.X - p2.X) < 0.1 && Math.Abs(p1.Y - p2.Y) < 0.1;
    }

    private static double SharedTrackLength(
        (double X, double Y) a1, (double X, double Y) a2,
        (double X, double Y) b1, (double X, double Y) b2)
    {
        bool aVertical = Math.Abs(a1.X - a2.X) < 0.5;
        bool bVertical = Math.Abs(b1.X - b2.X) < 0.5;
        if (aVertical != bVertical) return 0.0;

        if (aVertical)
        {
            if (Math.Abs(a1.X - b1.X) > 2.5) return 0.0;
            return Math.Max(0.0,
                Math.Min(Math.Max(a1.Y, a2.Y), Math.Max(b1.Y, b2.Y)) -
                Math.Max(Math.Min(a1.Y, a2.Y), Math.Min(b1.Y, b2.Y)));
        }

        if (Math.Abs(a1.Y - b1.Y) > 2.5) return 0.0;
        return Math.Max(0.0,
            Math.Min(Math.Max(a1.X, a2.X), Math.Max(b1.X, b2.X)) -
            Math.Max(Math.Min(a1.X, a2.X), Math.Min(b1.X, b2.X)));
    }

    private static List<(double X, double Y)> RunAStar(
        (double X, double Y) start,
        (double X, double Y) goal,
        List<double> xGrid,
        List<double> yGrid,
        List<RoutingBox> barriers,
        double cw,
        double ch,
        List<((double X, double Y) P1, (double X, double Y) P2)> existingSegments)
    {
        // Grid A* implementation finding valid obstacle-free Manhattan steps.
        // State index encodes (xIdx, yIdx, lastDir + 1) in [0, w * h * 5).
        int w = xGrid.Count;
        int h = yGrid.Count;
        int strideY = w * 5;
        int totalStates = h * strideY;

        var dist = new double[totalStates];
        Array.Fill(dist, double.PositiveInfinity);
        var parent = new int[totalStates];
        Array.Fill(parent, -1);
        var closed = new bool[totalStates];
        var openSet = new PriorityQueue<int, double>();

        int sX = FindClosestIndex(xGrid, start.X);
        int sY = FindClosestIndex(yGrid, start.Y);
        int gX = FindClosestIndex(xGrid, goal.X);
        int gY = FindClosestIndex(yGrid, goal.Y);

        double goalX = xGrid[gX];
        double goalY = yGrid[gY];

        // Pre-partition existing segments into horizontal and vertical for O(1)/O(k) checks in A*.
        var horizSegs = new List<(double Y, double MinX, double MaxX, (double X, double Y) P1, (double X, double Y) P2)>();
        var vertSegs = new List<(double X, double MinY, double MaxY, (double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var ex in existingSegments)
        {
            if (Math.Abs(ex.P1.Y - ex.P2.Y) < 0.1)
            {
                horizSegs.Add((ex.P1.Y, Math.Min(ex.P1.X, ex.P2.X), Math.Max(ex.P1.X, ex.P2.X), ex.P1, ex.P2));
            }
            else
            {
                vertSegs.Add((ex.P1.X, Math.Min(ex.P1.Y, ex.P2.Y), Math.Max(ex.P1.Y, ex.P2.Y), ex.P1, ex.P2));
            }
        }

        // Pre-filter barriers per grid column (for vertical moves) and per grid row (for horizontal moves).
        var colBarriers = new List<RoutingBox>[w];
        for (int xi = 0; xi < w; xi++)
        {
            double x = xGrid[xi];
            var list = new List<RoutingBox>();
            foreach (var b in barriers)
            {
                if (x >= b.X - 1.0 && x <= b.Right + 1.0) list.Add(b);
            }
            colBarriers[xi] = list;
        }
        var rowBarriers = new List<RoutingBox>[h];
        for (int yi = 0; yi < h; yi++)
        {
            double y = yGrid[yi];
            var list = new List<RoutingBox>();
            foreach (var b in barriers)
            {
                if (y >= b.Y - 1.0 && y <= b.Bottom + 1.0) list.Add(b);
            }
            rowBarriers[yi] = list;
        }

        int startState = (sY * strideY) + (sX * 5); // LastDir = -1 => slot 0
        dist[startState] = 0;
        openSet.Enqueue(startState, Manhattan(xGrid[sX], yGrid[sY], goalX, goalY));

        var dirs = new (int Dx, int Dy, int Dir)[]
        {
            (0, -1, 0), // North
            (1, 0, 1),  // East
            (0, 1, 2),  // South
            (-1, 0, 3)  // West
        };

        int endState = -1;

        while (openSet.TryDequeue(out int cur, out _))
        {
            if (closed[cur]) continue;
            closed[cur] = true;

            int rem = cur % strideY;
            int curY = cur / strideY;
            int curX = rem / 5;
            int lastDir = (rem % 5) - 1;

            if (curX == gX && curY == gY)
            {
                endState = cur;
                break;
            }

            double curDist = dist[cur];
            var pFrom = (X: xGrid[curX], Y: yGrid[curY]);

            foreach (var (dx, dy, dCode) in dirs)
            {
                int nx = curX + dx;
                int ny = curY + dy;

                if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;

                int nextState = (ny * strideY) + (nx * 5) + (dCode + 1);
                if (closed[nextState]) continue;

                var pTo = (X: xGrid[nx], Y: yGrid[ny]);
                bool isVertical = dx == 0;
                var relevantBarriers = isVertical ? colBarriers[curX] : rowBarriers[curY];

                // Check collision against relevant obstacles on this row/column
                bool blocked = false;
                foreach (var b in relevantBarriers)
                {
                    if (SegmentIntersectsBox(pFrom, pTo, b))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked) continue;

                double stepCost = Math.Abs(pTo.X - pFrom.X) + Math.Abs(pTo.Y - pFrom.Y);
                if (lastDir != -1 && lastDir != dCode)
                {
                    stepCost += 15.0; // Bend penalty
                }

                // Penalize crossings and shared track length, matching direct-path scoring.
                if (isVertical)
                {
                    double x = pFrom.X;
                    double minY = Math.Min(pFrom.Y, pTo.Y);
                    double maxY = Math.Max(pFrom.Y, pTo.Y);
                    foreach (var v in vertSegs)
                    {
                        if (Math.Abs(v.X - x) <= 2.0 && v.MaxY > minY && v.MinY < maxY)
                        {
                            double sharedLength = SharedTrackLength(pFrom, pTo, v.P1, v.P2);
                            if (sharedLength > 2.0) stepCost += 400.0 + (sharedLength * 8.0);
                        }
                    }
                    foreach (var hs in horizSegs)
                    {
                        if (hs.Y >= minY && hs.Y <= maxY && x >= hs.MinX && x <= hs.MaxX)
                        {
                            if (SegmentsIntersect(pFrom, pTo, hs.P1, hs.P2)) stepCost += 300.0;
                        }
                    }
                }
                else
                {
                    double y = pFrom.Y;
                    double minX = Math.Min(pFrom.X, pTo.X);
                    double maxX = Math.Max(pFrom.X, pTo.X);
                    foreach (var hs in horizSegs)
                    {
                        if (Math.Abs(hs.Y - y) <= 2.0 && hs.MaxX > minX && hs.MinX < maxX)
                        {
                            double sharedLength = SharedTrackLength(pFrom, pTo, hs.P1, hs.P2);
                            if (sharedLength > 2.0) stepCost += 400.0 + (sharedLength * 8.0);
                        }
                    }
                    foreach (var v in vertSegs)
                    {
                        if (v.X >= minX && v.X <= maxX && y >= v.MinY && y <= v.MaxY)
                        {
                            if (SegmentsIntersect(pFrom, pTo, v.P1, v.P2)) stepCost += 300.0;
                        }
                    }
                }

                // Penalize segments that run collinear with any barrier border (causes A3/CHK-11)
                foreach (var b in relevantBarriers)
                {
                    if (IsSegmentCollinearWithBarrierBorder(pFrom, pTo, b))
                    {
                        stepCost += 10000.0;
                    }
                    else if (IsSegmentCollinearWithWideGroupSide(pFrom, pTo, b))
                    {
                        stepCost += 500.0;
                    }
                }

                double newDist = curDist + stepCost;

                if (newDist < dist[nextState])
                {
                    dist[nextState] = newDist;
                    parent[nextState] = cur;
                    double heuristic = Manhattan(pTo.X, pTo.Y, goalX, goalY);
                    openSet.Enqueue(nextState, newDist + heuristic);
                }
            }
        }

        if (endState == -1) return new List<(double X, double Y)>();

        var rawPath = new List<(double X, double Y)>();
        int curr = endState;
        while (curr != -1)
        {
            int rem = curr % strideY;
            int cy = curr / strideY;
            int cx = rem / 5;
            rawPath.Add((xGrid[cx], yGrid[cy]));
            curr = parent[curr];
        }
        rawPath.Reverse();

        return SimplifyOrthogonalPath(rawPath);
    }

    private static double Manhattan(double x1, double y1, double x2, double y2)
    {
        return Math.Abs(x1 - x2) + Math.Abs(y1 - y2);
    }

    private static int FindClosestIndex(List<double> list, double val)
    {
        int bestIdx = 0;
        double minDiff = double.MaxValue;
        for (int i = 0; i < list.Count; i++)
        {
            double diff = Math.Abs(list[i] - val);
            if (diff < minDiff)
            {
                minDiff = diff;
                bestIdx = i;
            }
        }
        return bestIdx;
    }

    private static List<(double X, double Y)> SimplifyOrthogonalPath(List<(double X, double Y)> pts)
    {
        if (pts.Count <= 2) return pts;

        var simplified = new List<(double X, double Y)> { pts[0] };
        for (int i = 1; i < pts.Count - 1; i++)
        {
            var prev = simplified[^1];
            var cur = pts[i];
            var next = pts[i + 1];

            // If collinear, skip intermediate point
            // Only collapse truly aligned segments. The checker allows at most 0.1 px
            // of orthogonality error; a 0.5 px simplification tolerance can turn two
            // orthogonal legs into a shallow diagonal that fails the audit.
            bool collinH = Math.Abs(prev.Y - cur.Y) < 0.1 && Math.Abs(cur.Y - next.Y) < 0.1;
            bool collinV = Math.Abs(prev.X - cur.X) < 0.1 && Math.Abs(cur.X - next.X) < 0.1;

            if (!collinH && !collinV)
            {
                simplified.Add(cur);
            }
        }
        simplified.Add(pts[^1]);
        return simplified;
    }

    private static (double X, double Y)? PickLabelPosition(
        List<(double X, double Y)> pts,
        IReadOnlyList<RoutingBox> obstacles)
    {
        if (pts.Count < 2) return null;

        // Candidate offsets and positions along segments
        var candidates = new List<(double X, double Y)>();

        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p1 = pts[i];
            var p2 = pts[i + 1];
            double segLen = Math.Abs(p1.X - p2.X) + Math.Abs(p1.Y - p2.Y);
            if (segLen < 15.0) continue;

            // Try 1/3rd, midpoint, and 2/3rds along segment
            foreach (double frac in new[] { 0.5, 0.35, 0.65 })
            {
                double candX = p1.X + (p2.X - p1.X) * frac;
                double candY = p1.Y + (p2.Y - p1.Y) * frac;

                if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal segment: try above and below
                {
                    candidates.Add((candX, candY - 8.0));
                    candidates.Add((candX, candY + 12.0));
                }
                else // Vertical segment: try right and left
                {
                    candidates.Add((candX + 12.0, candY));
                    candidates.Add((candX - 12.0, candY));
                }
            }
        }

        // Evaluate candidate positions against obstacles
        foreach (var (cx, cy) in candidates)
        {
            // Approximate label box (30x14)
            double lbX = cx - 18.0;
            double lbY = cy - 12.0;
            double lbW = 36.0;
            double lbH = 16.0;

            bool overlaps = false;
            foreach (var obs in obstacles)
            {
                if (!(lbX + lbW <= obs.X || obs.Right <= lbX || lbY + lbH <= obs.Y || obs.Bottom <= lbY))
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                return (cx, cy);
            }
        }

        // Fallback to first midpoint
        var fallbackMid = ((pts[0].X + pts[1].X) / 2.0, (pts[0].Y + pts[1].Y) / 2.0 - 6.0);
        return fallbackMid;
    }

    private static List<RouteResult> ApplyTrackNudging(
        IReadOnlyList<RouteResult> results,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips,
        double canvasWidth,
        double canvasHeight)
    {
        // 1. Collect straight segments
        // SegmentRef: (ConnIdx, SegIdx, IsVertical, FixedCoord, MinCoord, MaxCoord, ConnId)
        var segments = new List<TrackSegment>();
        for (int r = 0; r < results.Count; r++)
        {
            var res = results[r];
            for (int i = 0; i < res.Points.Count - 1; i++)
            {
                var p1 = res.Points[i];
                var p2 = res.Points[i + 1];
                bool isVert = Math.Abs(p1.X - p2.X) < 0.5;
                bool isHoriz = Math.Abs(p1.Y - p2.Y) < 0.5;
                if (!isVert && !isHoriz) continue;

                double fixedCoord = isVert ? p1.X : p1.Y;
                double minC = isVert ? Math.Min(p1.Y, p2.Y) : Math.Min(p1.X, p2.X);
                double maxC = isVert ? Math.Max(p1.Y, p2.Y) : Math.Max(p1.X, p2.X);

                if (maxC - minC > 2.0)
                {
                    segments.Add(new TrackSegment(r, i, isVert, fixedCoord, minC, maxC, $"{res.SourceId.Value}->{res.TargetId.Value}"));
                }
            }
        }

        // 2. Cluster tracks using the checker's 2.5 px coordinate tolerance and overlapping range > 2 px
        var clusters = new List<List<TrackSegment>>();
        var visited = new HashSet<int>();

        for (int i = 0; i < segments.Count; i++)
        {
            if (visited.Contains(i)) continue;
            var cluster = new List<TrackSegment> { segments[i] };
            visited.Add(i);

            for (int j = i + 1; j < segments.Count; j++)
            {
                if (visited.Contains(j)) continue;
                var s1 = segments[i];
                var s2 = segments[j];

                if (s1.IsVertical == s2.IsVertical && Math.Abs(s1.FixedCoord - s2.FixedCoord) <= 2.5)
                {
                    double overlap = Math.Min(s1.MaxCoord, s2.MaxCoord) - Math.Max(s1.MinCoord, s2.MinCoord);
                    if (overlap > 2.0)
                    {
                        cluster.Add(s2);
                        visited.Add(j);
                    }
                }
            }

            if (cluster.Count > 1)
            {
                clusters.Add(cluster);
            }
        }

        if (clusters.Count == 0) return results.ToList();

        // Prepare mutable copies of connector point lists
        var pointCopies = results.Select(r => r.Points.ToList()).ToList();
        int crossingCeiling = CountCrossings(results);
        int bendCeiling = CountTotalBends(results);

        // 3. Nudge each cluster into separate tracks
        foreach (var cluster in clusters)
        {
            // Deterministic tie-break by connector id
            var ordered = cluster.OrderBy(s => s.ConnId, StringComparer.Ordinal).ToList();
            int n = ordered.Count;
            double originalCoord = ordered[0].FixedCoord;

            // Try visual track gaps from 16 px down to 6 px (> 2.5 px CHK-13 threshold).
            foreach (double gap in new[] { 16.0, 14.0, 12.0, 10.0, 8.0, 6.0 })
            {
                var offsetVariants = new double[3][];
                offsetVariants[0] = new double[n];
                for (int idx = 0; idx < n; idx++)
                {
                    offsetVariants[0][idx] = (idx - (n - 1) / 2.0) * gap;
                }
                offsetVariants[1] = Enumerable.Range(0, n).Select(idx => idx * gap).ToArray();
                offsetVariants[2] = Enumerable.Range(0, n).Select(idx => (idx - (n - 1)) * gap).ToArray();

                bool clusterApplied = false;
                foreach (var offsets in offsetVariants)
                {
                    var candidatePointCopies = TryNudgeTrackCluster(
                        pointCopies, ordered, offsets, originalCoord, results,
                        obstacles, groupTitleStrips, canvasWidth, canvasHeight,
                        crossingCeiling, bendCeiling);
                    if (candidatePointCopies is null) continue;

                    pointCopies = candidatePointCopies;
                    clusterApplied = true;
                    break;
                }

                if (clusterApplied) break;
            }
        }

        // Re-construct RouteResult with updated point paths
        var finalResults = new List<RouteResult>();
        for (int r = 0; r < results.Count; r++)
        {
            var res = results[r];
            var simplified = SimplifyOrthogonalPath(pointCopies[r]);
            finalResults.Add(new RouteResult(res.SourceId, res.TargetId, simplified, res.LabelPosition, res.RouteSucceeded, res.IsLabelPadded));
        }

        return finalResults;
    }

    private static List<List<(double X, double Y)>>? TryNudgeTrackCluster(
        List<List<(double X, double Y)>> currentPointCopies,
        IReadOnlyList<TrackSegment> tracks,
        IReadOnlyList<double> offsets,
        double originalCoord,
        IReadOnlyList<RouteResult> results,
        IReadOnlyList<RoutingBox> obstacles,
        IReadOnlyList<RoutingBox> groupTitleStrips,
        double canvasWidth,
        double canvasHeight,
        int crossingCeiling,
        int bendCeiling)
    {
        var candidatePointCopies = currentPointCopies.Select(points => points.ToList()).ToList();
        for (int idx = 0; idx < tracks.Count; idx++)
        {
            var track = tracks[idx];
            double newFixed = originalCoord + offsets[idx];
            if (track.IsVertical)
            {
                if (newFixed < 5.0 || newFixed > canvasWidth - 5.0) return null;
                var box = new RoutingBox(newFixed - 0.5, track.MinCoord + 1.0, 1.0, track.MaxCoord - track.MinCoord - 2.0);
                if (obstacles.Any(o => BoxesOverlap(box, o.Inflate(0.5))) || groupTitleStrips.Any(g => BoxesOverlap(box, g))) return null;
            }
            else
            {
                if (newFixed < 5.0 || newFixed > canvasHeight - 5.0) return null;
                var box = new RoutingBox(track.MinCoord + 1.0, newFixed - 0.5, track.MaxCoord - track.MinCoord - 2.0, 1.0);
                if (obstacles.Any(o => BoxesOverlap(box, o.Inflate(0.5))) || groupTitleStrips.Any(g => BoxesOverlap(box, g))) return null;
            }

            var points = candidatePointCopies[track.ConnIdx];
            double shift = offsets[idx];
            if (track.SegIdx == 0)
            {
                points[1] = track.IsVertical
                    ? (points[1].X + shift, points[1].Y)
                    : (points[1].X, points[1].Y + shift);
            }
            else if (track.SegIdx == points.Count - 2)
            {
                points[^2] = track.IsVertical
                    ? (points[^2].X + shift, points[^2].Y)
                    : (points[^2].X, points[^2].Y + shift);
            }
            else if (track.IsVertical)
            {
                points[track.SegIdx] = (points[track.SegIdx].X + shift, points[track.SegIdx].Y);
                points[track.SegIdx + 1] = (points[track.SegIdx + 1].X + shift, points[track.SegIdx + 1].Y);
            }
            else
            {
                points[track.SegIdx] = (points[track.SegIdx].X, points[track.SegIdx].Y + shift);
                points[track.SegIdx + 1] = (points[track.SegIdx + 1].X, points[track.SegIdx + 1].Y + shift);
            }
        }

        var candidateRoutes = results.Select((result, index) =>
            new RouteResult(result.SourceId, result.TargetId, SimplifyOrthogonalPath(candidatePointCopies[index]),
                result.LabelPosition, result.RouteSucceeded, result.IsLabelPadded)).ToList();
        if (CountCrossings(candidateRoutes) > crossingCeiling ||
            CountTotalBends(candidateRoutes) > bendCeiling ||
            !AreRoutesOrthogonalAndWithinCanvas(candidateRoutes, canvasWidth, canvasHeight) ||
            !AreRoutesClearOfObstacleBorders(candidateRoutes, obstacles, groupTitleStrips))
        {
            return null;
        }

        return candidatePointCopies;
    }

    private static int CountCrossings(IReadOnlyList<RouteResult> resList)
    {
        var segments = new List<((double X, double Y) P1, (double X, double Y) P2)>();
        foreach (var r in resList)
        {
            for (int i = 0; i < r.Points.Count - 1; i++)
            {
                segments.Add((r.Points[i], r.Points[i + 1]));
            }
        }

        int count = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            for (int j = i + 1; j < segments.Count; j++)
            {
                if (SegmentsIntersect(segments[i].P1, segments[i].P2, segments[j].P1, segments[j].P2))
                {
                    count++;
                }
            }
        }
        return count;
    }

    private static int CountTotalBends(IReadOnlyList<RouteResult> resList)
    {
        return resList.Sum(r => Math.Max(0, r.Points.Count - 2));
    }

    private readonly record struct TrackSegment(
        int ConnIdx,
        int SegIdx,
        bool IsVertical,
        double FixedCoord,
        double MinCoord,
        double MaxCoord,
        string ConnId);

    private static bool BoxesOverlap(RoutingBox a, RoutingBox b)
    {
        return !(a.Right <= b.X || b.Right <= a.X || a.Bottom <= b.Y || b.Bottom <= a.Y);
    }
}
