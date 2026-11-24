using AppBrief.Contracts.Facts;

namespace AppBrief.Contracts.Coverage;

/// <summary>
/// One document section that mentions an entity (FR-FACT-05).
/// </summary>
/// <param name="EntityId">Fact Store entity identifier.</param>
/// <param name="DocumentNumber">Document catalog number, 1 to 16.</param>
/// <param name="SectionTitle">Section of the document that relies on the entity.</param>
public sealed record EntityMention(string EntityId, int DocumentNumber, string SectionTitle);

/// <summary>
/// Per entity type counts of found, documented and excluded entities (FR-QG-03).
/// </summary>
/// <param name="Type">Entity type.</param>
/// <param name="Found">Entities of this type in the Fact Store.</param>
/// <param name="Documented">Entities of this type mentioned in at least one section.</param>
/// <param name="Excluded">Items of this type recorded as excluded, with a reason.</param>
public sealed record EntityTypeCoverage(EntityType Type, int Found, int Documented, int Excluded);

/// <summary>
/// An entity no generated section mentions (FR-FACT-05).
/// </summary>
/// <param name="EntityId">Entity identifier.</param>
/// <param name="Type">Entity type.</param>
/// <param name="Name">Display name.</param>
/// <param name="Location">Where the entity was found.</param>
public sealed record UnmentionedEntity(string EntityId, EntityType Type, string Name, string Location);

/// <summary>
/// Deterministic coverage report over entities and documents (FR-FACT-05, FR-QG-03).
/// </summary>
/// <param name="Rows">Per entity type counts, ordered by type.</param>
/// <param name="Unmentioned">Entities no section mentions, ordered by type then name.</param>
/// <param name="IsComplete">True only when nothing is unmentioned and nothing is excluded.</param>
public sealed record EntityCoverageReport(
    IReadOnlyList<EntityTypeCoverage> Rows,
    IReadOnlyList<UnmentionedEntity> Unmentioned,
    bool IsComplete)
{
    /// <summary>Gets the total number of entities found across all types.</summary>
    public int TotalFound => Rows.Sum(row => row.Found);

    /// <summary>Gets the total number of entities mentioned in at least one section.</summary>
    public int TotalDocumented => Rows.Sum(row => row.Documented);

    /// <summary>Gets the total number of excluded items.</summary>
    public int TotalExcluded => Rows.Sum(row => row.Excluded);
}

/// <summary>
/// Stores which document sections mention which entities, so nothing extracted is silently left out
/// (FR-FACT-05).
/// </summary>
public interface IEntityCoverageLedger
{
    /// <summary>
    /// Records mentions. Recording the same mention twice leaves one row.
    /// </summary>
    /// <param name="mentions">Mentions to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask RecordMentionsAsync(IEnumerable<EntityMention> mentions, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads recorded mentions in document, section and entity order.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    IAsyncEnumerable<EntityMention> GetMentionsAsync(CancellationToken cancellationToken = default);
}
