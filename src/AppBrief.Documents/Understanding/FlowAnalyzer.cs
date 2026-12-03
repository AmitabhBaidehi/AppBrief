using System.Globalization;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;
using AppBrief.Documents.Writers;

namespace AppBrief.Documents.Understanding;

public sealed record BusinessWorkflow(
    string EntryPointName,
    string Location,
    int Score,
    IReadOnlyList<string> Steps,
    IReadOnlyList<TranslatedRule> BusinessRules,
    string SequenceMermaid);

/// <summary>
/// Ranks entry points by (distinct procedures reachable + guard/decision count) and builds
/// top-N plain-language workflows with numbered steps, Mermaid sequence diagrams, and translated business rules.
/// </summary>
public static class FlowAnalyzer
{
    public static async Task<IReadOnlyList<BusinessWorkflow>> AnalyzeTopFlowsAsync(
        IReadOnlyList<Fact> facts,
        IFactStore factStore,
        int maxFlows = 3,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(factStore);

        var members = facts.Where(f => f.Type == EntityType.Member).ToList();
        var rules = facts.Where(f => f.Type == EntityType.Rule).ToList();
        var memberById = members.ToDictionary(m => m.Id);

        // Group rules by ContainingType so routers/services with rich guard logic are scored accurately.
        var rulesByType = rules
            .GroupBy(ExtractContainingType, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        // Build call graph adjacency from FactStore relationships
        var callsOut = new Dictionary<EntityId, List<(EntityId TargetId, string Location)>>();
        var procsOut = new Dictionary<EntityId, List<string>>();
        foreach (var m in members)
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(m.Id, null, ct).ConfigureAwait(false))
            {
                if (rel.RelationshipType.Equals("Calls", StringComparison.OrdinalIgnoreCase))
                {
                    if (!callsOut.TryGetValue(m.Id, out var list))
                    {
                        list = new List<(EntityId, string)>();
                        callsOut[m.Id] = list;
                    }
                    var loc = rel.Location?.FilePath is not null
                        ? $"{rel.Location.FilePath}:{(rel.Location.LineNumber ?? 1)}"
                        : DocumentPageBudgets.FormatRelativeLocation(m);
                    list.Add((rel.TargetId, loc));
                }
                else if (rel.RelationshipType.Equals("ExecutesProcedure", StringComparison.OrdinalIgnoreCase))
                {
                    if (!procsOut.TryGetValue(m.Id, out var plist))
                    {
                        plist = new List<string>();
                        procsOut[m.Id] = plist;
                    }
                    plist.Add(rel.TargetId.Value);
                }
            }
        }

        // Candidate entry points: ASPX/ASMX/ASHX handlers + router/service orchestrators with guard rules
        var candidates = new List<(string Name, string TypeName, Fact? AnchorFact, int Score, List<Fact> Rules, List<(string StepText, string Target)> Chain)>();

        // 1. Score member entry points by reachable procs + guards
        foreach (var m in members.Where(IsEntryOrRouterMember))
        {
            var mType = ExtractMemberType(m);
            var reachableProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var visited = new HashSet<EntityId> { m.Id };
            var queue = new Queue<(EntityId Id, int Depth)>();
            queue.Enqueue((m.Id, 0));
            var chain = new List<(string, string)>();

            while (queue.Count > 0 && chain.Count < 8)
            {
                var (curr, depth) = queue.Dequeue();
                if (procsOut.TryGetValue(curr, out var plist))
                {
                    foreach (var p in plist) reachableProcs.Add(p);
                }
                if (depth >= 4 || !callsOut.TryGetValue(curr, out var nexts)) continue;
                foreach (var (nextId, loc) in nexts.Take(4))
                {
                    if (!visited.Add(nextId)) continue;
                    if (memberById.TryGetValue(nextId, out var targetM))
                    {
                        chain.Add(($"Calls {targetM.Name} ({loc})", ExtractMemberType(targetM)));
                        queue.Enqueue((nextId, depth + 1));
                    }
                }
            }

            var typeRules = rulesByType.GetValueOrDefault(mType) ?? new List<Fact>();
            var score = reachableProcs.Count * 2 + typeRules.Count + chain.Count;
            if (score > 0 || chain.Count > 0 || typeRules.Count > 0)
            {
                candidates.Add((m.Name, mType, m, score, typeRules, chain));
            }
        }

        // 2. Also include top rule-rich service/router classes (e.g. ActionRouter) if not already covered
        foreach (var kvp in rulesByType.OrderByDescending(k => k.Value.Count))
        {
            if (candidates.Any(c => c.TypeName.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase))) continue;
            var rep = kvp.Value[0];
            candidates.Add(($"{kvp.Key} Workflow", kvp.Key, rep, kvp.Value.Count + 2, kvp.Value, new List<(string, string)>()));
        }

        var top = candidates
            .OrderByDescending(c => c.Score)
            .ThenByDescending(c => c.Rules.Count)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .GroupBy(c => c.TypeName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(maxFlows)
            .ToList();

        var workflows = new List<BusinessWorkflow>(top.Count);
        foreach (var item in top)
        {
            var anchorLoc = item.AnchorFact is not null ? DocumentPageBudgets.FormatRelativeLocation(item.AnchorFact) : "src";
            var steps = new List<string>
            {
                $"1. Entry / Trigger: {item.Name} initiates the workflow ({anchorLoc})."
            };

            var translated = item.Rules
                .Select((r, idx) => GuardTranslator.TranslateFact(r, idx + 1))
                .ToList();

            var stepNum = 2;
            foreach (var (stepText, _) in item.Chain.Take(5))
            {
                steps.Add($"{stepNum++}. {stepText}");
            }
            foreach (var rule in translated.Take(Math.Max(2, 6 - item.Chain.Count)))
            {
                steps.Add($"{stepNum++}. Business check ({rule.RuleName}): {rule.ConditionInWords} -> {rule.Outcome} ({rule.Location}).");
            }
            while (steps.Count < 6 && translated.Count >= steps.Count)
            {
                var r = translated[steps.Count - 1];
                steps.Add($"{stepNum++}. Rule {r.RuleName}: {r.ConditionInWords} ({r.Location}).");
            }
            if (steps.Count < 6)
            {
                steps.Add($"{stepNum++}. Persistence & outcome: Updates target records and returns status to caller ({anchorLoc}).");
            }

            // Build Mermaid sequenceDiagram
            var sb = new StringBuilder();
            sb.AppendLine("sequenceDiagram");
            sb.AppendLine("    participant Caller");
            var mainActor = SanitizeSeqId(item.TypeName);
            sb.AppendLine(CultureInfo.InvariantCulture, $"    participant {mainActor} as {item.TypeName}");
            var participants = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Caller", mainActor };
            sb.AppendLine(CultureInfo.InvariantCulture, $"    Caller->>+{mainActor}: {item.Name}");
            foreach (var (stepText, targetType) in item.Chain.Take(4))
            {
                var tid = SanitizeSeqId(targetType);
                if (participants.Add(tid))
                {
                    sb.AppendLine(CultureInfo.InvariantCulture, $"    participant {tid} as {targetType}");
                }
                sb.AppendLine(CultureInfo.InvariantCulture, $"    {mainActor}->>{tid}: {TruncateSeq(stepText)}");
            }
            foreach (var rule in translated.Take(3))
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"    Note over {mainActor}: {TruncateSeq(rule.ConditionInWords)}");
            }
            sb.AppendLine(CultureInfo.InvariantCulture, $"    {mainActor}-->>-Caller: Result / Status");

            workflows.Add(new BusinessWorkflow(item.Name, anchorLoc, item.Score, steps, translated, sb.ToString().TrimEnd()));
        }

        return workflows;
    }

    private static bool IsEntryOrRouterMember(Fact m)
    {
        var path = m.Location.FilePath ?? string.Empty;
        return path.EndsWith(".aspx.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".asmx.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".ashx.cs", StringComparison.OrdinalIgnoreCase)
            || m.Name.Contains("Router", StringComparison.OrdinalIgnoreCase)
            || m.Name.Contains("UpdateStatus", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtractMemberType(Fact m)
    {
        var dot = m.Name.IndexOf('.', StringComparison.Ordinal);
        if (dot > 0) return m.Name[..dot];
        return !string.IsNullOrWhiteSpace(m.Location.FilePath)
            ? Path.GetFileNameWithoutExtension(m.Location.FilePath)
            : m.Name;
    }

    private static string ExtractContainingType(Fact rule)
    {
        if (!string.IsNullOrWhiteSpace(rule.DisplayDataJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(rule.DisplayDataJson);
                if (doc.RootElement.TryGetProperty("ContainingType", out var prop)
                    && prop.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(prop.GetString()))
                {
                    return prop.GetString()!;
                }
            }
            catch (JsonException) { }
        }
        return !string.IsNullOrWhiteSpace(rule.Location.FilePath)
            ? Path.GetFileNameWithoutExtension(rule.Location.FilePath)
            : "Workflow";
    }

    private static string SanitizeSeqId(string raw) =>
        new(raw.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());

    private static string TruncateSeq(string text)
    {
        var clean = text.Replace(':', ' ').Replace(';', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        return clean.Length > 55 ? clean[..52] + "..." : clean;
    }
}
