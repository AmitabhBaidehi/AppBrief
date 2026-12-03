using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Stages;

public sealed record FilteredFactSet(
    IReadOnlyList<Fact> Facts,
    IReadOnlyDictionary<string, int> CallSiteCountsByFactId);

/// <summary>
/// Filters noisy build/temp artifacts and deduplicates facts at fact-read time with call-site counts.
/// </summary>
public static class FactReadFilter
{
    public static FilteredFactSet FilterAndDedupe(IReadOnlyList<Fact> rawFacts)
    {
        ArgumentNullException.ThrowIfNull(rawFacts);

        var deduped = new Dictionary<(EntityType Type, string Name, string File), (Fact First, int Count)>();

        foreach (var fact in rawFacts)
        {
            if (string.IsNullOrWhiteSpace(fact.Name) || string.IsNullOrWhiteSpace(fact.NaturalKey))
            {
                continue;
            }

            var path = fact.Location.FilePath ?? string.Empty;
            if (IsIgnoredArtifactPath(path))
            {
                continue;
            }

            if (IsBareVariableFileSystemFact(fact))
            {
                continue;
            }

            var normPath = path.Replace('\\', '/').Trim();
            var key = (fact.Type, fact.Name.Trim(), normPath);
            if (deduped.TryGetValue(key, out var existing))
            {
                deduped[key] = (existing.First, existing.Count + 1);
            }
            else
            {
                deduped[key] = (fact, 1);
            }
        }

        var facts = new List<Fact>(deduped.Count);
        var counts = new Dictionary<string, int>(deduped.Count, StringComparer.Ordinal);
        foreach (var entry in deduped.Values
            .OrderBy(v => v.First.Type)
            .ThenBy(v => v.First.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(v => v.First.Id.Value, StringComparer.Ordinal))
        {
            facts.Add(entry.First);
            counts[entry.First.Id.Value] = entry.Count;
        }

        return new FilteredFactSet(facts, counts);
    }

    public static bool IsIgnoredArtifactPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var norm = path.Replace('\\', '/');
        return norm.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith("obj/", StringComparison.OrdinalIgnoreCase)
            || norm.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            || norm.StartsWith("bin/", StringComparison.OrdinalIgnoreCase)
            || norm.Contains("PackageTmp", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBareVariableFileSystemFact(Fact fact)
    {
        if (fact.Type != EntityType.Integration) return false;
        var isFileSystem = fact.NaturalKey.Contains(":FileSystem:", StringComparison.OrdinalIgnoreCase)
            || fact.Name.StartsWith("FileSystem:", StringComparison.OrdinalIgnoreCase);
        if (!isFileSystem) return false;

        var identifier = fact.Name;
        if (identifier.StartsWith("FileSystem:", StringComparison.OrdinalIgnoreCase))
        {
            identifier = identifier["FileSystem:".Length..].Trim();
        }
        if (string.IsNullOrWhiteSpace(identifier)) return true;
        if (identifier.StartsWith('"')
            || identifier.Contains('/', StringComparison.Ordinal)
            || identifier.Contains('\\', StringComparison.Ordinal)
            || identifier.Contains('.', StringComparison.Ordinal))
        {
            return false;
        }
        return identifier.All(c => char.IsLetterOrDigit(c) || c == '_');
    }
}
