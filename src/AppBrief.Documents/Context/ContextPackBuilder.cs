using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppBrief.Contracts.Ai;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;

namespace AppBrief.Documents.Context;

/// <summary>
/// One token-budgeted chunk of facts for map-reduce AI summarization.
/// </summary>
public sealed record ContextChunk(
    int Index,
    int TotalChunks,
    string DomainLabel,
    IReadOnlyList<EvidenceFact> Facts,
    int EstimatedTokens);

/// <summary>
/// Builds prioritized, secret-masked, and chunked context packs from Fact Store entries (source code, database, supplied docs).
/// </summary>
public static class ContextPackBuilder
{
    private const int DefaultTokensPerFactOverhead = 48;

    /// <summary>
    /// Orders facts by architectural priority (core overview &amp; supplied docs first, then round-robin across modules &amp; DB)
    /// so tight token budgets never drop supplied docs or starve later modules alphabetically.
    /// </summary>
    public static IReadOnlyList<Fact> PrioritizeFacts(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Count <= 1)
        {
            return facts;
        }

        var core = new List<Fact>();
        var supplied = new List<Fact>();
        var moduleBuckets = new Dictionary<string, List<Fact>>(StringComparer.OrdinalIgnoreCase);

        foreach (var fact in facts
            .OrderBy(f => f.Type)
            .ThenBy(f => f.Name, StringComparer.Ordinal)
            .ThenBy(f => f.Id.Value, StringComparer.Ordinal))
        {
            switch (fact.Type)
            {
                case EntityType.Project:
                case EntityType.Role:
                case EntityType.Integration:
                case EntityType.ServiceOperation:
                case EntityType.Route:
                    core.Add(fact);
                    break;
                case EntityType.Document:
                case EntityType.Requirement:
                    supplied.Add(fact);
                    break;
                default:
                    var bucketKey = GetModuleBucketKey(fact);
                    if (!moduleBuckets.TryGetValue(bucketKey, out var bucket))
                    {
                        bucket = new List<Fact>();
                        moduleBuckets[bucketKey] = bucket;
                    }
                    bucket.Add(fact);
                    break;
            }
        }

        var result = new List<Fact>(facts.Count);
        result.AddRange(core);
        result.AddRange(supplied);

        // Round-robin across module/schema buckets so every module gets represented before budget runs out.
        var orderedBuckets = moduleBuckets
            .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kvp => kvp.Value)
            .ToList();

        var index = 0;
        var addedAny = true;
        while (addedAny)
        {
            addedAny = false;
            foreach (var bucket in orderedBuckets)
            {
                if (index < bucket.Count)
                {
                    result.Add(bucket[index]);
                    addedAny = true;
                }
            }
            index++;
        }

        return result;
    }

    /// <summary>
    /// Converts a <see cref="Fact"/> into a secret-masked <see cref="EvidenceFact"/> enriched with key attributes.
    /// </summary>
    public static EvidenceFact ToEvidenceFact(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        var maskedName = SecretMasker.Mask(fact.Name);
        var details = ExtractAttributeHighlights(fact);
        var locationTag = FormatLocationTag(fact.Location);
        var baseSummary = string.IsNullOrWhiteSpace(fact.NaturalKey)
            ? fact.Name
            : $"{fact.Name} — {fact.NaturalKey}";
        if (!string.IsNullOrWhiteSpace(locationTag))
        {
            baseSummary = $"{baseSummary} [{locationTag}]";
        }
        var combined = string.IsNullOrWhiteSpace(details)
            ? baseSummary
            : $"{baseSummary} ({details})";

        return new EvidenceFact(
            fact.Id.Value,
            fact.Type.ToString(),
            maskedName,
            SecretMasker.Mask(combined),
            new[]
            {
                new EvidenceSourceReference(
                    "workspace-source",
                    new EvidenceSourceLocation(
                        fact.Location.FilePath,
                        Heading: fact.Location.DatabaseObject ?? fact.Location.DocumentLocation ?? (fact.Location.LineNumber is int ln ? $"L{ln}" : null),
                        StartOffset: fact.Location.LineNumber))
            });
    }

    /// <summary>
    /// Partitions a fact list into non-empty token-budgeted chunks for map-reduce AI summarization.
    /// </summary>
    public static IReadOnlyList<ContextChunk> PartitionIntoChunks(
        IReadOnlyList<Fact> facts,
        int maxTokensPerChunk,
        string domainLabel = "Project Context")
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (maxTokensPerChunk < 256)
        {
            maxTokensPerChunk = 256;
        }

        if (facts.Count == 0)
        {
            return Array.Empty<ContextChunk>();
        }

        var prioritized = PrioritizeFacts(facts);
        var chunks = new List<List<EvidenceFact>>();
        var chunkTokens = new List<int>();

        var current = new List<EvidenceFact>();
        var currentTokens = 0;

        foreach (var fact in prioritized)
        {
            var evidence = ToEvidenceFact(fact);
            var est = EstimateFactTokens(evidence);
            if (current.Count > 0 && currentTokens + est > maxTokensPerChunk)
            {
                chunks.Add(current);
                chunkTokens.Add(currentTokens);
                current = new List<EvidenceFact>();
                currentTokens = 0;
            }

            current.Add(evidence);
            currentTokens += est;
        }

        if (current.Count > 0)
        {
            chunks.Add(current);
            chunkTokens.Add(currentTokens);
        }

        var result = new List<ContextChunk>(chunks.Count);
        for (var i = 0; i < chunks.Count; i++)
        {
            result.Add(new ContextChunk(i + 1, chunks.Count, domainLabel, chunks[i], chunkTokens[i]));
        }

        return result;
    }

    /// <summary>
    /// Computes a deterministic hash for a list of <see cref="EvidenceFact"/>s.
    /// </summary>
    public static string ComputeCanonicalHash(string salt, IReadOnlyList<EvidenceFact> included)
    {
        var canonical = string.Join("\n", included.Select(item => $"{item.FactId}|{item.FactType}|{item.Name}|{item.Summary}"));
        var bytes = Encoding.UTF8.GetBytes(salt + "\n" + canonical);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static int EstimateFactTokens(EvidenceFact evidence)
    {
        var chars = (evidence.FactId?.Length ?? 0)
            + (evidence.FactType?.Length ?? 0)
            + (evidence.Name?.Length ?? 0)
            + (evidence.Summary?.Length ?? 0);
        return (chars / 4) + DefaultTokensPerFactOverhead;
    }

    private static string GetModuleBucketKey(Fact fact)
    {
        if (!string.IsNullOrWhiteSpace(fact.Location.DatabaseObject))
        {
            var dot = fact.Location.DatabaseObject.IndexOf('.', StringComparison.Ordinal);
            var schema = dot > 0 ? fact.Location.DatabaseObject[..dot] : "dbo";
            return $"db:{schema}";
        }

        if (!string.IsNullOrWhiteSpace(fact.Location.FilePath))
        {
            var normalized = fact.Location.FilePath.Replace('\\', '/').TrimStart('/');
            var slash = normalized.IndexOf('/', StringComparison.Ordinal);
            var top = slash > 0 ? normalized[..slash] : normalized;
            return $"code:{top}";
        }

        return $"type:{fact.Type}";
    }

    private static string ExtractAttributeHighlights(Fact fact)
    {
        if (string.IsNullOrWhiteSpace(fact.DisplayDataJson))
        {
            return string.Empty;
        }

        try
        {
            using var doc = JsonDocument.Parse(fact.DisplayDataJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (parts.Count >= 4)
                {
                    break;
                }

                if (prop.Value.ValueKind == JsonValueKind.String)
                {
                    var val = prop.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        var trimmed = val.Length > 160 ? val[..160] + "…" : val;
                        parts.Add($"{prop.Name}: {trimmed}");
                    }
                }
                else if (prop.Value.ValueKind == JsonValueKind.Number || prop.Value.ValueKind == JsonValueKind.True || prop.Value.ValueKind == JsonValueKind.False)
                {
                    parts.Add($"{prop.Name}: {prop.Value}");
                }
                else if (prop.Value.ValueKind == JsonValueKind.Array && prop.Value.GetArrayLength() > 0)
                {
                    var items = prop.Value.EnumerateArray()
                        .Take(5)
                        .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : item.ToString())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToArray();
                    if (items.Length > 0)
                    {
                        var suffix = prop.Value.GetArrayLength() > 5 ? $" (+{prop.Value.GetArrayLength() - 5})" : string.Empty;
                        parts.Add($"{prop.Name}: [{string.Join(", ", items)}{suffix}]");
                    }
                }
            }

            return string.Join("; ", parts);
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private static string FormatLocationTag(SourceLocation location)
    {
        if (!string.IsNullOrWhiteSpace(location.FilePath))
        {
            return location.LineNumber is int line and > 0
                ? $"{location.FilePath}:{line}"
                : location.FilePath;
        }

        return location.DatabaseObject ?? location.DocumentLocation ?? string.Empty;
    }
}
