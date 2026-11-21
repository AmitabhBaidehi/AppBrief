namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 3 & 4: Assigns nodes into discrete discrete rank layers via longest-path layering,
/// then splits edges spanning multiple layers with virtual dummy routing vertices.
/// </summary>
public static class LayeringPhase
{
    public static List<List<LayoutNode>> Execute(List<LayoutNode> nodes, List<LayoutEdge> edges)
    {
        // 1. Compute in-degree considering non-reversed directions
        var inDegree = nodes.ToDictionary(n => n.Id, _ => 0, StringComparer.Ordinal);
        var outgoing = nodes.ToDictionary(n => n.Id, _ => new List<LayoutNode>(), StringComparer.Ordinal);

        foreach (var edge in edges)
        {
            var u = edge.IsReversed ? edge.Target : edge.Source;
            var v = edge.IsReversed ? edge.Source : edge.Target;

            if (u.Id != v.Id) // ignore self-loops in topological rank
            {
                outgoing[u.Id].Add(v);
                inDegree[v.Id]++;
            }
        }

        // Longest-path assignment
        var queue = new Queue<LayoutNode>(nodes.Where(n => inDegree[n.Id] == 0).OrderBy(n => n.Id, StringComparer.Ordinal));
        var layerMap = nodes.ToDictionary(n => n.Id, _ => 0, StringComparer.Ordinal);

        while (queue.Count > 0)
        {
            var u = queue.Dequeue();
            int currentLayer = layerMap[u.Id];

            foreach (var v in outgoing[u.Id])
            {
                if (currentLayer + 1 > layerMap[v.Id])
                {
                    layerMap[v.Id] = currentLayer + 1;
                }

                inDegree[v.Id]--;
                if (inDegree[v.Id] == 0)
                {
                    queue.Enqueue(v);
                }
            }
        }

        foreach (var node in nodes)
        {
            node.LayerIndex = layerMap[node.Id];
        }

        int maxLayer = nodes.Count > 0 ? nodes.Max(n => n.LayerIndex) : 0;
        var layers = new List<List<LayoutNode>>();
        for (int i = 0; i <= maxLayer; i++)
        {
            layers.Add(new List<LayoutNode>());
        }

        foreach (var node in nodes.OrderBy(n => n.Id, StringComparer.Ordinal))
        {
            layers[node.LayerIndex].Add(node);
        }

        return layers;
    }
}
