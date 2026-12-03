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
            .Where(n => !IsRawSqlIntegration(n))
            .Select(SanitizeDiagramLabel)
            .Where(n => n.Length > 0)
            .Select(n => n.Length > 40 ? n[..40] : n)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n, StringComparer.Ordinal)
            .Take(Math.Min(8, Math.Max(0, MaxNodes - nodes.Count)));

        foreach (var ext in extItems)
        {
            var extId = EntityIdGenerator.Compute(EntityType.Integration, $"ctx-ext:{ext}");
            nodes.Add(new DiagramNode(extId, ext, DiagramLayer.Integration, "external"));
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

    private static readonly char[] WhitespaceSeparators = ['\r', '\n', '\t'];

    /// <summary>
    /// Builds G01 (Database ERD) showing core tables and foreign-key / object relationships.
    /// </summary>
    public static async Task<DiagramGraph> BuildDatabaseErdAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var tables = await CollectAsync(factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);
        var views = await CollectAsync(factStore, EntityType.View, cancellationToken).ConfigureAwait(false);
        var procedures = await CollectAsync(factStore, EntityType.Procedure, cancellationToken).ConfigureAwait(false);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("tables", "Core Tables", DiagramLayer.Data),
            new("programmability", "Views & Procedures", DiagramLayer.BusinessAndServices)
        };

        // Prioritize tables that participate in FK references so the ERD shows connected entities first.
        var fkScores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in tables)
        {
            fkScores[t.NaturalKey] = 0;
        }
        foreach (var t in tables)
        {
            if (string.IsNullOrWhiteSpace(t.DisplayDataJson))
            {
                continue;
            }

            foreach (var other in tables)
            {
                if (ReferenceEquals(t, other))
                {
                    continue;
                }

                var shortOther = other.Name.Contains('.', StringComparison.Ordinal)
                    ? other.Name[(other.Name.LastIndexOf('.') + 1)..]
                    : other.Name;
                if (shortOther.Length >= 3 && t.DisplayDataJson.Contains(shortOther, StringComparison.OrdinalIgnoreCase))
                {
                    fkScores[t.NaturalKey]++;
                    fkScores[other.NaturalKey]++;
                }
            }
        }

        var selectedTables = tables
            .OrderByDescending(t => fkScores.GetValueOrDefault(t.NaturalKey))
            .ThenBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Take(12)
            .ToList();

        var tableIdByKey = new Dictionary<string, EntityId>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in selectedTables)
        {
            var label = SanitizeDiagramLabel(table.Name);
            var id = EntityIdGenerator.Compute(EntityType.Table, $"erd:{table.NaturalKey}");
            nodes.Add(new DiagramNode(id, label, DiagramLayer.Data, "tables"));
            tableIdByKey[table.NaturalKey] = id;
            tableIdByKey[table.Name] = id;
        }

        // Link FK references if DisplayDataJson mentions referenced tables, otherwise connect views/SPs to matching tables.
        foreach (var table in selectedTables)
        {
            if (string.IsNullOrWhiteSpace(table.DisplayDataJson))
            {
                continue;
            }

            var sourceId = tableIdByKey[table.NaturalKey];
            foreach (var other in selectedTables)
            {
                if (ReferenceEquals(table, other))
                {
                    continue;
                }

                var shortOther = other.Name.Contains('.', StringComparison.Ordinal)
                    ? other.Name[(other.Name.LastIndexOf('.') + 1)..]
                    : other.Name;
                if (shortOther.Length >= 3 && table.DisplayDataJson.Contains(shortOther, StringComparison.OrdinalIgnoreCase))
                {
                    edges.Add(new DiagramEdge(sourceId, tableIdByKey[other.NaturalKey], "FK"));
                    if (edges.Count >= 18)
                    {
                        break;
                    }
                }
            }
        }

        foreach (var proc in procedures.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Take(6))
        {
            var procId = EntityIdGenerator.Compute(EntityType.Procedure, $"erd-sp:{proc.NaturalKey}");
            nodes.Add(new DiagramNode(procId, SanitizeDiagramLabel(proc.Name), DiagramLayer.BusinessAndServices, "programmability"));
            if (selectedTables.Count > 0)
            {
                var matched = selectedTables.FirstOrDefault(t =>
                    proc.Name.Contains(t.Name.Split('.').Last(), StringComparison.OrdinalIgnoreCase))
                    ?? selectedTables[0];
                edges.Add(new DiagramEdge(procId, tableIdByKey[matched.NaturalKey], "queries", IsDashed: true));
            }
        }

        foreach (var view in views.OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).Take(4))
        {
            var viewId = EntityIdGenerator.Compute(EntityType.View, $"erd-vw:{view.NaturalKey}");
            nodes.Add(new DiagramNode(viewId, SanitizeDiagramLabel(view.Name), DiagramLayer.BusinessAndServices, "programmability"));
            if (selectedTables.Count > 0)
            {
                edges.Add(new DiagramEdge(viewId, tableIdByKey[selectedTables[0].NaturalKey], "reads", IsDashed: true));
            }
        }

        return new DiagramGraph(
            $"{projectName} — Database ERD (G01)",
            $"Core database tables ({tables.Count} total), views ({views.Count}), and procedures ({procedures.Count}).",
            $"Entity-relationship overview for {projectName} showing {nodes.Count} database objects and {edges.Count} relationships.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }

    /// <summary>
    /// Builds G04 (System Architecture &amp; Request Flow) from clean UI/entry points through domain-matched services to repositories and data stores.
    /// </summary>
    public static async Task<DiagramGraph> BuildApplicationFlowAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var routes = await CollectAsync(factStore, EntityType.Route, cancellationToken).ConfigureAwait(false);
        var services = await CollectAsync(factStore, EntityType.ServiceOperation, cancellationToken).ConfigureAwait(false);
        var types = await CollectAsync(factStore, EntityType.Type, cancellationToken).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("entry", "Presentation & Entry Points", DiagramLayer.Presentation),
            new("biz", "Application & Business Services", DiagramLayer.BusinessAndServices),
            new("data", "Data Access & Persistence", DiagramLayer.Data)
        };

        var cleanRoutes = routes
            .Select(r => CleanRouteLabel(r.Name))
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();

        var entryNodes = new List<(string Label, EntityId Id)>();
        foreach (var routeLabel in cleanRoutes)
        {
            var id = EntityIdGenerator.Compute(EntityType.Route, $"flow-entry:{routeLabel}");
            nodes.Add(new DiagramNode(id, Truncate(routeLabel, 32), DiagramLayer.Presentation, "entry"));
            entryNodes.Add((routeLabel, id));
        }

        if (entryNodes.Count == 0)
        {
            var id = EntityIdGenerator.Compute(EntityType.Route, "flow-entry:default");
            nodes.Add(new DiagramNode(id, "Web / UI Entry Points", DiagramLayer.Presentation, "entry"));
            entryNodes.Add(("Web", id));
        }

        var bizNodes = new List<(string Label, EntityId Id)>();
        var serviceTypes = types
            .Where(t => (t.Name.Contains("Service", StringComparison.OrdinalIgnoreCase)
                     || t.Name.Contains("Manager", StringComparison.OrdinalIgnoreCase)
                     || t.Name.Contains("Controller", StringComparison.OrdinalIgnoreCase))
                     && !t.Name.StartsWith('I'))
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();

        foreach (var svc in serviceTypes)
        {
            var label = SanitizeDiagramLabel(svc.Name);
            var id = EntityIdGenerator.Compute(EntityType.Type, $"flow-biz:{svc.NaturalKey}");
            nodes.Add(new DiagramNode(id, Truncate(label, 32), DiagramLayer.BusinessAndServices, "biz"));
            bizNodes.Add((label, id));
        }

        if (bizNodes.Count == 0)
        {
            foreach (var op in services.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Take(4))
            {
                var label = SanitizeDiagramLabel(op.Name);
                var id = EntityIdGenerator.Compute(EntityType.ServiceOperation, $"flow-biz:{op.NaturalKey}");
                nodes.Add(new DiagramNode(id, Truncate(label, 32), DiagramLayer.BusinessAndServices, "biz"));
                bizNodes.Add((label, id));
            }
        }

        if (bizNodes.Count == 0)
        {
            var id = EntityIdGenerator.Compute(EntityType.Type, "flow-biz:core");
            nodes.Add(new DiagramNode(id, $"{projectName} Core Logic", DiagramLayer.BusinessAndServices, "biz"));
            bizNodes.Add((projectName, id));
        }

        var repoNodes = new List<(string Label, EntityId Id)>();
        var repos = types
            .Where(t => (t.Name.Contains("Repository", StringComparison.OrdinalIgnoreCase)
                     || t.Name.Contains("Dao", StringComparison.OrdinalIgnoreCase))
                     && !t.Name.StartsWith('I')
                     && !string.Equals(t.Name, "BaseRepository", StringComparison.OrdinalIgnoreCase))
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();

        foreach (var repo in repos)
        {
            var label = SanitizeDiagramLabel(repo.Name);
            var id = EntityIdGenerator.Compute(EntityType.Type, $"flow-data:{repo.NaturalKey}");
            nodes.Add(new DiagramNode(id, Truncate(label, 32), DiagramLayer.Data, "data"));
            repoNodes.Add((label, id));
        }

        EntityId? dbId = null;
        if (tables.Count > 0)
        {
            dbId = EntityIdGenerator.Compute(EntityType.Table, "flow-data:sqldb");
            nodes.Add(new DiagramNode(dbId.Value, $"SQL Database ({tables.Count} tables)", DiagramLayer.Data, "data"));
            foreach (var repo in repoNodes)
            {
                edges.Add(new DiagramEdge(repo.Id, dbId.Value, "reads/writes"));
            }
        }

        // Domain-matched wiring (e.g. BugForm -> BugService -> BugRepository) instead of arbitrary index modulo.
        var linkedBiz = new HashSet<EntityId>();
        foreach (var entry in entryNodes)
        {
            var target = FindDomainMatch(entry.Label, bizNodes) ?? bizNodes[0];
            edges.Add(new DiagramEdge(entry.Id, target.Id, "invokes"));
            linkedBiz.Add(target.Id);
        }

        // Ensure every service node sits in the middle Business tier by linking unreferenced services from the primary entry node.
        foreach (var biz in bizNodes)
        {
            if (!linkedBiz.Contains(biz.Id))
            {
                edges.Add(new DiagramEdge(entryNodes[0].Id, biz.Id, "invokes"));
            }
        }

        foreach (var biz in bizNodes)
        {
            if (repoNodes.Count > 0)
            {
                var target = FindDomainMatch(biz.Label, repoNodes) ?? repoNodes[0];
                edges.Add(new DiagramEdge(biz.Id, target.Id, "persists"));
            }
            else if (dbId is not null)
            {
                edges.Add(new DiagramEdge(biz.Id, dbId.Value, "persists"));
            }
        }

        return new DiagramGraph(
            $"{projectName} — System Architecture & Flow (G04)",
            "Layered architecture and end-to-end request flow from presentation through services to data.",
            $"Architecture and flow diagram for {projectName} with {nodes.Count} nodes and {edges.Count} connections.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }

    /// <summary>
    /// Builds G05 (Data Flow Diagram / DFD) showing external actors, layered core processes, data stores, and integrations.
    /// </summary>
    public static async Task<DiagramGraph> BuildDataFlowAsync(
        IFactStore factStore,
        string projectName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var roles = await CollectAsync(factStore, EntityType.Role, cancellationToken).ConfigureAwait(false);
        var projects = await CollectAsync(factStore, EntityType.Project, cancellationToken).ConfigureAwait(false);
        var tables = await CollectAsync(factStore, EntityType.Table, cancellationToken).ConfigureAwait(false);
        var integrations = await CollectAsync(factStore, EntityType.Integration, cancellationToken).ConfigureAwait(false);

        var nodes = new List<DiagramNode>();
        var edges = new List<DiagramEdge>();
        var groups = new List<DiagramGroup>
        {
            new("entities", "External Entities", DiagramLayer.Presentation),
            new("processes", "Layered Processes", DiagramLayer.BusinessAndServices),
            new("stores", "Data Stores & External", DiagramLayer.Data)
        };

        var actorIds = new List<EntityId>();
        foreach (var role in roles.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).Take(4))
        {
            var id = EntityIdGenerator.Compute(EntityType.Role, $"dfd-actor:{role.NaturalKey}");
            nodes.Add(new DiagramNode(id, Truncate(SanitizeDiagramLabel(role.Name), 32), DiagramLayer.Presentation, "entities"));
            actorIds.Add(id);
        }

        if (actorIds.Count == 0)
        {
            var id = EntityIdGenerator.Compute(EntityType.Role, "dfd-actor:user");
            nodes.Add(new DiagramNode(id, "End Users", DiagramLayer.Presentation, "entities"));
            actorIds.Add(id);
        }

        // Order processes by architectural tier (Presentation -> Business -> Data), skipping Common/Core from the linear chain.
        var orderedProjects = projects
            .Select(p => (Fact: p, Layer: InferProjectLayer(p.Name)))
            .Where(item => item.Layer != DiagramLayer.Infrastructure)
            .OrderBy(item => item.Layer switch
            {
                DiagramLayer.Presentation => 0,
                DiagramLayer.BusinessAndServices => 1,
                DiagramLayer.Integration => 2,
                DiagramLayer.Data => 3,
                _ => 4
            })
            .ThenBy(item => item.Fact.Name, StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToList();

        var processIds = new List<EntityId>();
        foreach (var item in orderedProjects)
        {
            var id = EntityIdGenerator.Compute(EntityType.Project, $"dfd-proc:{item.Fact.NaturalKey}");
            nodes.Add(new DiagramNode(id, Truncate(SanitizeDiagramLabel(item.Fact.Name), 32), item.Layer, "processes"));
            processIds.Add(id);
        }

        if (processIds.Count == 0)
        {
            var id = EntityIdGenerator.Compute(EntityType.Project, "dfd-proc:system");
            nodes.Add(new DiagramNode(id, projectName, DiagramLayer.BusinessAndServices, "processes"));
            processIds.Add(id);
        }

        var storeIds = new List<EntityId>();
        foreach (var table in tables.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).Take(5))
        {
            var id = EntityIdGenerator.Compute(EntityType.Table, $"dfd-store:{table.NaturalKey}");
            nodes.Add(new DiagramNode(id, Truncate(SanitizeDiagramLabel(table.Name), 32), DiagramLayer.Data, "stores"));
            storeIds.Add(id);
        }

        foreach (var ext in integrations
            .Select(i => i.Name)
            .Where(n => !IsRawSqlIntegration(n))
            .Select(SanitizeDiagramLabel)
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3))
        {
            var id = EntityIdGenerator.Compute(EntityType.Integration, $"dfd-ext:{ext}");
            nodes.Add(new DiagramNode(id, Truncate(ext, 32), DiagramLayer.Integration, "stores"));
            storeIds.Add(id);
        }

        for (var i = 0; i < actorIds.Count; i++)
        {
            edges.Add(new DiagramEdge(actorIds[i], processIds[0], "request"));
        }

        for (var i = 0; i < processIds.Count - 1; i++)
        {
            edges.Add(new DiagramEdge(processIds[i], processIds[i + 1], "data flow"));
        }

        var lastProcess = processIds[^1];
        foreach (var storeId in storeIds)
        {
            edges.Add(new DiagramEdge(lastProcess, storeId, "read / write"));
        }

        return new DiagramGraph(
            $"{projectName} — Data Flow Diagram (G05)",
            "Level-1 data movement across external entities, layered processes, and data stores.",
            $"Data flow diagram for {projectName} with {nodes.Count} nodes and {edges.Count} data flows.",
            nodes,
            edges,
            groups,
            DiagramDirection.LeftToRight,
            LayoutMode.Layered);
    }

    private static string CleanRouteLabel(string raw)
    {
        var text = SanitizeDiagramLabel(raw);
        if (text.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith('#'))
        {
            return string.Empty;
        }

        if (text.Contains("<%", StringComparison.Ordinal) || text.Contains("Eval(", StringComparison.OrdinalIgnoreCase))
        {
            var match = System.Text.RegularExpressions.Regex.Match(text, @"[A-Za-z0-9_]+\.aspx", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return match.Success ? match.Value : string.Empty;
        }

        var queryIndex = text.IndexOf('?', StringComparison.Ordinal);
        if (queryIndex > 0)
        {
            text = text[..queryIndex];
        }

        text = text.Replace("../", string.Empty, StringComparison.Ordinal).Trim('/');
        var lastSlash = text.LastIndexOf('/');
        if (lastSlash >= 0 && lastSlash < text.Length - 1)
        {
            text = text[(lastSlash + 1)..];
        }

        return text;
    }

    private static (string Label, EntityId Id)? FindDomainMatch(string sourceLabel, IReadOnlyList<(string Label, EntityId Id)> candidates)
    {
        var token = sourceLabel
            .Replace("Form.aspx", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(".aspx", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace(".asmx", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Service", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Manager", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Controller", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (token.Length < 3)
        {
            return null;
        }

        foreach (var candidate in candidates)
        {
            if (candidate.Label.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string Truncate(string text, int maxLen) =>
        text.Length <= maxLen ? text : text[..(maxLen - 1)] + "…";

    private static bool IsRawSqlIntegration(string name) =>
        name.StartsWith("ADO.NET:", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("SqlCommand:", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("EF:", StringComparison.OrdinalIgnoreCase);

    private static string SanitizeDiagramLabel(string text) =>
        string.Join(" ", text.Split(WhitespaceSeparators, StringSplitOptions.RemoveEmptyEntries)).Trim();
}
