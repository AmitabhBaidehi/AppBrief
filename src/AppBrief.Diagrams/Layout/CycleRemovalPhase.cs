namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 2: Removes cycles deterministically using depth-first search in ordinal identifier order.
/// </summary>
public static class CycleRemovalPhase
{
    private enum NodeState
    {
        Unvisited,
        Visiting,
        Visited
    }

    public static void Execute(List<LayoutNode> nodes, List<LayoutEdge> edges)
    {
        var stateMap = nodes.ToDictionary(n => n.Id, _ => NodeState.Unvisited, StringComparer.Ordinal);
        var outgoing = nodes.ToDictionary(n => n.Id, _ => new List<LayoutEdge>(), StringComparer.Ordinal);

        foreach (var edge in edges)
        {
            outgoing[edge.Source.Id].Add(edge);
        }

        // Sort nodes by ordinal ID to guarantee 100% determinism across runs/processes
        foreach (var node in nodes.OrderBy(n => n.Id, StringComparer.Ordinal))
        {
            if (stateMap[node.Id] == NodeState.Unvisited)
            {
                Dfs(node, stateMap, outgoing);
            }
        }
    }

    private static void Dfs(
        LayoutNode current,
        Dictionary<string, NodeState> stateMap,
        Dictionary<string, List<LayoutEdge>> outgoing)
    {
        stateMap[current.Id] = NodeState.Visiting;

        foreach (var edge in outgoing[current.Id].OrderBy(e => e.Target.Id, StringComparer.Ordinal))
        {
            if (stateMap[edge.Target.Id] == NodeState.Visiting)
            {
                // Back-edge detected: reverse it to eliminate topological cycle
                edge.IsReversed = true;
            }
            else if (stateMap[edge.Target.Id] == NodeState.Unvisited)
            {
                Dfs(edge.Target, stateMap, outgoing);
            }
        }

        stateMap[current.Id] = NodeState.Visited;
    }
}
