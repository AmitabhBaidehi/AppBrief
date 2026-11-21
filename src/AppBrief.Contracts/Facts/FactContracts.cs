namespace AppBrief.Contracts.Facts;

/// <summary>
/// Indicates the verification confidence of an extracted or inferred fact or requirement.
/// </summary>
public enum ConfidenceLabel
{
    /// <summary>
    /// Observed directly in source code, configuration, or database schema.
    /// </summary>
    Confirmed,

    /// <summary>
    /// Inferred via code analysis, call graphs, or heuristics. Requires expert review.
    /// </summary>
    Inferred,

    /// <summary>
    /// Conflicting evidence, unresolved dependency, or scan/image low-confidence source.
    /// </summary>
    NeedsReview
}

/// <summary>
/// Origin provenance of a fact record.
/// </summary>
public enum FactOrigin
{
    /// <summary>
    /// Fact extracted directly by code or database analyzers.
    /// </summary>
    Extracted,

    /// <summary>
    /// User supplied manual override or correction.
    /// </summary>
    UserCorrection,

    /// <summary>
    /// Synthesized via AI reasoning or semantic heuristics.
    /// </summary>
    AiInference,

    /// <summary>
    /// Validated and approved by an architect or human reviewer.
    /// </summary>
    HumanApproved
}

/// <summary>
/// Stable, deterministic identifier for an entity in the Fact Store.
/// </summary>
/// <param name="Value">The canonical string representation of the entity identifier.</param>
public readonly record struct EntityId(string Value)
{
    /// <summary>
    /// Returns the string value of the identifier.
    /// </summary>
    public override string ToString() => Value;
}

/// <summary>
/// Identifies the physical or logical source location of an extracted fact.
/// </summary>
/// <param name="FilePath">Relative or absolute path of the source file, if applicable.</param>
/// <param name="LineNumber">Line number in the source file, if applicable.</param>
/// <param name="DatabaseObject">Qualified database object name (e.g. dbo.Orders), if applicable.</param>
/// <param name="DocumentLocation">Supplied document page, sheet, slide or section, if applicable.</param>
public sealed record SourceLocation(
    string? FilePath = null,
    int? LineNumber = null,
    string? DatabaseObject = null,
    string? DocumentLocation = null);

/// <summary>
/// Represents an immutable fact stored within the Fact Store.
/// </summary>
/// <param name="Id">Stable, deterministic entity identifier.</param>
/// <param name="EntityType">Classification of entity (e.g., Project, Type, Table, Route).</param>
/// <param name="Origin">Provenance origin of the fact.</param>
/// <param name="Confidence">Assigned confidence rating.</param>
/// <param name="Location">Source origin location.</param>
/// <param name="SourceHash">SHA-256 hash of the input source for incremental analysis.</param>
/// <param name="ExtractionMethod">Name or identifier of the extractor that produced the fact.</param>
/// <param name="RunVersion">Identifier or revision of the analysis run.</param>
public sealed record FactRecord(
    EntityId Id,
    string EntityType,
    FactOrigin Origin,
    ConfidenceLabel Confidence,
    SourceLocation Location,
    string SourceHash,
    string ExtractionMethod,
    string RunVersion);

/// <summary>
/// Writer interface for registering facts in the Fact Store.
/// </summary>
public interface IFactWriter
{
    /// <summary>
    /// Records a new or updated fact into the store atomically.
    /// </summary>
    /// <param name="fact">The fact record to write.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask WriteFactAsync(FactRecord fact, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records a batch of facts into the store atomically.
    /// </summary>
    /// <param name="facts">The collection of facts to write.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask WriteFactsAsync(IEnumerable<FactRecord> facts, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reader interface for querying facts from the Fact Store using deterministic criteria.
/// </summary>
public interface IFactReader
{
    /// <summary>
    /// Retrieves a fact by its deterministic identifier.
    /// </summary>
    /// <param name="id">The entity identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    ValueTask<FactRecord?> GetByIdAsync(EntityId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries facts matching an entity type classification.
    /// </summary>
    /// <param name="entityType">The entity type name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    IAsyncEnumerable<FactRecord> QueryByTypeAsync(string entityType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries related facts connected to a given entity.
    /// </summary>
    /// <param name="sourceId">The source entity identifier.</param>
    /// <param name="relationshipType">The relationship classification (e.g., Calls, References, Implements).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    IAsyncEnumerable<FactRecord> QueryRelationshipsAsync(EntityId sourceId, string relationshipType, CancellationToken cancellationToken = default);
}
