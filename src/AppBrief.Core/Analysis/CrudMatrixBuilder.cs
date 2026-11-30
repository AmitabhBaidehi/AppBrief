using System.Text.RegularExpressions;
using AppBrief.Contracts.Facts;

namespace AppBrief.Core.Analysis;

/// <summary>One row in the deterministic CRUD matrix (FR-DB-05).</summary>
public sealed record CrudMatrixRow(
    string TableName,
    string ActorName,
    string ActorKind,
    bool Create,
    bool Read,
    bool Update,
    bool Delete);

/// <summary>
/// Builds a deterministic per-table CRUD matrix from Fact Store database objects,
/// T-SQL operation relationships, and code data-access facts (FR-DB-05).
/// </summary>
public static class CrudMatrixBuilder
{
    public static IReadOnlyList<CrudMatrixRow> Build(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<Relationship> relationships)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(relationships);

        var tablesById = new Dictionary<EntityId, string>();
        var tablesByShortName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var actorsById = new Dictionary<EntityId, (string Name, string Kind)>();

        foreach (var fact in facts)
        {
            if (fact.Type == EntityType.Table)
            {
                var name = fact.Name;
                tablesById[fact.Id] = name;
                var shortName = name.Contains('.', StringComparison.Ordinal) ? name[(name.LastIndexOf('.') + 1)..] : name;
                tablesByShortName.TryAdd(shortName, name);
                tablesByShortName.TryAdd(name, name);
            }
            else if (fact.Type is EntityType.Procedure or EntityType.View)
            {
                actorsById[fact.Id] = (fact.Name, fact.Type.ToString());
            }
        }

        var map = new Dictionary<(string Table, string Actor, string Kind), (bool C, bool R, bool U, bool D)>();

        void Record(string table, string actor, string kind, bool c, bool r, bool u, bool d)
        {
            var key = (table, actor, kind);
            map.TryGetValue(key, out var cur);
            map[key] = (cur.C || c, cur.R || r, cur.U || u, cur.D || d);
        }

        foreach (var rel in relationships)
        {
            if (!tablesById.TryGetValue(rel.TargetId, out var tableName) ||
                !actorsById.TryGetValue(rel.SourceId, out var actor))
            {
                continue;
            }

            var kind = rel.RelationshipType.ToUpperInvariant();
            var meta = (rel.MetadataJson ?? string.Empty).ToUpperInvariant();
            bool c = kind.Contains("INSERT", StringComparison.Ordinal) || meta.Contains("INSERT", StringComparison.Ordinal);
            bool u = kind.Contains("UPDATE", StringComparison.Ordinal) || meta.Contains("UPDATE", StringComparison.Ordinal);
            bool d = kind.Contains("DELETE", StringComparison.Ordinal) || meta.Contains("DELETE", StringComparison.Ordinal);
            bool r = kind.Contains("SELECT", StringComparison.Ordinal) || kind.Contains("READ", StringComparison.Ordinal) || meta.Contains("SELECT", StringComparison.Ordinal) || (!c && !u && !d);

            Record(tableName, actor.Name, actor.Kind, c, r, u, d);
        }

        foreach (var fact in facts.Where(f => f.Type == EntityType.Integration && f.NaturalKey.Contains(":data:", StringComparison.Ordinal)))
        {
            var text = fact.Name;
            foreach (var (shortName, fullName) in tablesByShortName)
            {
                if (Regex.IsMatch(text, $@"\b{Regex.Escape(shortName)}\b", RegexOptions.IgnoreCase))
                {
                    var upper = text.ToUpperInvariant();
                    bool c = upper.Contains("INSERT", StringComparison.Ordinal) || upper.Contains("ADD", StringComparison.Ordinal);
                    bool u = upper.Contains("UPDATE", StringComparison.Ordinal);
                    bool d = upper.Contains("DELETE", StringComparison.Ordinal) || upper.Contains("REMOVE", StringComparison.Ordinal);
                    bool r = upper.Contains("SELECT", StringComparison.Ordinal) || upper.Contains("DBSET", StringComparison.Ordinal) || (!c && !u && !d);
                    Record(fullName, fact.NaturalKey.Split(':')[0], "Code", c, r, u, d);
                }
            }
        }

        return map
            .Select(kvp => new CrudMatrixRow(kvp.Key.Table, kvp.Key.Actor, kvp.Key.Kind, kvp.Value.C, kvp.Value.R, kvp.Value.U, kvp.Value.D))
            .OrderBy(r => r.TableName, StringComparer.Ordinal)
            .ThenBy(r => r.ActorKind, StringComparer.Ordinal)
            .ThenBy(r => r.ActorName, StringComparer.Ordinal)
            .ToArray();
    }
}
