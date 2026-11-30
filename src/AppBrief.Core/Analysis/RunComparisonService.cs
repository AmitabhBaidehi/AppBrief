using AppBrief.Contracts.Facts;

namespace AppBrief.Core.Analysis;

public sealed record RunComparisonDiff(
    IReadOnlyList<Fact> Added,
    IReadOnlyList<Fact> Modified,
    IReadOnlyList<Fact> Removed,
    int UnchangedCount);

/// <summary>
/// Compares two Fact Store run snapshots to identify added, modified, removed, and unchanged findings (FR-RUN-01).
/// </summary>
public static class RunComparisonService
{
    public static RunComparisonDiff Compare(
        IReadOnlyList<Fact> baselineFacts,
        IReadOnlyList<Fact> currentFacts)
    {
        ArgumentNullException.ThrowIfNull(baselineFacts);
        ArgumentNullException.ThrowIfNull(currentFacts);

        var baselineById = baselineFacts.ToDictionary(f => f.Id, f => f);
        var currentById = currentFacts.ToDictionary(f => f.Id, f => f);

        var added = new List<Fact>();
        var modified = new List<Fact>();
        var removed = new List<Fact>();
        int unchanged = 0;

        foreach (var cur in currentFacts.OrderBy(f => f.NaturalKey, StringComparer.Ordinal))
        {
            if (!baselineById.TryGetValue(cur.Id, out var prev))
            {
                added.Add(cur);
            }
            else if (!string.Equals(prev.SourceHash, cur.SourceHash, StringComparison.Ordinal) ||
                     !string.Equals(prev.Name, cur.Name, StringComparison.Ordinal))
            {
                modified.Add(cur);
            }
            else
            {
                unchanged++;
            }
        }

        foreach (var prev in baselineFacts.OrderBy(f => f.NaturalKey, StringComparer.Ordinal))
        {
            if (!currentById.ContainsKey(prev.Id))
            {
                removed.Add(prev);
            }
        }

        return new RunComparisonDiff(added, modified, removed, unchanged);
    }
}
