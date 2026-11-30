using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Traceability;

namespace AppBrief.Documents.Diagrams;

/// <summary>
/// Deterministically builds the 3 Phase 3 DiagramGraph models:
/// As-Designed Flow, Drift Comparison, and Traceability View (SRS section 9, FR-DGM-04).
/// </summary>
public static class Phase3DiagramBuilder
{
    private const int MaxNodes = 24;

    public static DiagramGraph BuildAsDesignedFlow(
        string projectName,
        IReadOnlyList<string> designedSteps)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(designedSteps);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        foreach (var step in designedSteps.Where(s => !string.IsNullOrWhiteSpace(s)).Take(MaxNodes))
        {
            var id = EntityIdGenerator.Compute(EntityType.Diagram, $"designed:{step}");
            nodes.Add(new DiagramNode(id, step.Trim(), DiagramLayer.Presentation));
        }

        for (int i = 0; i < nodes.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(nodes[i].Id, nodes[i + 1].Id, "next"));
        }

        return new DiagramGraph(
            $"{projectName} — As-Designed Business Process Flow",
            "Supplied flow diagram redrawn in the house theme.",
            "As-designed process flow.",
            nodes,
            edges,
            Array.Empty<DiagramGroup>(),
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }

    public static DiagramGraph BuildDriftComparison(
        string projectName,
        DriftReport drift)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(drift);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("matched", "Matched (Design = Code)", DiagramLayer.BusinessAndServices),
            new("design_only", "In Design Only (Missing in Code)", DiagramLayer.Presentation),
            new("code_only", "In Code Only (Undocumented)", DiagramLayer.Integration)
        };

        foreach (var item in drift.Items.Take(MaxNodes))
        {
            var (layer, groupId) = item.Kind switch
            {
                DriftKind.Matched => (DiagramLayer.BusinessAndServices, "matched"),
                DriftKind.InDesignOnly => (DiagramLayer.Presentation, "design_only"),
                _ => (DiagramLayer.Integration, "code_only")
            };
            var id = EntityIdGenerator.Compute(EntityType.Diagram, $"drift:{item.Kind}:{item.StepName}");
            nodes.Add(new DiagramNode(id, item.StepName, layer, groupId));
        }

        return new DiagramGraph(
            $"{projectName} — Drift Comparison",
            "Comparison between as-designed and as-implemented steps.",
            "Drift comparison diagram.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Bands);
    }

    public static async Task<DiagramGraph> BuildTraceabilityViewAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var matrix = await TraceabilityMatrixBuilder.BuildAsync(factStore, ct).ConfigureAwait(false);
        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();

        foreach (var row in matrix.Rows.Take(MaxNodes))
        {
            var layer = row.ItemKind switch
            {
                "Requirement" => DiagramLayer.Presentation,
                "TestCase" => DiagramLayer.Infrastructure,
                _ => DiagramLayer.BusinessAndServices
            };
            var id = EntityIdGenerator.Compute(EntityType.Diagram, $"rtm:{row.ItemKind}:{row.ItemId}");
            nodes.Add(new DiagramNode(id, $"{row.ItemKind}: {row.Name}", layer));

            foreach (var target in row.LinkedTargets.Take(2))
            {
                if (nodes.Count >= MaxNodes) break;
                var targetId = EntityIdGenerator.Compute(EntityType.Diagram, $"rtm-tgt:{target}");
                if (nodes.All(n => n.Id != targetId))
                {
                    nodes.Add(new DiagramNode(targetId, target, DiagramLayer.Data));
                }
                edges.Add(new DiagramEdge(id, targetId, "traces"));
            }
        }

        return new DiagramGraph(
            $"{projectName} — Traceability View",
            "Requirements linked to features, code, tables, and tests.",
            "Traceability view diagram.",
            nodes,
            edges,
            Array.Empty<DiagramGroup>(),
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }
}
