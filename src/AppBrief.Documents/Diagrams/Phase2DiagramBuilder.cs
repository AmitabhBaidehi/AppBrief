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
        var projects = await CollectAsync(factStore, EntityType.Project, ct).ConfigureAwait(false);
        var integrations = await CollectAsync(factStore, EntityType.Integration, ct).ConfigureAwait(false);
        var layers = new[]
        {
            ("Presentation", DiagramLayer.Presentation),
            ("Business", DiagramLayer.BusinessAndServices),
            ("DataAccess", DiagramLayer.Data),
            ("Integration", DiagramLayer.Integration),
            ("Infrastructure", DiagramLayer.Infrastructure)
        };

        var nodes = new List<DiagramNode>();
        var layerNodeByName = new Dictionary<string, DiagramNode>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, layer) in layers)
        {
            var count = types.Count(t => InferLayerName(t) == name);
            if (count == 0) continue;
            var id = EntityIdGenerator.Compute(EntityType.Module, $"layer:{name}");
            var node = new DiagramNode(id, $"{name} ({count} types)", layer);
            nodes.Add(node);
            layerNodeByName[name] = node;
        }

        if (nodes.Count == 0 && projects.Count > 0)
        {
            foreach (var p in projects)
            {
                var name = InferProjectLayerName(p.Name);
                if (layerNodeByName.ContainsKey(name)) continue;
                var layer = layers.First(l => l.Item1 == name).Item2;
                var id = EntityIdGenerator.Compute(EntityType.Module, $"layer:{name}");
                var node = new DiagramNode(id, name, layer);
                nodes.Add(node);
                layerNodeByName[name] = node;
            }
        }

        var edges = new List<DiagramEdge>();
        var edgeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var projectById = projects.ToDictionary(p => p.Id);

        foreach (var proj in projects)
        {
            var srcLayer = InferProjectLayerName(proj.Name);
            if (!layerNodeByName.TryGetValue(srcLayer, out var srcNode)) continue;
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(proj.Id, "References", ct).ConfigureAwait(false))
            {
                if (!projectById.TryGetValue(rel.TargetId, out var targetProj)) continue;
                var dstLayer = InferProjectLayerName(targetProj.Name);
                if (string.Equals(srcLayer, dstLayer, StringComparison.OrdinalIgnoreCase)) continue;
                if (!layerNodeByName.TryGetValue(dstLayer, out var dstNode)) continue;
                var key = $"{srcLayer}->{dstLayer}:depends";
                if (edgeKeys.Add(key))
                {
                    edges.Add(new DiagramEdge(srcNode.Id, dstNode.Id, "depends on"));
                }
            }
        }

        if (integrations.Any(IsDirectWebSqlIntegration))
        {
            if (!layerNodeByName.TryGetValue("Presentation", out var presNode))
            {
                presNode = new DiagramNode(EntityIdGenerator.Compute(EntityType.Module, "layer:Presentation"), "Presentation", DiagramLayer.Presentation);
                nodes.Insert(0, presNode);
                layerNodeByName["Presentation"] = presNode;
            }
            if (!layerNodeByName.TryGetValue("DataAccess", out var dataNode))
            {
                dataNode = new DiagramNode(EntityIdGenerator.Compute(EntityType.Module, "layer:DataAccess"), "DataAccess (SQL)", DiagramLayer.Data);
                nodes.Add(dataNode);
                layerNodeByName["DataAccess"] = dataNode;
            }
            if (edgeKeys.Add("Presentation->DataAccess:direct-sql"))
            {
                edges.Add(new DiagramEdge(presNode.Id, dataNode.Id, "presentation -> data (direct SQL)", IsDashed: true));
            }
        }

        return Graph($"{projectName} — Layer Architecture", "Architectural layers and verified dependency flow.", DiagramDirection.TopToBottom, nodes, edges);
    }

    public static async Task<DiagramGraph> BuildContainerViewAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var projects = await CollectAsync(factStore, EntityType.Project, ct).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, ct).ConfigureAwait(false);
        var integrations = await CollectAsync(factStore, EntityType.Integration, ct).ConfigureAwait(false);
        var services = await CollectAsync(factStore, EntityType.ServiceOperation, ct).ConfigureAwait(false);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("apps", "Application Containers", DiagramLayer.BusinessAndServices),
            new("data", "Data Stores", DiagramLayer.Data),
            new("external", "External Services & Integrations", DiagramLayer.Integration)
        };
        var containerNodes = new Dictionary<string, DiagramNode>(StringComparer.OrdinalIgnoreCase);
        var edgeCounts = new Dictionary<(EntityId Source, EntityId Target, string Kind), int>();

        var appProjects = projects.Take(6).ToList();
        foreach (var p in appProjects)
        {
            var layer = InferProjectLayerName(p.Name) == "Presentation" ? DiagramLayer.Presentation : DiagramLayer.BusinessAndServices;
            var node = new DiagramNode(p.Id, p.Name, layer, "apps");
            nodes.Add(node);
            containerNodes[$"proj:{p.Name}"] = node;
        }

        var primaryApp = appProjects.FirstOrDefault(p => InferProjectLayerName(p.Name) == "Presentation") ?? appProjects.FirstOrDefault();
        var rootAppId = primaryApp?.Id ?? EntityIdGenerator.Compute(EntityType.Project, $"container:{projectName}");
        if (primaryApp is null)
        {
            nodes.Add(new DiagramNode(rootAppId, projectName, DiagramLayer.BusinessAndServices, "apps"));
        }

        DiagramNode GetOrCreateContainer(string key, string label, DiagramLayer layer, string groupId)
        {
            if (containerNodes.TryGetValue(key, out var existing)) return existing;
            var id = EntityIdGenerator.Compute(EntityType.Integration, $"container:{key}");
            var created = new DiagramNode(id, label, layer, groupId);
            containerNodes[key] = created;
            nodes.Add(created);
            return created;
        }

        void RecordEdge(EntityId source, EntityId target, string kind)
        {
            var k = (source, target, kind);
            edgeCounts[k] = edgeCounts.TryGetValue(k, out var c) ? c + 1 : 1;
        }

        var sqlCalls = integrations.Count(i => i.NaturalKey.Contains(":data:", StringComparison.OrdinalIgnoreCase)
            || i.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase));
        if (tables.Count > 0 || sqlCalls > 0)
        {
            var dbLabel = tables.Count > 0 ? $"SQL Database ({tables.Count} tables)" : "SQL Database";
            var dbNode = GetOrCreateContainer("sqldb", dbLabel, DiagramLayer.Data, "data");
            var sourceNode = appProjects.FirstOrDefault(p => IsWebProject(p.Name)) ?? primaryApp;
            var srcId = sourceNode?.Id ?? rootAppId;
            edgeCounts[(srcId, dbNode.Id, "SQL")] = sqlCalls > 0 ? sqlCalls : 1;
        }

        foreach (var ext in integrations)
        {
            if (ext.NaturalKey.Contains(":data:", StringComparison.OrdinalIgnoreCase)
                || ext.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var (containerKey, containerLabel, kind) = ClassifyExternalContainer(ext.Name);
            var targetNode = GetOrCreateContainer(containerKey, containerLabel, DiagramLayer.Integration, "external");
            var srcProj = ResolveSourceProject(ext, appProjects) ?? primaryApp;
            RecordEdge(srcProj?.Id ?? rootAppId, targetNode.Id, kind);
        }

        if (services.Count > 0)
        {
            var svcGroups = services.GroupBy(s => ExtractServiceContainerName(s.Name), StringComparer.OrdinalIgnoreCase);
            foreach (var grp in svcGroups)
            {
                var svcNode = GetOrCreateContainer($"svc:{grp.Key}", grp.Key, DiagramLayer.Integration, "external");
                edgeCounts[(rootAppId, svcNode.Id, "service")] = grp.Count();
            }
        }

        foreach (var ((src, dst, kind), count) in edgeCounts.OrderBy(e => e.Key.Kind, StringComparer.Ordinal).ThenBy(e => e.Value))
        {
            var label = count > 1 ? $"{kind} ({count} calls)" : $"{kind} (1 call)";
            edges.Add(new DiagramEdge(src, dst, label));
        }

        return new DiagramGraph(
            $"{projectName} — Container View",
            "Applications, services, databases, and external containers.",
            "Applications, services, databases, and external containers.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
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
        var pages = await BuildClassDiagramPagesAsync(factStore, projectName, ct).ConfigureAwait(false);
        return pages.Count > 0
            ? pages[0]
            : Graph($"{projectName} — DTO Catalogue", "Extracted data transfer and model types.", DiagramDirection.TopToBottom, Array.Empty<DiagramNode>(), Array.Empty<DiagramEdge>());
    }

    public static async Task<IReadOnlyList<DiagramGraph>> BuildClassDiagramPagesAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var types = await CollectAsync(factStore, EntityType.Type, ct).ConfigureAwait(false);
        if (types.Count == 0) return Array.Empty<DiagramGraph>();

        var members = await CollectAsync(factStore, EntityType.Member, ct).ConfigureAwait(false);
        var allEdges = new List<DiagramEdge>();
        var allIdSet = types.Select(t => t.Id).ToHashSet();

        foreach (var t in types)
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(t.Id, null, ct).ConfigureAwait(false))
            {
                if (allIdSet.Contains(rel.TargetId) && rel.SourceId != rel.TargetId)
                {
                    allEdges.Add(new DiagramEdge(rel.SourceId, rel.TargetId, rel.RelationshipType));
                }
            }
        }

        var isDtoCatalogue = allEdges.Count == 0 && members.Count == 0;
        var baseTitle = isDtoCatalogue ? $"{projectName} — DTO Catalogue" : $"{projectName} — Class Diagram";
        var baseCaption = isDtoCatalogue
            ? "Extracted data transfer and model types."
            : "Core types and inheritance/interface relationships.";

        const int pageSize = 12;
        const int rowSize = 4;
        var chunks = types.Chunk(pageSize).ToArray();
        var result = new List<DiagramGraph>(chunks.Length);

        for (var p = 0; p < chunks.Length; p++)
        {
            var chunk = chunks[p];
            var chunkIds = chunk.Select(t => t.Id).ToHashSet();
            var pageEdges = allEdges.Where(e => chunkIds.Contains(e.SourceId) && chunkIds.Contains(e.TargetId)).ToList();
            var groups = new List<DiagramGroup>();
            var nodes = new List<DiagramNode>(chunk.Length);

            var rows = chunk.Chunk(rowSize).ToArray();
            for (var r = 0; r < rows.Length; r++)
            {
                var groupId = $"row-{r + 1}";
                groups.Add(new DiagramGroup(groupId, $"Row {r + 1}", DiagramLayer.BusinessAndServices));
                foreach (var t in rows[r])
                {
                    nodes.Add(new DiagramNode(t.Id, t.Name, DiagramLayer.BusinessAndServices, groupId));
                }
            }

            var pageSuffix = chunks.Length > 1 ? $" ({p + 1}/{chunks.Length})" : string.Empty;
            var mode = pageEdges.Count == 0 ? LayoutMode.Bands : LayoutMode.Layered;
            result.Add(new DiagramGraph(
                baseTitle + pageSuffix,
                baseCaption + pageSuffix,
                baseCaption + pageSuffix,
                nodes,
                pageEdges,
                groups,
                DiagramDirection.TopToBottom,
                mode));
        }

        return result;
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
        var pages = await BuildLogicFlowchartPagesAsync(factStore, projectName, ct).ConfigureAwait(false);
        return pages.Count > 0
            ? pages[0]
            : Graph($"{projectName} — Logic Flowchart", "Decision and validation flow across extracted rules.", DiagramDirection.TopToBottom, Array.Empty<DiagramNode>(), Array.Empty<DiagramEdge>());
    }

    public static async Task<IReadOnlyList<DiagramGraph>> BuildLogicFlowchartPagesAsync(IFactStore factStore, string projectName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        var rules = await CollectAsync(factStore, EntityType.Rule, ct).ConfigureAwait(false);
        if (rules.Count == 0) return Array.Empty<DiagramGraph>();

        var grouped = rules
            .GroupBy(ExtractRuleGroupName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        const int maxRulesPerPage = 6;
        var rawPages = new List<(string GroupName, Fact[] Rules)>();
        foreach (var grp in grouped)
        {
            foreach (var chunk in grp.Chunk(maxRulesPerPage))
            {
                rawPages.Add((grp.Key, chunk));
            }
        }

        var result = new List<DiagramGraph>(rawPages.Count);
        for (var i = 0; i < rawPages.Count; i++)
        {
            var (groupName, chunk) = rawPages[i];
            var nodes = new List<DiagramNode>();
            var edges = new List<DiagramEdge>();
            EntityId? previousChainNode = null;

            for (var r = 0; r < chunk.Length; r++)
            {
                var rule = chunk[r];
                var (conditionLabel, yesLabel, noLabel) = ExtractRuleBranches(rule);
                var condNodeId = rule.Id;
                nodes.Add(new DiagramNode(condNodeId, conditionLabel, DiagramLayer.BusinessAndServices));

                if (previousChainNode is { } prev)
                {
                    edges.Add(new DiagramEdge(prev, condNodeId, "next"));
                }

                if (yesLabel is not null)
                {
                    var yesId = EntityIdGenerator.Compute(EntityType.Rule, $"flow-yes:{rule.Id.Value}");
                    nodes.Add(new DiagramNode(yesId, yesLabel, DiagramLayer.Infrastructure));
                    edges.Add(new DiagramEdge(condNodeId, yesId, "Yes"));
                }

                if (noLabel is not null)
                {
                    var noId = EntityIdGenerator.Compute(EntityType.Rule, $"flow-no:{rule.Id.Value}");
                    nodes.Add(new DiagramNode(noId, noLabel, DiagramLayer.Infrastructure));
                    edges.Add(new DiagramEdge(condNodeId, noId, "No", IsDashed: true));
                }

                previousChainNode = condNodeId;
            }

            var pageSuffix = rawPages.Count > 1 ? $" ({i + 1}/{rawPages.Count})" : string.Empty;
            var caption = $"Use case / method: {groupName}{pageSuffix}";
            result.Add(Graph(
                $"{projectName} — Logic Flowchart: {groupName}{pageSuffix}",
                caption,
                DiagramDirection.TopToBottom,
                nodes,
                edges));
        }

        return result;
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

    public static string InferTypeLayerName(Fact typeFact) => InferLayerName(typeFact);

    private static string InferLayerName(Fact typeFact)
    {
        var text = (typeFact.DisplayDataJson ?? string.Empty) + " " + typeFact.NaturalKey + " " + (typeFact.Location.FilePath ?? string.Empty);
        if (text.Contains("Presentation", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".Web", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".aspx", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Controller", StringComparison.OrdinalIgnoreCase))
        {
            return "Presentation";
        }
        if (text.Contains("DataAccess", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".Data", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Repository", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Dao", StringComparison.OrdinalIgnoreCase))
        {
            return "DataAccess";
        }
        if (text.Contains("Integration", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Client", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".asmx", StringComparison.OrdinalIgnoreCase))
        {
            return "Integration";
        }
        if (text.Contains("Infrastructure", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Logging", StringComparison.OrdinalIgnoreCase)
            || text.Contains("Security", StringComparison.OrdinalIgnoreCase))
        {
            return "Infrastructure";
        }
        return "Business";
    }

    private static string InferProjectLayerName(string projectName)
    {
        if (IsWebProject(projectName)) return "Presentation";
        if (projectName.Contains("Data", StringComparison.OrdinalIgnoreCase) || projectName.Contains("Dal", StringComparison.OrdinalIgnoreCase)) return "DataAccess";
        if (projectName.Contains("Integration", StringComparison.OrdinalIgnoreCase) || projectName.Contains("Service", StringComparison.OrdinalIgnoreCase)) return "Integration";
        if (projectName.Contains("Infra", StringComparison.OrdinalIgnoreCase) || projectName.Contains("Core", StringComparison.OrdinalIgnoreCase) || projectName.Contains("Common", StringComparison.OrdinalIgnoreCase)) return "Infrastructure";
        return "Business";
    }

    private static bool IsWebProject(string name) =>
        name.Contains("Web", StringComparison.OrdinalIgnoreCase)
        || name.Contains("UI", StringComparison.OrdinalIgnoreCase)
        || name.Contains("Portal", StringComparison.OrdinalIgnoreCase)
        || name.Contains("Site", StringComparison.OrdinalIgnoreCase);

    private static bool IsDirectWebSqlIntegration(Fact integration)
    {
        if (!integration.NaturalKey.Contains(":data:", StringComparison.OrdinalIgnoreCase)
            && !integration.Name.Contains("Sql", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        var path = integration.Location.FilePath ?? string.Empty;
        return path.EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase)
            || IsWebProject(path)
            || IsWebProject(integration.NaturalKey);
    }

    private static (string Key, string Label, string Kind) ClassifyExternalContainer(string name)
    {
        if (name.Contains("Smtp", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Mail", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Email", StringComparison.OrdinalIgnoreCase))
        {
            return ("smtp", "SMTP / Mail", "SMTP");
        }
        if (name.Contains("File", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Share", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Storage", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Upload", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Directory", StringComparison.OrdinalIgnoreCase))
        {
            return ("fileshare", "File Share / Storage", "file I/O");
        }
        if (name.Contains("ChatBot", StringComparison.OrdinalIgnoreCase))
        {
            return ("chatbot", "ChatBot Service", "service");
        }
        var normalized = name.Split(':', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? name;
        if (normalized.Length > 36) normalized = normalized[..36];
        return ($"ext:{normalized}", normalized, "calls");
    }

    private static Fact? ResolveSourceProject(Fact integration, List<Fact> appProjects)
    {
        var projPrefix = integration.NaturalKey.Split(':', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(projPrefix))
        {
            var match = appProjects.FirstOrDefault(p => p.Name.Equals(projPrefix, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }
        var path = integration.Location.FilePath ?? string.Empty;
        return appProjects.FirstOrDefault(p => path.Contains(p.Name, StringComparison.OrdinalIgnoreCase));
    }

    private static string ExtractServiceContainerName(string serviceName)
    {
        if (serviceName.Contains("ChatBot", StringComparison.OrdinalIgnoreCase)) return "ChatBot Service";
        var dot = serviceName.IndexOf('.', StringComparison.Ordinal);
        return dot > 0 ? serviceName[..dot] : serviceName;
    }

    private static string ExtractRuleGroupName(Fact rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(rule.DisplayDataJson);
                if (doc.RootElement.TryGetProperty("ContainingMember", out var memberProp)
                    && memberProp.ValueKind == System.Text.Json.JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(memberProp.GetString()))
                {
                    return memberProp.GetString()!;
                }
            }
            catch (System.Text.Json.JsonException)
            {
                // Fall back to NaturalKey parsing below.
            }
        }

        var parts = rule.NaturalKey.Split(':', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 5) return parts[^1];
        if (!string.IsNullOrWhiteSpace(rule.Location.FilePath)) return Path.GetFileNameWithoutExtension(rule.Location.FilePath);
        return "Business Rules";
    }

    private static (string Condition, string? YesOutcome, string? NoOutcome) ExtractRuleBranches(Fact rule)
    {
        var text = rule.Name;
        var arrowIdx = text.IndexOf("->", StringComparison.Ordinal);
        if (arrowIdx > 0)
        {
            var cond = text[..arrowIdx].Trim();
            var outcome = text[(arrowIdx + 2)..].Trim();
            string? noOutcome = null;
            if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(rule.DisplayDataJson);
                    if (doc.RootElement.TryGetProperty("ElseOutcome", out var elseProp)
                        && elseProp.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        noOutcome = elseProp.GetString();
                    }
                }
                catch (System.Text.Json.JsonException)
                {
                    // Ignore malformed DisplayDataJson.
                }
            }
            noOutcome ??= "Continue / Skip";
            return (cond, outcome, noOutcome);
        }

        return (text, null, null);
    }
}
