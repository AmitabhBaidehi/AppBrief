using System.Text;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;

namespace AppBrief.Documents.Traceability;

public sealed record TraceabilityRow(
    string ItemId,
    string ItemKind,
    string Name,
    string SourceLocation,
    IReadOnlyList<string> LinkedTargets,
    string Status);

public sealed record TraceabilityMatrix(
    IReadOnlyList<TraceabilityRow> Rows,
    int LinkedCount,
    int OrphanRequirementsCount,
    int UndocumentedEntryPointsCount,
    int OrphanTestsCount);

/// <summary>
/// Builds a deterministic Requirements Traceability &amp; Drift Matrix from the Fact Store (FR-RTM-01..09).
/// </summary>
public static class TraceabilityMatrixBuilder
{
    public static async Task<TraceabilityMatrix> BuildAsync(IFactStore factStore, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factStore);

        var requirements = await CollectAsync(factStore, EntityType.Requirement, cancellationToken).ConfigureAwait(false);
        var routes = await CollectAsync(factStore, EntityType.Route, cancellationToken).ConfigureAwait(false);
        var tests = await CollectAsync(factStore, EntityType.TestCase, cancellationToken).ConfigureAwait(false);

        var rows = new List<TraceabilityRow>();
        var linkedTargetIds = new HashSet<string>(StringComparer.Ordinal);
        int linkedCount = 0, orphanReqs = 0, undocEntries = 0, orphanTests = 0;

        foreach (var req in requirements.OrderBy(r => r.NaturalKey, StringComparer.Ordinal))
        {
            var targets = new List<string>();
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(req.Id, null, cancellationToken).ConfigureAwait(false))
            {
                targets.Add($"{rel.RelationshipType}:{rel.TargetId.Value}");
                linkedTargetIds.Add(rel.TargetId.Value);
            }

            var status = targets.Count > 0 ? "Linked" : "OrphanRequirement";
            if (targets.Count > 0) linkedCount++;
            else orphanReqs++;

            rows.Add(new TraceabilityRow(
                req.Id.Value,
                "Requirement",
                req.Name,
                req.Location.FilePath ?? string.Empty,
                targets,
                status));
        }

        foreach (var route in routes.OrderBy(r => r.NaturalKey, StringComparer.Ordinal))
        {
            if (linkedTargetIds.Contains(route.Id.Value)) continue;
            undocEntries++;
            rows.Add(new TraceabilityRow(
                route.Id.Value,
                "EntryPoint",
                route.Name,
                route.Location.FilePath ?? string.Empty,
                Array.Empty<string>(),
                "UndocumentedBehavior"));
        }

        foreach (var tc in tests.OrderBy(t => t.NaturalKey, StringComparer.Ordinal))
        {
            if (linkedTargetIds.Contains(tc.Id.Value)) continue;
            orphanTests++;
            rows.Add(new TraceabilityRow(
                tc.Id.Value,
                "TestCase",
                tc.Name,
                tc.Location.FilePath ?? string.Empty,
                Array.Empty<string>(),
                "OrphanTest"));
        }

        return new TraceabilityMatrix(rows, linkedCount, orphanReqs, undocEntries, orphanTests);
    }

    public static string ToCsv(TraceabilityMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        var sb = new StringBuilder();
        sb.AppendLine("ItemId,ItemKind,Name,SourceLocation,LinkedTargets,Status");
        foreach (var r in matrix.Rows)
        {
            sb.Append(Csv(r.ItemId)).Append(',')
              .Append(Csv(r.ItemKind)).Append(',')
              .Append(Csv(SecretMasker.Mask(r.Name))).Append(',')
              .Append(Csv(r.SourceLocation)).Append(',')
              .Append(Csv(string.Join(";", r.LinkedTargets))).Append(',')
              .Append(Csv(r.Status)).AppendLine();
        }
        return sb.ToString();
    }

    private static string Csv(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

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
