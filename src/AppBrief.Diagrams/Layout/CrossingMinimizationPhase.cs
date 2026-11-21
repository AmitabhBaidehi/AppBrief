namespace AppBrief.Diagrams.Layout;

/// <summary>
/// Phase 5: Reorders nodes within layers using barycenter sweeps to minimize edge crossings.
/// </summary>
public static class CrossingMinimizationPhase
{
    public static void Execute(List<List<LayoutNode>> layers, List<LayoutEdge> edges, int maxIterations = 8)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            for (int j = 0; j < layers[i].Count; j++)
            {
                layers[i][j].OrderInLayer = j;
            }
        }

        var incident = new Dictionary<string, List<LayoutNode>>(StringComparer.Ordinal);
        foreach (var node in layers.SelectMany(l => l))
        {
            incident[node.Id] = new List<LayoutNode>();
        }

        foreach (var edge in edges)
        {
            if (edge.Source.Id != edge.Target.Id)
            {
                incident[edge.Source.Id].Add(edge.Target);
                incident[edge.Target.Id].Add(edge.Source);
            }
        }

        for (int iter = 0; iter < maxIterations; iter++)
        {
            // Forward sweep (layer 1 to max)
            for (int l = 1; l < layers.Count; l++)
            {
                SortByBarycenter(layers[l], incident, l - 1);
            }

            // Backward sweep (max - 1 down to 0)
            for (int l = layers.Count - 2; l >= 0; l--)
            {
                SortByBarycenter(layers[l], incident, l + 1);
            }
        }
    }

    private static void SortByBarycenter(
        List<LayoutNode> layer,
        Dictionary<string, List<LayoutNode>> incident,
        int referenceLayerIndex)
    {
        var barycenters = new Dictionary<string, double>(StringComparer.Ordinal);

        foreach (var node in layer)
        {
            var neighbors = incident[node.Id].Where(n => n.LayerIndex == referenceLayerIndex).ToList();
            if (neighbors.Count > 0)
            {
                barycenters[node.Id] = neighbors.Average(n => n.OrderInLayer);
            }
            else
            {
                barycenters[node.Id] = node.OrderInLayer;
            }
        }

        // Sort by barycenter, break ties stably using ordinal ID
        layer.Sort((a, b) =>
        {
            int cmp = barycenters[a.Id].CompareTo(barycenters[b.Id]);
            return cmp != 0 ? cmp : string.Compare(a.Id, b.Id, StringComparison.Ordinal);
        });

        for (int j = 0; j < layer.Count; j++)
        {
            layer[j].OrderInLayer = j;
        }
    }
}
