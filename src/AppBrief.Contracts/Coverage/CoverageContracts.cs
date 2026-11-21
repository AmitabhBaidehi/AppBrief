using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Coverage;

/// <summary>
/// Status of an input item or pattern in the analysis coverage ledger (FR-COV-02).
/// </summary>
public enum CoverageItemStatus
{
    /// <summary>
    /// Item parsed and facts extracted.
    /// </summary>
    Analyzed,

    /// <summary>
    /// Item skipped due to user exclusion or configuration.
    /// </summary>
    Skipped,

    /// <summary>
    /// Parsing failed due to syntax or file error.
    /// </summary>
    Failed,

    /// <summary>
    /// Item uses an unsupported or partially supported language or framework construct.
    /// </summary>
    Unsupported,

    /// <summary>
    /// External assembly or reference was missing, preventing full semantic resolution.
    /// </summary>
    Unresolved
}

/// <summary>
/// Entry in the coverage ledger recording analysis status.
/// </summary>
/// <param name="ItemIdentifier">Path, object name, or identifier of the item.</param>
/// <param name="ItemType">Classification of the item (e.g. SourceFile, Table, StoredProcedure).</param>
/// <param name="Status">Coverage status.</param>
/// <param name="Reason">Detailed explanation when status is not Analyzed.</param>
/// <param name="RelatedEntityId">Optional associated entity identifier in the Fact Store.</param>
public sealed record CoverageEntry(
    string ItemIdentifier,
    string ItemType,
    CoverageItemStatus Status,
    string? Reason = null,
    EntityId? RelatedEntityId = null);

/// <summary>
/// Ledger tracking coverage and documentation mentions of all extracted entities (FR-FACT-05, FR-COV-02).
/// </summary>
public interface ICoverageLedger
{
    /// <summary>
    /// Records or updates an item's coverage status.
    /// </summary>
    /// <param name="entry">Coverage entry to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask RecordEntryAsync(CoverageEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all recorded coverage entries.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    IAsyncEnumerable<CoverageEntry> GetAllEntriesAsync(CancellationToken cancellationToken = default);
}
