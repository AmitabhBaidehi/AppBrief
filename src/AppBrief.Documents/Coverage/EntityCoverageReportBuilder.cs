using AppBrief.Contracts.Coverage;
using AppBrief.Contracts.Facts;

namespace AppBrief.Documents.Coverage;

/// <summary>
/// Writes the fact identifiers a document section relies on into the section, and records the resulting mentions
/// (FR-FACT-05). The identifiers come from the facts the generator already read, never from a second list.
/// </summary>
public static class DocumentMentionRecorder
{
    /// <summary>
    /// Records every entity mentioned by the document's sections.
    /// </summary>
    /// <param name="documentNumber">Catalog number.</param>
    /// <param name="document">Generated document.</param>
    /// <param name="ledger">Mention ledger.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public static async ValueTask RecordAsync(
        int documentNumber,
        Model.DocumentModel document,
        IEntityCoverageLedger ledger,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ledger);

        var mentions = document.Sections
            .Where(section => section.FactIds is { Count: > 0 })
            .SelectMany(section => section.FactIds!.Select(id => new EntityMention(id, documentNumber, section.Title)))
            .Distinct()
            .ToList();

        if (mentions.Count > 0)
        {
            await ledger.RecordMentionsAsync(mentions, cancellationToken).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Builds the deterministic entity coverage report: per entity type found, documented and excluded, plus every
/// entity no section mentions (FR-FACT-05, FR-QG-03).
/// </summary>
public sealed class EntityCoverageReportBuilder
{
    private readonly IFactStore _factStore;
    private readonly IEntityCoverageLedger _mentions;
    private readonly ICoverageLedger? _coverage;

    /// <summary>
    /// Initializes the builder.
    /// </summary>
    /// <param name="factStore">Fact Store holding every entity.</param>
    /// <param name="mentions">Mention ledger.</param>
    /// <param name="coverage">Optional analysis coverage ledger, used for excluded items and their reasons.</param>
    public EntityCoverageReportBuilder(IFactStore factStore, IEntityCoverageLedger mentions, ICoverageLedger? coverage = null)
    {
        _factStore = factStore ?? throw new ArgumentNullException(nameof(factStore));
        _mentions = mentions ?? throw new ArgumentNullException(nameof(mentions));
        _coverage = coverage;
    }

    /// <summary>
    /// Builds the report.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The report, ordered by entity type and name.</returns>
    public async ValueTask<EntityCoverageReport> BuildAsync(CancellationToken cancellationToken = default)
    {
        var factsByType = new Dictionary<EntityType, List<Fact>>();
        foreach (var type in Enum.GetValues<EntityType>())
        {
            var facts = new List<Fact>();
            await foreach (var fact in _factStore.QueryByTypeAsync(type, cancellationToken).ConfigureAwait(false))
            {
                facts.Add(fact);
            }

            facts.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            factsByType[type] = facts;
        }

        var mentionedIds = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var mention in _mentions.GetMentionsAsync(cancellationToken).ConfigureAwait(false))
        {
            mentionedIds.Add(mention.EntityId);
        }

        var excludedByType = new Dictionary<EntityType, int>();
        if (_coverage is not null)
        {
            await foreach (var entry in _coverage.GetAllEntriesAsync(cancellationToken).ConfigureAwait(false))
            {
                if (entry.Status == CoverageItemStatus.Analyzed)
                {
                    continue;
                }

                if (!Enum.TryParse<EntityType>(entry.ItemType, ignoreCase: true, out var type))
                {
                    continue;
                }

                excludedByType[type] = excludedByType.GetValueOrDefault(type) + 1;
            }
        }

        var rows = new List<EntityTypeCoverage>();
        var unmentioned = new List<UnmentionedEntity>();

        foreach (var type in factsByType.Keys.OrderBy(type => type.ToString(), StringComparer.Ordinal))
        {
            var facts = factsByType[type];
            var documented = facts.Count(fact => mentionedIds.Contains(fact.Id.Value));

            foreach (var fact in facts.Where(fact => !mentionedIds.Contains(fact.Id.Value)))
            {
                unmentioned.Add(new UnmentionedEntity(fact.Id.Value, type, fact.Name, DescribeLocation(fact.Location)));
            }

            var excluded = excludedByType.GetValueOrDefault(type);
            if (facts.Count > 0 || documented > 0 || excluded > 0)
            {
                rows.Add(new EntityTypeCoverage(type, facts.Count, documented, excluded));
            }
        }

        var isComplete = unmentioned.Count == 0 && rows.All(row => row.Excluded == 0);
        return new EntityCoverageReport(rows, unmentioned, isComplete);
    }

    private static string DescribeLocation(SourceLocation location)
    {
        if (!string.IsNullOrWhiteSpace(location.FilePath))
        {
            return location.LineNumber.HasValue ? $"{location.FilePath}:{location.LineNumber}" : location.FilePath;
        }

        return location.DatabaseObject ?? location.DocumentLocation ?? string.Empty;
    }
}
