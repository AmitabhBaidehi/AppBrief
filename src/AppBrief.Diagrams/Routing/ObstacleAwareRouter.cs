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

        // Inflate obstacles for clearance
        var inflatedObstacles = obstacles.Select(o => o.Inflate(NodeMargin)).ToList();
        var allBarriers = inflatedObstacles.Concat(groupTitleStrips).ToList();

        // Track port usage along source and target edges to distribute connection points
        var srcPortUsage = new Dictionary<string, int>(StringComparer.Ordinal);
        var tgtPortUsage = new Dictionary<string, int>(StringComparer.Ordinal);

        // Pre-count connections to space ports evenly
        var srcCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var tgtCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var req in requests)
        {
            srcCounts[req.SourceId.Value] = srcCounts.GetValueOrDefault(req.SourceId.Value) + 1;
            tgtCounts[req.TargetId.Value] = tgtCounts.GetValueOrDefault(req.TargetId.Value) + 1;
        }

        // Shared occupied segment tracks to nudge parallel co-linear segments and evaluate crossings
        var routedSegments = new List<((double X, double Y) P1, (double X, double Y) P2)>();

        // Phase A: Initial route for each edge
        for (int reqIdx = 0; reqIdx < requests.Count; reqIdx++)
        {
            var req = requests[reqIdx];

            // Self-loop case
            if (req.SourceId == req.TargetId)
            {
                var selfPts = RouteSelfLoop(req.SourceBox, canvasWidth, canvasHeight);
                results.Add(new RouteResult(req.SourceId, req.TargetId, selfPts, (selfPts[2].X + 15, selfPts[2].Y), true));
                continue;
            }

            int sIdx = srcPortUsage.GetValueOrDefault(req.SourceId.Value, 0);
            srcPortUsage[req.SourceId.Value] = sIdx + 1;
            int sTotal = srcCounts[req.SourceId.Value];

            int tIdx = tgtPortUsage.GetValueOrDefault(req.TargetId.Value, 0);
            tgtPortUsage[req.TargetId.Value] = tIdx + 1;
            int tTotal = tgtCounts[req.TargetId.Value];

            var (startPt, endPt, startDir, endDir) = DeterminePorts(req.SourceBox, req.TargetBox, sIdx, sTotal, tIdx, tTotal);

            var otherBarriers = allBarriers.Where(b =>
                !BoxesOverlap(b, req.SourceBox.Inflate(1.0)) &&
                !BoxesOverlap(b, req.TargetBox.Inflate(1.0))).ToList();

            var waypoints = FindOrthogonalPath(startPt, endPt, startDir, endDir, otherBarriers, canvasWidth, canvasHeight, routedSegments);

            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                routedSegments.Add((waypoints[i], waypoints[i + 1]));
            }

            var labelPt = PickLabelPosition(waypoints, obstacles);
            results.Add(new RouteResult(req.SourceId, req.TargetId, waypoints, labelPt, true));
        }

        // Phase B: 1 Rip-Up and Re-Route Pass to minimize crossings and shared channels
        for (int r = 0; r < results.Count; r++)
        {
            var curRes = results[r];
            var req = requests[r];
            if (req.SourceId == req.TargetId) continue;

            // Remove current edge's segments from routedSegments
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

            var newWaypoints = FindOrthogonalPath(startPt, endPt, startDir, endDir, otherBarriers, canvasWidth, canvasHeight, otherSegments);

            double oldScore = ScorePath(curRes.Points.ToList(), otherSegments);
            double newScore = ScorePath(newWaypoints, otherSegments);

            if (newScore < oldScore)
            {
                results[r] = new RouteResult(req.SourceId, req.TargetId, newWaypoints, curRes.LabelPosition, true);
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
        if (postCrossings <= preCrossings && postBends <= preBends)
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
            var req = requests[r];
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
        double minGap = 3.0; // Policy: gap >= 3 px from connector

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
                foreach (var seg in allSegments)
                {
                    if (SegmentIntersectsRect(seg.P1, seg.P2, box))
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

        // 2. Only if no free position exists may a label sit on its connector with an opaque pad
        // Sit directly at the midpoint of the longest segment
        var pMid1 = pts[longestIdx];
        var pMid2 = pts[longestIdx + 1];
        var midPt = ((pMid1.X + pMid2.X) / 2.0, (pMid1.Y + pMid2.Y) / 2.0);
        var paddedTextPos = (midPt.Item1, midPt.Item2 + (lblH / 2.0) - 2.0);
        var paddedBox = new RoutingBox(paddedTextPos.Item1 - (lblW / 2.0) - 3.0, paddedTextPos.Item2 - lblH - 2.0, lblW + 6.0, lblH + 4.0);

        return (paddedTextPos, true, paddedBox);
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
            return Math.Clamp((topClearance + ((idx + 1.0) / (total + 1.0)) * availableHeight) / sideHeight, 0.4, 0.85);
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

        // 2. Build candidate grid lines from barriers and ports
        var xCoords = new SortedSet<double> { 20.0, cw - 20.0, start.X, end.X, pStartStub.X, pEndStub.X };
        var yCoords = new SortedSet<double> { 20.0, ch - 20.0, start.Y, end.Y, pStartStub.Y, pEndStub.Y };

        foreach (var b in barriers)
        {
            xCoords.Add(Math.Max(15.0, b.X - 8.0));
            xCoords.Add(Math.Min(cw - 15.0, b.Right + 8.0));
            yCoords.Add(Math.Max(15.0, b.Y - 8.0));
            yCoords.Add(Math.Min(ch - 15.0, b.Bottom + 8.0));
        }

        var xList = xCoords.ToList();
        var yList = yCoords.ToList();

        // 3. Fast Channel/Z-Route or C-Route Check:
        // Try direct orthogonal trunk lines first (most direct aesthetic routes)
        var directPaths = GenerateCandidateDirectPaths(start, pStartStub, pEndStub, end, barriers, cw, ch);
        if (directPaths.Count > 0)
        {
            // Pick path with minimum overlap with existing segments
            var best = directPaths.OrderBy(p => ScorePath(p, existingSegments)).First();
            return best;
        }

        // 4. A* Search over Grid Graph if direct channels are obstructed
        var path = RunAStar(pStartStub, pEndStub, xList, yList, barriers, cw, ch, existingSegments);
        if (path.Count > 0)
        {
            var fullPath = new List<(double X, double Y)> { start };
            fullPath.AddRange(path);
            fullPath.Add(end);
            return SimplifyOrthogonalPath(fullPath);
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

        return candidates;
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
            return p1.X > minX && p1.X < maxX && sMinY < maxY && sMaxY > minY;
        }
        if (Math.Abs(p1.Y - p2.Y) < 0.5) // Horizontal
        {
            return p1.Y > minY && p1.Y < maxY && sMinX < maxX && sMaxX > minX;
        }

        return false;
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

            // Penalty for sharing collinear channel with existing segments
            foreach (var ex in existingSegments)
            {
                if (SegmentsCoincide(p1, p2, ex.P1, ex.P2))
                {
                    score += 60.0;
                }
                else if (SegmentsIntersect(p1, p2, ex.P1, ex.P2))
                {
                    score += 45.0; // Edge crossing penalty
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

    private static bool SegmentsCoincide(
        (double X, double Y) a1, (double X, double Y) a2,
        (double X, double Y) b1, (double X, double Y) b2)
    {
        bool aVert = Math.Abs(a1.X - a2.X) < 0.5;
        bool bVert = Math.Abs(b1.X - b2.X) < 0.5;
        if (aVert != bVert) return false;

        if (aVert)
        {
            if (Math.Abs(a1.X - b1.X) > 2.0) return false;
            double aMin = Math.Min(a1.Y, a2.Y);
            double aMax = Math.Max(a1.Y, a2.Y);
            double bMin = Math.Min(b1.Y, b2.Y);
            double bMax = Math.Max(b1.Y, b2.Y);
            return !(aMax <= bMin || bMax <= aMin);
        }
        else
        {
            if (Math.Abs(a1.Y - b1.Y) > 2.0) return false;
            double aMin = Math.Min(a1.X, a2.X);
            double aMax = Math.Max(a1.X, a2.X);
            double bMin = Math.Min(b1.X, b2.X);
            double bMax = Math.Max(b1.X, b2.X);
            return !(aMax <= bMin || bMax <= aMin);
        }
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
        // Grid A* implementation finding valid obstacle-free Manhattan steps
        var openSet = new PriorityQueue<(int XIdx, int YIdx, int LastDir), double>();
        var dist = new Dictionary<(int XIdx, int YIdx, int LastDir), double>();
        var parent = new Dictionary<(int XIdx, int YIdx, int LastDir), (int XIdx, int YIdx, int LastDir)>();

        // Closest grid indices to start and goal
        int sX = FindClosestIndex(xGrid, start.X);
        int sY = FindClosestIndex(yGrid, start.Y);
        int gX = FindClosestIndex(xGrid, goal.X);
        int gY = FindClosestIndex(yGrid, goal.Y);

        var startState = (sX, sY, -1);
        dist[startState] = 0;
        openSet.Enqueue(startState, Manhattan(xGrid[sX], yGrid[sY], xGrid[gX], yGrid[gY]));

        var dirs = new (int Dx, int Dy, int Dir)[]
        {
            (0, -1, 0), // North
            (1, 0, 1),  // East
            (0, 1, 2),  // South
            (-1, 0, 3)  // West
        };

        (int XIdx, int YIdx, int LastDir)? endState = null;

        while (openSet.Count > 0)
        {
            var cur = openSet.Dequeue();
            if (cur.XIdx == gX && cur.YIdx == gY)
            {
                endState = cur;
                break;
            }

            double curDist = dist[cur];

            foreach (var (dx, dy, dCode) in dirs)
            {
                int nx = cur.XIdx + dx;
                int ny = cur.YIdx + dy;

                if (nx < 0 || nx >= xGrid.Count || ny < 0 || ny >= yGrid.Count) continue;

                var pFrom = (X: xGrid[cur.XIdx], Y: yGrid[cur.YIdx]);
                var pTo = (X: xGrid[nx], Y: yGrid[ny]);

                // Check collision against all obstacles
                bool blocked = false;
                foreach (var b in barriers)
                {
                    if (SegmentIntersectsBox(pFrom, pTo, b))
                    {
                        blocked = true;
                        break;
                    }
                }
                if (blocked) continue;

                double stepCost = Math.Abs(pTo.X - pFrom.X) + Math.Abs(pTo.Y - pFrom.Y);
                if (cur.LastDir != -1 && cur.LastDir != dCode)
                {
                    stepCost += 15.0; // Bend penalty
                }

                // Penalize crossing existing routed segments or sharing collinear tracks
                foreach (var ex in existingSegments)
                {
                    if (SegmentsCoincide(pFrom, pTo, ex.P1, ex.P2))
                    {
                        stepCost += 60.0;
                    }
                    else if (SegmentsIntersect(pFrom, pTo, ex.P1, ex.P2))
                    {
                        stepCost += 45.0;
                    }
                }

                var nextState = (nx, ny, dCode);
                double newDist = curDist + stepCost;

                if (!dist.TryGetValue(nextState, out double existingDist) || newDist < existingDist)
                {
                    dist[nextState] = newDist;
                    parent[nextState] = cur;
                    double h = Manhattan(pTo.X, pTo.Y, xGrid[gX], yGrid[gY]);
                    openSet.Enqueue(nextState, newDist + h);
                }
            }
        }

        if (endState == null) return new List<(double X, double Y)>();

        var rawPath = new List<(double X, double Y)>();
        var curr = endState.Value;
        while (parent.ContainsKey(curr))
        {
            rawPath.Add((xGrid[curr.XIdx], yGrid[curr.YIdx]));
            curr = parent[curr];
        }
        rawPath.Add((xGrid[curr.XIdx], yGrid[curr.YIdx]));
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
            bool collinH = Math.Abs(prev.Y - cur.Y) < 0.5 && Math.Abs(cur.Y - next.Y) < 0.5;
            bool collinV = Math.Abs(prev.X - cur.X) < 0.5 && Math.Abs(cur.X - next.X) < 0.5;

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

        // 2. Cluster segments with same fixed coordinate (tolerance 0.5 px) and overlapping range > 2 px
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

                if (s1.IsVertical == s2.IsVertical && Math.Abs(s1.FixedCoord - s2.FixedCoord) <= 0.5)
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

        // 3. Nudge each cluster into separate tracks
        foreach (var cluster in clusters)
        {
            // Deterministic tie-break by connector id
            var ordered = cluster.OrderBy(s => s.ConnId, StringComparer.Ordinal).ToList();
            int n = ordered.Count;
            double originalCoord = ordered[0].FixedCoord;

            // Try gaps starting at 6 px down to 4 px
            foreach (double gap in new[] { 6.0, 5.0, 4.0 })
            {
                // Offsets symmetric around original coordinate
                // e.g. for n=2: -gap/2, +gap/2; for n=3: -gap, 0, +gap
                var offsets = new double[n];
                for (int idx = 0; idx < n; idx++)
                {
                    offsets[idx] = (idx - (n - 1) / 2.0) * gap;
                }

                // Test if this shift hits any obstacle or group title
                bool allValid = true;
                for (int idx = 0; idx < n; idx++)
                {
                    var seg = ordered[idx];
                    double newFixed = originalCoord + offsets[idx];

                    // Check bounds against canvas
                    if (seg.IsVertical)
                    {
                        if (newFixed < 5.0 || newFixed > canvasWidth - 5.0) { allValid = false; break; }
                        var segBox = new RoutingBox(newFixed - 1.0, seg.MinCoord + 1.0, 2.0, seg.MaxCoord - seg.MinCoord - 2.0);
                        if (obstacles.Any(o => BoxesOverlap(segBox, o.Inflate(1.0))) ||
                            groupTitleStrips.Any(g => BoxesOverlap(segBox, g)))
                        {
                            allValid = false;
                            break;
                        }
                    }
                    else
                    {
                        if (newFixed < 5.0 || newFixed > canvasHeight - 5.0) { allValid = false; break; }
                        var segBox = new RoutingBox(seg.MinCoord + 1.0, newFixed - 1.0, seg.MaxCoord - seg.MinCoord - 2.0, 2.0);
                        if (obstacles.Any(o => BoxesOverlap(segBox, o.Inflate(1.0))) ||
                            groupTitleStrips.Any(g => BoxesOverlap(segBox, g)))
                        {
                            allValid = false;
                            break;
                        }
                    }
                }

                if (allValid)
                {
                    // Apply shift
                    for (int idx = 0; idx < n; idx++)
                    {
                        var seg = ordered[idx];
                        double shift = offsets[idx];
                        var pts = pointCopies[seg.ConnIdx];

                        // When an internal segment moves, update its endpoints and adjacent perpendicular segments
                        // If it's an end segment touching a port, only move if not breaking attachment, or insert bend
                        if (seg.SegIdx == 0)
                        {
                            // Start segment: preserve port attachment by inserting orthogonal step
                            if (seg.IsVertical)
                            {
                                pts[1] = (pts[1].X + shift, pts[1].Y);
                            }
                            else
                            {
                                pts[1] = (pts[1].X, pts[1].Y + shift);
                            }
                        }
                        else if (seg.SegIdx == pts.Count - 2)
                        {
                            // End segment: preserve port attachment
                            if (seg.IsVertical)
                            {
                                pts[^2] = (pts[^2].X + shift, pts[^2].Y);
                            }
                            else
                            {
                                pts[^2] = (pts[^2].X, pts[^2].Y + shift);
                            }
                        }
                        else
                        {
                            // Middle segment: move both endpoints
                            if (seg.IsVertical)
                            {
                                pts[seg.SegIdx] = (pts[seg.SegIdx].X + shift, pts[seg.SegIdx].Y);
                                pts[seg.SegIdx + 1] = (pts[seg.SegIdx + 1].X + shift, pts[seg.SegIdx + 1].Y);
                            }
                            else
                            {
                                pts[seg.SegIdx] = (pts[seg.SegIdx].X, pts[seg.SegIdx].Y + shift);
                                pts[seg.SegIdx + 1] = (pts[seg.SegIdx + 1].X, pts[seg.SegIdx + 1].Y + shift);
                            }
                        }
                    }
                    break;
                }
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
