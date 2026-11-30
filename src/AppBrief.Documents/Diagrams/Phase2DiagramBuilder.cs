using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Diagrams;

/// <summary>
/// Deterministically builds Phase 2 DiagramGraph models from Fact Store facts (FR-DGM-01, FR-DGM-04, FR-DGM-05).
/// Complements <see cref="RecoveryDiagramBuilder"/> (SystemContext, ComponentDependency, ERD, ApplicationFlow, DataFlow).
/// </summary>
public static class Phase2DiagramBuilder
{
    private const int MaxNodes = 24;

    public static async Task<DiagramGraph> BuildLayerDiagramAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var types = await CollectAsync(factStore, EntityType.Type, ct).ConfigureAwait(false);
        var layers = new[]
        {
            ("Presentation", DiagramLayer.Presentation),
            ("Business", DiagramLayer.BusinessAndServices),
            ("DataAccess", DiagramLayer.Data),
            ("Integration", DiagramLayer.Integration),
            ("Infrastructure", DiagramLayer.Infrastructure)
        };

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        foreach (var (name, layer) in layers)
        {
            var count = types.Count(t => t.DisplayDataJson?.Contains(name, StringComparison.OrdinalIgnoreCase) == true);
            var id = EntityIdGenerator.Compute(EntityType.Module, $"layer:{name}");
            nodes.Add(new DiagramNode(id, $"{name} ({count} types)", layer));
        }

        for (int i = 0; i < nodes.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(nodes[i].Id, nodes[i + 1].Id, "depends on"));
        }

        return Graph($"{projectName} — Layer Architecture", "Architectural layers and dependency flow.", DiagramDirection.TopToBottom, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildContainerViewAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var projects = await CollectAsync(factStore, EntityType.Project, ct).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, ct).ConfigureAwait(false);
        var integrations = await CollectAsync(factStore, EntityType.Integration, ct).ConfigureAwait(false);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();

        foreach (var p in projects.Take(12))
        {
            nodes.Add(new DiagramNode(p.Id, p.Name, DiagramLayer.BusinessAndServices));
        }

        if (tables.Count > 0 && nodes.Count < MaxNodes)
        {
            var dbId = EntityIdGenerator.Compute(EntityType.Table, "container:sqldb");
            nodes.Add(new DiagramNode(dbId, $"SQL Database ({tables.Count} tables)", DiagramLayer.Data));
            if (nodes.Count > 1) edges.Add(new DiagramEdge(nodes[0].Id, dbId, "SQL"));
        }

        foreach (var ext in integrations.Where(i => !i.NaturalKey.Contains(":data:", StringComparison.Ordinal)).Take(MaxNodes - nodes.Count))
        {
            nodes.Add(new DiagramNode(ext.Id, ext.Name, DiagramLayer.Integration));
            if (nodes.Count > 1) edges.Add(new DiagramEdge(nodes[0].Id, ext.Id, "calls"));
        }

        return Graph($"{projectName} — Container View", "Applications, services, databases, and external containers.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildDeploymentViewAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var configs = await CollectAsync(factStore, EntityType.ConfigurationSetting, ct).ConfigureAwait(false);
        var nodes = new List<DiagramNode>
        {
            new(EntityIdGenerator.Compute(EntityType.Project, $"deploy:{projectName}"), $"{projectName} Host", DiagramLayer.Infrastructure)
        };
        var edges = new List<DiagramEdge>();

        foreach (var cfg in configs.Where(c => c.NaturalKey.Contains("connection", StringComparison.OrdinalIgnoreCase) || c.NaturalKey.Contains("endpoint", StringComparison.OrdinalIgnoreCase)).Take(8))
        {
            nodes.Add(new DiagramNode(cfg.Id, cfg.Name, DiagramLayer.Integration));
            edges.Add(new DiagramEdge(nodes[0].Id, cfg.Id, "configured"));
        }

        return Graph($"{projectName} — Deployment View", "Deployment hosts and configured external endpoints.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildFeatureTreeAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var features = await CollectAsync(factStore, EntityType.Feature, ct).ConfigureAwait(false);
        var rootId = EntityIdGenerator.Compute(EntityType.Project, $"ftree:{projectName}");
        var nodes = new List<DiagramNode> { new(rootId, projectName, DiagramLayer.BusinessAndServices) };
        var edges = new List<DiagramEdge>();

        foreach (var f in features.Take(MaxNodes - 1))
        {
            nodes.Add(new DiagramNode(f.Id, f.Name, DiagramLayer.Presentation));
            edges.Add(new DiagramEdge(rootId, f.Id, "exposes"));
        }

        return Graph($"{projectName} — Feature Tree", "Derived application features and entry points.", DiagramDirection.TopToBottom, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildScreenNavigationAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var pages = await CollectAsync(factStore, EntityType.Page, ct).ConfigureAwait(false);
        var routes = await CollectAsync(factStore, EntityType.Route, ct).ConfigureAwait(false);
        var items = pages.Concat(routes).Take(MaxNodes).ToList();
        var nodes = items.Select(p => new DiagramNode(p.Id, p.Name, DiagramLayer.Presentation)).ToList();
        var edges = new List<DiagramEdge>();

        for (int i = 0; i < nodes.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(nodes[i].Id, nodes[i + 1].Id, "navigates", IsDashed: true));
        }

        return Graph($"{projectName} — Screen Navigation", "Pages and route transitions.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildUseCaseDiagramAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var roles = await CollectAsync(factStore, EntityType.Role, ct).ConfigureAwait(false);
        var features = await CollectAsync(factStore, EntityType.Feature, ct).ConfigureAwait(false);

        var actorNodes = roles.Take(5).Select(r => new DiagramNode(r.Id, r.Name, DiagramLayer.Presentation)).ToList();
        if (actorNodes.Count == 0)
        {
            actorNodes.Add(new DiagramNode(EntityIdGenerator.Compute(EntityType.Role, "uc:user"), "Application User", DiagramLayer.Presentation));
        }

        var useCaseNodes = features.Take(MaxNodes - actorNodes.Count).Select(f => new DiagramNode(f.Id, f.Name, DiagramLayer.BusinessAndServices)).ToList();
        var nodes = actorNodes.Concat(useCaseNodes).ToList();
        var edges = new List<DiagramEdge>();

        foreach (var uc in useCaseNodes)
        {
            edges.Add(new DiagramEdge(actorNodes[0].Id, uc.Id, "executes"));
        }

        return Graph($"{projectName} — Use Case Diagram", "Actors and entry-point use cases.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildStateDiagramAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var rules = await CollectAsync(factStore, EntityType.Rule, ct).ConfigureAwait(false);
        var nodes = rules.Take(MaxNodes).Select(r => new DiagramNode(r.Id, r.Name, DiagramLayer.BusinessAndServices)).ToList();
        var edges = new List<DiagramEdge>();
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(nodes[i].Id, nodes[i + 1].Id, "next"));
        }

        return Graph($"{projectName} — State Transitions", "Rule-guarded state transitions.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildClassDiagramAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var types = await CollectAsync(factStore, EntityType.Type, ct).ConfigureAwait(false);
        var nodes = types.Take(MaxNodes).Select(t => new DiagramNode(t.Id, t.Name, DiagramLayer.BusinessAndServices)).ToList();
        var edges = new List<DiagramEdge>();
        var idSet = nodes.Select(n => n.Id).ToHashSet();

        foreach (var t in types.Take(MaxNodes))
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(t.Id, null, ct).ConfigureAwait(false))
            {
                if (idSet.Contains(rel.TargetId) && rel.SourceId != rel.TargetId)
                {
                    edges.Add(new DiagramEdge(rel.SourceId, rel.TargetId, rel.RelationshipType));
                }
            }
        }

        return Graph($"{projectName} — Class Diagram", "Core types and inheritance/interface relationships.", DiagramDirection.TopToBottom, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildSequenceDiagramAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var members = await CollectAsync(factStore, EntityType.Member, ct).ConfigureAwait(false);
        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var added = new HashSet<EntityId>();

        foreach (var m in members.Take(MaxNodes))
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(m.Id, "Calls", ct).ConfigureAwait(false))
            {
                if (nodes.Count >= MaxNodes) break;
                if (added.Add(m.Id)) nodes.Add(new DiagramNode(m.Id, m.Name, DiagramLayer.Presentation));
                var target = members.FirstOrDefault(x => x.Id == rel.TargetId);
                if (target is not null && added.Add(target.Id))
                {
                    nodes.Add(new DiagramNode(target.Id, target.Name, DiagramLayer.BusinessAndServices));
                }
                if (added.Contains(m.Id) && added.Contains(rel.TargetId) && m.Id != rel.TargetId)
                {
                    edges.Add(new DiagramEdge(m.Id, rel.TargetId, "calls"));
                }
            }
        }

        return Graph($"{projectName} — Sequence Diagram", "Call sequence across entry points, services, and data access.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildLogicFlowchartAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var rules = await CollectAsync(factStore, EntityType.Rule, ct).ConfigureAwait(false);
        var nodes = rules.Take(MaxNodes).Select(r => new DiagramNode(r.Id, r.Name, DiagramLayer.Infrastructure)).ToList();
        var edges = new List<DiagramEdge>();
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(nodes[i].Id, nodes[i + 1].Id, "then"));
        }

        return Graph($"{projectName} — Logic Flowchart", "Decision and validation flow across extracted rules.", DiagramDirection.TopToBottom, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildTechnologyStackMapAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var projects = await CollectAsync(factStore, EntityType.Project, ct).ConfigureAwait(false);
        var configs = await CollectAsync(factStore, EntityType.ConfigurationSetting, ct).ConfigureAwait(false);
        var nodes = projects.Take(12).Select(p => new DiagramNode(p.Id, p.Name, DiagramLayer.BusinessAndServices))
            .Concat(configs.Take(12).Select(c => new DiagramNode(c.Id, c.Name, DiagramLayer.Infrastructure)))
            .ToList();
        return Graph($"{projectName} — Technology Stack Map", "Detected projects, frameworks, and configuration stacks.", DiagramDirection.LeftToRight, nodes, Array.Empty<DiagramEdge>());
    }

    public static async Task<DiagramGraph> BuildDatabaseSubjectAreaErdAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var tables = await CollectAsync(factStore, EntityType.Table, ct).ConfigureAwait(false);
        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>();
        var areaIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in tables.Take(MaxNodes))
        {
            var area = t.Name.Contains('.', StringComparison.Ordinal) ? t.Name.Split('.')[0] : "dbo";
            if (areaIds.Add(area))
            {
                groups.Add(new DiagramGroup(area, $"Subject Area: {area}", DiagramLayer.Data));
            }
            nodes.Add(new DiagramNode(t.Id, t.Name, DiagramLayer.Data, area));
        }

        foreach (var t in tables.Take(MaxNodes))
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(t.Id, null, ct).ConfigureAwait(false))
            {
                if (string.Equals(rel.RelationshipType, "References", StringComparison.Ordinal)
                    && nodes.Any(n => n.Id == rel.TargetId) && t.Id != rel.TargetId)
                {
                    edges.Add(new DiagramEdge(t.Id, rel.TargetId, "FK"));
                }
            }
        }

        return new DiagramGraph($"{projectName} — ERD by Subject Area", "Tables grouped by subject area and foreign-key links.", "Subject area ERD.", nodes, edges, groups, DiagramDirection.LeftToRight, LayoutMode.Layered);
    }

    public static async Task<DiagramGraph> BuildObjectDependencyAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var procs = await CollectAsync(factStore, EntityType.Procedure, ct).ConfigureAwait(false);
        var views = await CollectAsync(factStore, EntityType.View, ct).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, ct).ConfigureAwait(false);
        var tableIds = tables.Select(t => t.Id).ToHashSet();
        var nodes = procs.Concat(views).Take(12).Select(o => new DiagramNode(o.Id, o.Name, DiagramLayer.BusinessAndServices)).ToList();
        var added = nodes.Select(n => n.Id).ToHashSet();
        var edges = new List<DiagramEdge>();

        foreach (var obj in procs.Concat(views).Take(12))
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(obj.Id, null, ct).ConfigureAwait(false))
            {
                if (tableIds.Contains(rel.TargetId) && added.Count < MaxNodes)
                {
                    if (added.Add(rel.TargetId))
                    {
                        var tgt = tables.First(t => t.Id == rel.TargetId);
                        nodes.Add(new DiagramNode(tgt.Id, tgt.Name, DiagramLayer.Data));
                    }
                    edges.Add(new DiagramEdge(obj.Id, rel.TargetId, rel.RelationshipType));
                }
            }
        }

        return Graph($"{projectName} — Database Object Dependency", "Views and stored procedures mapped to referenced tables.", DiagramDirection.LeftToRight, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildModuleMapAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var features = await CollectAsync(factStore, EntityType.Feature, ct).ConfigureAwait(false);
        var types = await CollectAsync(factStore, EntityType.Type, ct).ConfigureAwait(false);
        var nodes = features.Take(12).Select(f => new DiagramNode(f.Id, f.Name, DiagramLayer.Presentation))
            .Concat(types.Take(12).Select(t => new DiagramNode(t.Id, t.Name, DiagramLayer.BusinessAndServices)))
            .ToList();
        return Graph($"{projectName} — Module Map", "Functional modules and core type clusters.", DiagramDirection.LeftToRight, nodes, Array.Empty<DiagramEdge>());
    }

    private static DiagramGraph Graph(
        string title,
        string caption,
        DiagramDirection direction,
        IReadOnlyList<DiagramNode> nodes,
        IReadOnlyList<DiagramEdge> edges) =>
        new(title, caption, caption, nodes, edges, Array.Empty<DiagramGroup>(), direction, LayoutMode.Layered);

    private static async Task<List<Fact>> CollectAsync(IFactStore factStore, EntityType type, CancellationToken ct)
    {
        var list = new List<Fact>();
        await foreach (var fact in factStore.QueryByTypeAsync(type, ct).ConfigureAwait(false))
        {
            list.Add(fact);
        }
        list.Sort((a, b) => string.Compare(a.NaturalKey, b.NaturalKey, StringComparison.Ordinal));
        return list;
    }
}
