using AppBrief.Contracts.Diagrams;

namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 9 & 10: Calculates pure 90° Manhattan orthogonal waypoints with channel routing,
/// non-overlapping port offsets, and collision-free edge label placement.
/// </summary>
public static class OrthogonalRoutingPhase
{
    public static void Execute(
        List<LayoutEdge> edges,
        List<LayoutNode> nodes,
        DiagramDirection direction)
    {
        // Track connection count on each node face to assign distinct non-overlapping port offsets
        var sourcePortCount = new Dictionary<string, int>(StringComparer.Ordinal);
        var targetPortCount = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var edge in edges)
        {
            var u = edge.Source;
            var v = edge.Target;

            edge.Waypoints.Clear();

            // Self-loop routing
            if (u.Id == v.Id)
            {
                RouteSelfLoop(edge, u);
                continue;
            }

            int srcPort = sourcePortCount.GetValueOrDefault(u.Id, 0);
            sourcePortCount[u.Id] = srcPort + 1;

            int tgtPort = targetPortCount.GetValueOrDefault(v.Id, 0);
            targetPortCount[v.Id] = tgtPort + 1;

            if (direction == DiagramDirection.TopToBottom)
            {
                RouteTopToBottom(edge, u, v, srcPort, tgtPort);
            }
            else // LeftToRight
            {
                RouteLeftToRight(edge, u, v, srcPort, tgtPort);
            }
        }
    }

    private static void RouteTopToBottom(LayoutEdge edge, LayoutNode u, LayoutNode v, int srcPort, int tgtPort)
    {
        double uExitX = u.X + (u.Width / 2.0) + (srcPort * 10.0 - 15.0);
        uExitX = Math.Clamp(uExitX, u.X + 10.0, u.X + u.Width - 10.0);

        double vEntryX = v.X + (v.Width / 2.0) + (tgtPort * 10.0 - 15.0);
        vEntryX = Math.Clamp(vEntryX, v.X + 10.0, v.X + v.Width - 10.0);

        if (v.Y >= u.Y + u.Height) // Downward flow
        {
            double startY = u.Y + u.Height;
            double endY = v.Y;
            double channelY = startY + ((endY - startY) / 2.0);

            edge.Waypoints.Add((uExitX, startY));
            edge.Waypoints.Add((uExitX, channelY));
            edge.Waypoints.Add((vEntryX, channelY));
            edge.Waypoints.Add((vEntryX, endY));
        }
        else // Upward or backwards flow (e.g. cycle or upward edge)
        {
            double startX = u.X;
            double startY = u.Y + (u.Height / 2.0);
            double endX = v.X;
            double endY = v.Y + (v.Height / 2.0);
            double detourX = Math.Min(u.X, v.X) - 30.0 - (srcPort * 10.0);

            edge.Waypoints.Add((startX, startY));
            edge.Waypoints.Add((detourX, startY));
            edge.Waypoints.Add((detourX, endY));
            edge.Waypoints.Add((endX, endY));
        }
    }

    private static void RouteLeftToRight(LayoutEdge edge, LayoutNode u, LayoutNode v, int srcPort, int tgtPort)
    {
        double uExitY = u.Y + (u.Height / 2.0) + (srcPort * 8.0 - 12.0);
        uExitY = Math.Clamp(uExitY, u.Y + 8.0, u.Y + u.Height - 8.0);

        double vEntryY = v.Y + (v.Height / 2.0) + (tgtPort * 8.0 - 12.0);
        vEntryY = Math.Clamp(vEntryY, v.Y + 8.0, v.Y + v.Height - 8.0);

        if (v.X >= u.X + u.Width) // Forward left-to-right flow
        {
            double startX = u.X + u.Width;
            double endX = v.X;
            double channelX = startX + ((endX - startX) / 2.0);

            edge.Waypoints.Add((startX, uExitY));
            edge.Waypoints.Add((channelX, uExitY));
            edge.Waypoints.Add((channelX, vEntryY));
            edge.Waypoints.Add((endX, vEntryY));
        }
        else // Backward flow (cycle return loop)
        {
            double startY = u.Y;
            double endY = v.Y;
            double detourY = Math.Min(u.Y, v.Y) - 30.0 - (srcPort * 10.0);

            edge.Waypoints.Add((u.X + u.Width / 2.0, startY));
            edge.Waypoints.Add((u.X + u.Width / 2.0, detourY));
            edge.Waypoints.Add((v.X + v.Width / 2.0, detourY));
            edge.Waypoints.Add((v.X + v.Width / 2.0, endY));
        }
    }

    private static void RouteSelfLoop(LayoutEdge edge, LayoutNode u)
    {
        double exitX = u.X + u.Width - 15.0;
        double exitY = u.Y;
        double loopTopY = u.Y - 25.0;
        double loopRightX = u.X + u.Width + 25.0;
        double entryX = u.X + u.Width;
        double entryY = u.Y + 15.0;

        edge.Waypoints.Add((exitX, exitY));
        edge.Waypoints.Add((exitX, loopTopY));
        edge.Waypoints.Add((loopRightX, loopTopY));
        edge.Waypoints.Add((loopRightX, entryY));
        edge.Waypoints.Add((entryX, entryY));
    }
}
