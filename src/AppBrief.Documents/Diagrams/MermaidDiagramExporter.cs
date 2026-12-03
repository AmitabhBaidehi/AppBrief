using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AppBrief.Contracts.Diagrams;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Diagrams;

/// <summary>
/// Exports deterministic diagram models and Fact Store summaries to Markdown-native Mermaid syntax.
/// Enforces Mermaid hygiene: [A-Za-z0-9_] node IDs, escaped labels <= 60 chars, and <= 25 nodes per diagram.
/// </summary>
public static partial class MermaidDiagramExporter
{
    public const int MaxLabelLength = 60;
    public const int MaxNodesPerDiagram = 25;

    private static readonly string[] DtoHeaders = ["Name", "Namespace", "Location"];
    private static readonly string[] BusinessRuleHeaders = ["Method", "Condition", "Outcome", "Location"];

    [GeneratedRegex(@"[^A-Za-z0-9_]")]
    private static partial Regex NonIdentifierRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    /// <summary>Sanitizes an arbitrary identifier to [A-Za-z0-9_] starting with a letter.</summary>
    public static string SanitizeNodeId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "n_empty";
        var cleaned = NonIdentifierRegex().Replace(raw, "_").Trim('_');
        if (cleaned.Length == 0) return "n_node";
        if (!char.IsLetter(cleaned[0])) cleaned = "n_" + cleaned;
        return cleaned.Length > 48 ? cleaned[..48] : cleaned;
    }

    /// <summary>Escapes quotes, brackets, braces, and pipes, and truncates to 60 characters.</summary>
    public static string EscapeLabel(string? text, int maxLength = MaxLabelLength)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var s = text
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\n', ' ')
            .Replace('\r', ' ')
            .Replace('"', '\'')
            .Replace('[', '(')
            .Replace(']', ')')
            .Replace('{', '(')
            .Replace('}', ')')
            .Replace('|', '/')
            .Replace('<', ' ')
            .Replace('>', ' ');
        s = WhitespaceRegex().Replace(s, " ").Trim();
        if (s.Length <= maxLength) return s;
        return maxLength <= 3 ? s[..maxLength] : s[..(maxLength - 3)].TrimEnd() + "...";
    }

    /// <summary>Splits a DiagramGraph into chunks of at most <paramref name="maxNodes"/> nodes.</summary>
    public static IReadOnlyList<(string? PartLabel, DiagramGraph Graph)> SplitGraph(DiagramGraph graph, int maxNodes = MaxNodesPerDiagram)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (graph.Nodes.Count <= maxNodes)
        {
            return new[] { ((string?)null, graph) };
        }

        var chunks = graph.Nodes.Chunk(maxNodes).ToArray();
        var parts = new List<(string?, DiagramGraph)>(chunks.Length);
        for (var i = 0; i < chunks.Length; i++)
        {
            var chunkNodes = chunks[i];
            var nodeIds = chunkNodes.Select(n => n.Id).ToHashSet();
            var groupIds = chunkNodes.Select(n => n.GroupId).Where(g => g is not null).ToHashSet(StringComparer.Ordinal);
            var chunkGroups = graph.Groups.Where(g => groupIds.Contains(g.Id)).ToArray();
            var chunkEdges = graph.Edges.Where(e => nodeIds.Contains(e.SourceId) && nodeIds.Contains(e.TargetId)).ToArray();
            var partLabel = $"Part {i + 1}/{chunks.Length}";
            parts.Add((partLabel, graph with
            {
                Nodes = chunkNodes,
                Edges = chunkEdges,
                Groups = chunkGroups
            }));
        }
        return parts;
    }

    /// <summary>Converts a <see cref="DiagramGraph"/> to a Mermaid flowchart (LR, TB, or TD).</summary>
    public static string ToFlowchart(DiagramGraph graph, string? directionOverride = null)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var dir = directionOverride ?? (graph.Direction == DiagramDirection.LeftToRight ? "LR" : "TB");
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"flowchart {dir}");

        var nodeIds = new Dictionary<EntityId, string>();
        var usedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in graph.Nodes)
        {
            var baseId = SanitizeNodeId(node.Id.Value);
            var id = baseId;
            var suffix = 2;
            while (!usedIds.Add(id))
            {
                id = $"{baseId}_{suffix++}";
            }
            nodeIds[node.Id] = id;
        }

        var grouped = graph.Nodes.Where(n => !string.IsNullOrWhiteSpace(n.GroupId))
            .GroupBy(n => n.GroupId!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

        var emittedNodes = new HashSet<EntityId>();
        foreach (var grp in graph.Groups)
        {
            if (!grouped.TryGetValue(grp.Id, out var grpNodes) || grpNodes.Count == 0) continue;
            var sgId = SanitizeNodeId("sg_" + grp.Id);
            sb.AppendLine(CultureInfo.InvariantCulture, $"    subgraph {sgId}[\"{EscapeLabel(grp.Title)}\"]");
            foreach (var n in grpNodes)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"        {nodeIds[n.Id]}[\"{EscapeLabel(n.Label)}\"]");
                emittedNodes.Add(n.Id);
            }
            sb.AppendLine("    end");
        }

        foreach (var n in graph.Nodes)
        {
            if (emittedNodes.Contains(n.Id)) continue;
            sb.AppendLine(CultureInfo.InvariantCulture, $"    {nodeIds[n.Id]}[\"{EscapeLabel(n.Label)}\"]");
        }

        foreach (var edge in graph.Edges)
        {
            if (!nodeIds.TryGetValue(edge.SourceId, out var src) || !nodeIds.TryGetValue(edge.TargetId, out var dst))
            {
                continue;
            }
            var arrow = edge.IsDashed ? "-.->" : "-->";
            var label = EscapeLabel(edge.Label);
            if (string.IsNullOrEmpty(label))
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"    {src} {arrow} {dst}");
            }
            else
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"    {src} {arrow}|\"{label}\"| {dst}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>Renders a Mermaid pie chart.</summary>
    public static string ToPieChart(string title, IReadOnlyList<(string Label, int Value)> slices)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"pie title {EscapeLabel(title)}");
        foreach (var (label, value) in slices)
        {
            if (value <= 0) continue;
            sb.AppendLine(CultureInfo.InvariantCulture, $"    \"{EscapeLabel(label)}\" : {value.ToString(CultureInfo.InvariantCulture)}");
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Builds the three standard Mermaid pie charts from Fact Store facts.</summary>
    public static IReadOnlyList<(string Title, string MermaidCode, IReadOnlyList<(string Label, int Value)> Slices)> BuildPieCharts(
        IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var charts = new List<(string, string, IReadOnlyList<(string, int)>)>();

        // 1. Fact kinds distribution (top 10 + Other)
        var kindSlices = TopNWithOther(
            facts.GroupBy(f => f.Type.ToString())
                .Select(g => (Label: g.Key, Value: g.Count()))
                .ToList(),
            10);
        if (kindSlices.Count > 0)
        {
            charts.Add(("Fact Kinds Distribution", ToPieChart("Fact Kinds Distribution", kindSlices), kindSlices));
        }

        // 2. Types per layer
        var typeFacts = facts.Where(f => f.Type == EntityType.Type).ToList();
        if (typeFacts.Count > 0)
        {
            var layerSlices = typeFacts
                .GroupBy(Phase2DiagramBuilder.InferTypeLayerName)
                .Select(g => (Label: g.Key, Value: g.Count()))
                .Where(s => s.Value > 0)
                .OrderByDescending(s => s.Value)
                .ThenBy(s => s.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (layerSlices.Count > 0)
            {
                charts.Add(("Types per Layer", ToPieChart("Types per Layer", layerSlices), layerSlices));
            }
        }

        // 3. Procedures per repository (top 10 + Other)
        var procFacts = facts.Where(f => f.Type == EntityType.Procedure).ToList();
        if (procFacts.Count > 0)
        {
            var repoSlices = TopNWithOther(
                procFacts.GroupBy(ExtractProcedureGroup)
                    .Select(g => (Label: g.Key, Value: g.Count()))
                    .ToList(),
                10);
            if (repoSlices.Count > 0)
            {
                charts.Add(("Procedures per Repository", ToPieChart("Procedures per Repository", repoSlices), repoSlices));
            }
        }

        return charts;
    }

    /// <summary>
    /// Builds Class diagrams (Mermaid classDiagram, max 25 nodes per part) when relationships or members exist,
    /// or a plain DTO/Type table grouped by project when none exist.
    /// </summary>
    public static async Task<(IReadOnlyList<(string Caption, string MermaidCode)> MermaidParts, TableElement? DtoTable)> BuildClassOrDtoCatalogueAsync(
        IFactStore factStore,
        IReadOnlyList<Fact> facts,
        CancellationToken ct = default)
    {
        var types = facts.Where(f => f.Type == EntityType.Type)
            .OrderBy(f => ExtractProjectName(f), StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (types.Count == 0)
        {
            return (Array.Empty<(string, string)>(), null);
        }

        var members = facts.Where(f => f.Type == EntityType.Member).ToList();
        var typeIdSet = types.Select(t => t.Id).ToHashSet();
        var relationships = new List<(EntityId SourceId, EntityId TargetId, string Kind)>();
        var membersByType = new Dictionary<EntityId, List<Fact>>();
        var memberById = members.ToDictionary(m => m.Id);

        foreach (var t in types)
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(t.Id, null, ct).ConfigureAwait(false))
            {
                if (typeIdSet.Contains(rel.TargetId) && rel.SourceId != rel.TargetId)
                {
                    relationships.Add((rel.SourceId, rel.TargetId, rel.RelationshipType));
                }
                else if (memberById.TryGetValue(rel.TargetId, out var mem))
                {
                    if (!membersByType.TryGetValue(t.Id, out var list))
                    {
                        list = new List<Fact>();
                        membersByType[t.Id] = list;
                    }
                    list.Add(mem);
                }
            }
        }

        // Fallback: match members to types by NaturalKey prefix if no Contains relationship was recorded.
        if (membersByType.Count == 0 && members.Count > 0)
        {
            var typeByName = types.GroupBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            foreach (var m in members)
            {
                var dot = m.Name.IndexOf('.', StringComparison.Ordinal);
                var typeName = dot > 0 ? m.Name[..dot] : null;
                if (typeName is not null && typeByName.TryGetValue(typeName, out var owner))
                {
                    if (!membersByType.TryGetValue(owner.Id, out var list))
                    {
                        list = new List<Fact>();
                        membersByType[owner.Id] = list;
                    }
                    list.Add(m);
                }
            }
        }

        // Always build the DTO / Class summary table (used for DOCX/PDF, and for MD when no relationships/members exist).
        var tableRows = types.Take(200).Select(t => new TableRow(new[]
        {
            new TableCell(t.Name),
            new TableCell(ExtractNamespace(t)),
            new TableCell(FormatSourceLocation(t))
        })).ToArray();
        var dtoTable = new TableElement(
            DtoHeaders,
            tableRows,
            relationships.Count == 0 && members.Count == 0 ? "DTO Catalogue" : "Class and Type Summary",
            DocumentElementConfidence.Confirmed);

        if (relationships.Count == 0 && members.Count == 0)
        {
            return (Array.Empty<(string, string)>(), dtoTable);
        }

        var chunks = types.Chunk(MaxNodesPerDiagram).ToArray();
        var parts = new List<(string, string)>(chunks.Length);
        for (var i = 0; i < chunks.Length; i++)
        {
            var chunk = chunks[i];
            var chunkIds = chunk.Select(t => t.Id).ToHashSet();
            var sb = new StringBuilder();
            sb.AppendLine("classDiagram");

            var idMap = new Dictionary<EntityId, string>();
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (var t in chunk)
            {
                var baseId = SanitizeNodeId(t.Name);
                var cid = baseId;
                var n = 2;
                while (!used.Add(cid)) cid = $"{baseId}_{n++}";
                idMap[t.Id] = cid;

                if (membersByType.TryGetValue(t.Id, out var tMembers) && tMembers.Count > 0)
                {
                    sb.AppendLine(CultureInfo.InvariantCulture, $"    class {cid}[\"{EscapeLabel(t.Name)}\"] {{");
                    foreach (var m in tMembers.Take(6))
                    {
                        sb.AppendLine(CultureInfo.InvariantCulture, $"        +{EscapeLabel(m.Name, 45)}");
                    }
                    sb.AppendLine("    }");
                }
                else
                {
                    sb.AppendLine(CultureInfo.InvariantCulture, $"    class {cid}[\"{EscapeLabel(t.Name)}\"]");
                }
            }

            foreach (var (src, dst, kind) in relationships)
            {
                if (!chunkIds.Contains(src) || !chunkIds.Contains(dst)) continue;
                var arrow = kind.Contains("Inherit", StringComparison.OrdinalIgnoreCase) ? "--|>" : "-->";
                sb.AppendLine(CultureInfo.InvariantCulture, $"    {idMap[src]} {arrow} {idMap[dst]} : {EscapeLabel(kind, 30)}");
            }

            var caption = chunks.Length > 1 ? $"Part {i + 1}/{chunks.Length}" : "Class Diagram";
            parts.Add((caption, sb.ToString().TrimEnd()));
        }

        return (parts, dtoTable);
    }

    /// <summary>
    /// Builds ONE Mermaid flowchart TD per class (with subgraph per method) for methods with &gt;= 3 guard/decision facts.
    /// All other methods (&lt; 3 rules) are placed into a "Business rules" table (Method | Condition | Outcome | Location).
    /// </summary>
    public static (IReadOnlyList<(string ClassHeading, string? PartLabel, string MermaidCode)> Flowcharts, TableElement? BusinessRulesTable)
        BuildClassLogicFlowchartsAndRules(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var rules = facts.Where(f => f.Type == EntityType.Rule)
            .OrderBy(f => f.Location.FilePath ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(f => f.Location.LineNumber ?? 0)
            .ThenBy(f => f.NaturalKey, StringComparer.Ordinal)
            .ToList();
        if (rules.Count == 0)
        {
            return (Array.Empty<(string, string?, string)>(), null);
        }

        var byClassAndMethod = rules
            .GroupBy(ExtractRuleClassName, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

        var flowcharts = new List<(string ClassHeading, string? PartLabel, string MermaidCode)>();
        var tableRows = new List<TableRow>();

        foreach (var classGroup in byClassAndMethod)
        {
            var methods = classGroup
                .GroupBy(ExtractRuleMethodName, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var complexMethods = methods.Where(m => m.Count() >= 3).ToList();
            var simpleMethods = methods.Where(m => m.Count() < 3).ToList();

            foreach (var simple in simpleMethods)
            {
                foreach (var rule in simple)
                {
                    var (cond, yes, _) = ExtractRuleBranches(rule);
                    tableRows.Add(new TableRow(new[]
                    {
                        new TableCell(simple.Key),
                        new TableCell(cond),
                        new TableCell(yes ?? "Enforce rule"),
                        new TableCell(FormatSourceLocation(rule))
                    }));
                }
            }

            if (complexMethods.Count == 0) continue;

            // Build one flowchart TD per class (split into parts if > 25 nodes).
            // Each rule produces ~1-2 nodes (condition + optional outcome) to stay compact and <= 25 nodes.
            var classParts = BuildClassFlowchartParts(classGroup.Key, complexMethods);
            flowcharts.AddRange(classParts);
        }

        TableElement? rulesTable = tableRows.Count > 0
            ? new TableElement(
                BusinessRuleHeaders,
                tableRows,
                "Business rules",
                DocumentElementConfidence.Confirmed)
            : null;

        return (flowcharts, rulesTable);
    }

    private static List<(string ClassHeading, string? PartLabel, string MermaidCode)> BuildClassFlowchartParts(
        string className,
        List<IGrouping<string, Fact>> complexMethods)
    {
        var methodChunks = new List<List<(string MethodName, IReadOnlyList<Fact> Rules)>>();
        var currentChunk = new List<(string MethodName, IReadOnlyList<Fact> Rules)>();
        var currentNodes = 0;

        foreach (var method in complexMethods)
        {
            var methodRules = method.ToList();
            // Each rule = 1 condition node + 1 outcome node (if present, else 1) => max 2 nodes per rule, cap at 12 rules per part.
            foreach (var ruleSlice in methodRules.Chunk(12))
            {
                var estimatedNodes = ruleSlice.Length * 2;
                if (currentChunk.Count > 0 && currentNodes + estimatedNodes > MaxNodesPerDiagram)
                {
                    methodChunks.Add(currentChunk);
                    currentChunk = new List<(string, IReadOnlyList<Fact>)>();
                    currentNodes = 0;
                }
                currentChunk.Add((method.Key, ruleSlice));
                currentNodes += estimatedNodes;
            }
        }
        if (currentChunk.Count > 0)
        {
            methodChunks.Add(currentChunk);
        }

        var results = new List<(string, string?, string)>(methodChunks.Count);
        for (var p = 0; p < methodChunks.Count; p++)
        {
            var sb = new StringBuilder();
            sb.AppendLine("flowchart TD");
            var nodeCounter = 0;

            foreach (var (methodName, slice) in methodChunks[p])
            {
                var sgId = SanitizeNodeId($"m_{p}_{nodeCounter}_{methodName}");
                sb.AppendLine(CultureInfo.InvariantCulture, $"    subgraph {sgId}[\"{EscapeLabel(methodName)}\"]");
                string? prevId = null;
                foreach (var rule in slice)
                {
                    var (cond, yes, _) = ExtractRuleBranches(rule);
                    var condId = $"r_{++nodeCounter}";
                    sb.AppendLine(CultureInfo.InvariantCulture, $"        {condId}{{\"{EscapeLabel(cond)}\"}}");
                    if (prevId is not null)
                    {
                        sb.AppendLine(CultureInfo.InvariantCulture, $"        {prevId} -->|\"next\"| {condId}");
                    }
                    if (!string.IsNullOrWhiteSpace(yes))
                    {
                        var outId = $"o_{++nodeCounter}";
                        sb.AppendLine(CultureInfo.InvariantCulture, $"        {outId}[\"{EscapeLabel(yes)}\"]");
                        sb.AppendLine(CultureInfo.InvariantCulture, $"        {condId} -->|\"Yes\"| {outId}");
                    }
                    prevId = condId;
                }
                sb.AppendLine("    end");
            }

            var partLabel = methodChunks.Count > 1 ? $"Part {p + 1}/{methodChunks.Count}" : null;
            results.Add((className, partLabel, sb.ToString().TrimEnd()));
        }

        return results;
    }

    private static IReadOnlyList<(string Label, int Value)> TopNWithOther(
        List<(string Label, int Value)> items,
        int topN)
    {
        var ordered = items
            .Where(i => i.Value > 0)
            .OrderByDescending(i => i.Value)
            .ThenBy(i => i.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (ordered.Count <= topN) return ordered;

        var top = ordered.Take(topN).ToList();
        var otherSum = ordered.Skip(topN).Sum(i => i.Value);
        if (otherSum > 0) top.Add(("Other", otherSum));
        return top;
    }

    private static string ExtractProcedureGroup(Fact proc)
    {
        var name = proc.Name ?? string.Empty;
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        if (dot > 0) return name[..dot];
        if (!string.IsNullOrWhiteSpace(proc.Location.FilePath))
        {
            return Path.GetFileNameWithoutExtension(proc.Location.FilePath);
        }
        return "dbo";
    }

    private static string ExtractProjectName(Fact fact)
    {
        var parts = fact.NaturalKey.Split(':', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : "Project";
    }

    private static string ExtractNamespace(Fact fact)
    {
        var name = fact.Name ?? string.Empty;
        var lastDot = name.LastIndexOf('.');
        if (lastDot > 0) return name[..lastDot];
        return ExtractProjectName(fact);
    }

    public static string FormatSourceLocation(Fact fact)
    {
        var path = (fact.Location.FilePath ?? string.Empty).Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(path)) return "unknown";
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var shortPath = parts.Length > 3 ? string.Join('/', parts[^3..]) : path;
        return fact.Location.LineNumber is int line && line > 0 ? $"{shortPath}:{line}" : shortPath;
    }

    private static string ExtractRuleClassName(Fact rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(rule.DisplayDataJson);
                if (doc.RootElement.TryGetProperty("ContainingType", out var typeProp)
                    && typeProp.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(typeProp.GetString()))
                {
                    return typeProp.GetString()!;
                }
            }
            catch (JsonException) { }
        }
        if (!string.IsNullOrWhiteSpace(rule.Location.FilePath))
        {
            var file = Path.GetFileName(rule.Location.FilePath);
            var dot = file.IndexOf('.', StringComparison.Ordinal);
            return dot > 0 ? file[..dot] : file;
        }
        return "General";
    }

    private static string ExtractRuleMethodName(Fact rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(rule.DisplayDataJson);
                if (doc.RootElement.TryGetProperty("ContainingMember", out var memberProp)
                    && memberProp.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(memberProp.GetString()))
                {
                    return memberProp.GetString()!;
                }
            }
            catch (JsonException) { }
        }
        var parts = rule.NaturalKey.Split(':', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 5 ? parts[^1] : ExtractRuleClassName(rule);
    }

    private static (string Condition, string? YesOutcome, string? NoOutcome) ExtractRuleBranches(Fact rule)
    {
        var text = rule.Name ?? string.Empty;
        var arrowIdx = text.IndexOf("->", StringComparison.Ordinal);
        if (arrowIdx > 0)
        {
            return (text[..arrowIdx].Trim(), text[(arrowIdx + 2)..].Trim(), null);
        }
        return (text.Trim(), null, null);
    }
}
