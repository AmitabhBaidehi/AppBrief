using AppBrief.Contracts.Facts;
using AppBrief.Documents.Model;

namespace AppBrief.Documents.Generators;

/// <summary>Shared deterministic helpers for Fact Store document generators.</summary>
internal static class GeneratorHelpers
{
    public static async Task<IReadOnlyList<Fact>> LoadFactsAsync(
        IFactStore factStore,
        EntityType type,
        CancellationToken cancellationToken)
    {
        var list = new List<Fact>();
        await foreach (var fact in factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
        {
            list.Add(fact);
        }
        list.Sort((a, b) => string.Compare(a.NaturalKey, b.NaturalKey, StringComparison.Ordinal));
        return list;
    }

    public static async Task<IReadOnlyList<Relationship>> LoadRelationshipsAsync(
        IFactStore factStore,
        IEnumerable<Fact> sourceFacts,
        CancellationToken cancellationToken)
    {
        var list = new List<Relationship>();
        foreach (var fact in sourceFacts)
        {
            await foreach (var rel in factStore.QueryOutgoingRelationshipsAsync(fact.Id, null, cancellationToken).ConfigureAwait(false))
            {
                list.Add(rel);
            }
        }
        return list;
    }

    public static TableRow Row(params string[] cells) =>
        new(cells.Select(c => new TableCell(c)).ToArray());

    public static DocumentSection BuildMethodAndLimitationsSection(
        int number,
        string methodSummary,
        string limitationsSummary)
    {
        var content = new List<DocumentElement>
        {
            new ParagraphElement(methodSummary, DocumentElementConfidence.Confirmed),
            new ParagraphElement(limitationsSummary, DocumentElementConfidence.Inferred)
        };
        return new DocumentSection($"{number}. Method and Limitations", content, Array.Empty<string>());
    }
}
