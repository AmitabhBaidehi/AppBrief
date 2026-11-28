using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Diagrams;

/// <summary>
/// Deterministically builds Recovery v1.2 DiagramGraph models for G02 (System Context) and G03 (Component/Dependency) (FR-DGM-01, FR-DGM-04).
/// </summary>
public static class RecoveryDiagramBuilder
{
    private const int MaxNodes = 24;

    public static async Task<DiagramGraph> BuildSystemContextAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("actors", "Users & Entry Points", DiagramLayer.Presentation),
            new("core", "Target System", DiagramLayer.BusinessAndServices),
            new("external", "Databases & Integrations", DiagramLayer.Integration)
        };

        var systemId = EntityIdGenerator.Compute(EntityType.Project, $"ctx:{projectName}");
        nodes.Add(new DiagramNode(systemId, projectName, DiagramLayer.BusinessAndServices, "core"));

        var roles = await CollectAsync(factStore, EntityType.Role, cancellationToken).ConfigureAwait(false);
        var routes = await CollectAsync(factStore, EntityType.Route, cancellationToken).ConfigureAwait(false);
        var integrations = await CollectAsync(factStore, EntityType.Integration, cancellationToken).ConfigureAwait(false);
        var services = await CollectAsync(factStore, EntityType.ServiceOperation, cancellationToken).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);

        var actorCount = 0;
        foreach (var role in roles.OrderBy(r => r.Name, StringComparer.Ordinal).Take(4))
        {
            var id = EntityIdGenerator.Compute(EntityType.Role, $"ctx-role:{role.NaturalKey}");
            nodes.Add(new DiagramNode(id, role.Name, DiagramLayer.Presentation, "actors"));
            edges.Add(new DiagramEdge(id, systemId, "uses"));
            actorCount++;
        }

        if (actorCount == 0)
        {
            var userId = EntityIdGenerator.Compute(EntityType.Role, "ctx:users");
            var label = routes.Count > 0 ? $"Users ({routes.Count} entry points)" : "Application Users";
            nodes.Add(new DiagramNode(userId, label, DiagramLayer.Presentation, "actors"));
            edges.Add(new DiagramEdge(userId, systemId, "interacts"));
        }

        if (tables.Count > 0)
        {
            var dbId = EntityIdGenerator.Compute(EntityType.Table, "ctx:database");
            nodes.Add(new DiagramNode(dbId, $"SQL Database ({tables.Count} tables)", DiagramLayer.Data, "external"));
            edges.Add(new DiagramEdge(systemId, dbId, "reads/writes"));
        }

        var extItems = integrations
            .Select(i => i.Name)
            .Concat(services.Select(s => s.Name))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(n => n, StringComparer.Ordinal)
            .Take(Math.Max(0, MaxNodes - nodes.Count));

        foreach (var ext in extItems)
        {
            var extId = EntityIdGenerator.Compute(EntityType.Integration, $"ctx-ext:{ext}");
            nodes.Add(new DiagramNode(extId, ext.Length > 40 ? ext[..40] : ext, DiagramLayer.Integration, "external"));
            edges.Add(new DiagramEdge(systemId, extId, "integrates", IsDashed: true));
        }

        return new DiagramGraph(
            $"{projectName} — System Context (G02)",
            "System boundary, actors, databases, and external integrations.",
            $"System context diagram for {projectName} showing {nodes.Count} nodes and {edges.Count} connections.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }

    public static async Task<DiagramGraph> BuildComponentDependencyAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var projects = await CollectAsync(factStore, EntityType.Project, cancellationToken).ConfigureAwait(false);
        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("components", "Application Components", DiagramLayer.BusinessAndServices)
        };

        var nodeIds = new HashSet<EntityId>();
        foreach (var proj in projects.OrderBy(p => p.Name, StringComparer.Ordinal).Take(MaxNodes))
        {
            var layer = InferProjectLayer(proj.Name);
            nodes.Add(new DiagramNode(proj.Id, proj.Name, layer, "components"));
            nodeIds.Add(proj.Id);
        }

        foreach (var proj in projects.OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            if (!nodeIds.Contains(proj.Id)) continue;
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(proj.Id, "References", cancellationToken).ConfigureAwait(false))
            {
                if (nodeIds.Contains(rel.TargetId) && proj.Id != rel.TargetId)
                {
                    edges.Add(new DiagramEdge(proj.Id, rel.TargetId, "references"));
                }
            }
        }

        if (nodes.Count == 0)
        {
            var fallbackId = EntityIdGenerator.Compute(EntityType.Project, $"comp:{projectName}");
            nodes.Add(new DiagramNode(fallbackId, projectName, DiagramLayer.BusinessAndServices, "components"));
        }

        return new DiagramGraph(
            $"{projectName} — Component & Dependency (G03)",
            "Projects and static compile-time reference dependencies.",
            $"Component dependency diagram for {projectName} with {nodes.Count} components and {edges.Count} references.",
            nodes,
            edges,
            groups,
            DiagramDirection.TopToBottom,
            LayoutMode.Layered);
    }

    private static DiagramLayer InferProjectLayer(string name)
    {
        if (name.Contains("Web", StringComparison.OrdinalIgnoreCase) || name.Contains("UI", StringComparison.OrdinalIgnoreCase) || name.Contains("App", StringComparison.OrdinalIgnoreCase))
            return DiagramLayer.Presentation;
        if (name.Contains("Data", StringComparison.OrdinalIgnoreCase) || name.Contains("FactStore", StringComparison.OrdinalIgnoreCase))
            return DiagramLayer.Data;
        if (name.Contains("Service", StringComparison.OrdinalIgnoreCase) || name.Contains("Integration", StringComparison.OrdinalIgnoreCase) || name.Contains("Api", StringComparison.OrdinalIgnoreCase))
            return DiagramLayer.Integration;
        if (name.Contains("Common", StringComparison.OrdinalIgnoreCase) || name.Contains("Core", StringComparison.OrdinalIgnoreCase) || name.Contains("Security", StringComparison.OrdinalIgnoreCase) || name.Contains("Contracts", StringComparison.OrdinalIgnoreCase))
            return DiagramLayer.Infrastructure;
        return DiagramLayer.BusinessAndServices;
    }

    private static async Task<List<Fact>> CollectAsync(IFactStore store, EntityType type, CancellationToken ct)
    {
        var list = new List<Fact>();
        await foreach (var f in store.QueryByTypeAsync(type, ct).ConfigureAwait(false))
        {
            list.Add(f);
        }
        return list;
    }
}
