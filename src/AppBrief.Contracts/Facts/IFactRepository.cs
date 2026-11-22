namespace AppBrief.Contracts.Facts;

/// <summary>
/// Composite query result representing an entity, its provenance, and optional related edges.
/// </summary>
public sealed record ResolvedEntityFact(
    EntityRecord Entity,
    ProvenanceRecord Provenance);

/// <summary>
/// Repository contract for querying and storing facts with deterministic semantics (FR-FACT-01..04, FR-FAC-08..10).
/// </summary>
public interface IFactRepository : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Connects to and initializes the Fact Store database, running any necessary forward-only migrations.
    /// </summary>
    ValueTask InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes an entity with its associated provenance and optional relationships in a single atomic transaction.
    /// Enforces secret masking on all persisted values.
    /// </summary>
    ValueTask SaveEntityFactAsync(
        EntityRecord entity,
        ProvenanceRecord provenance,
        IEnumerable<RelationshipRecord>? relationships = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a batch of entity facts in a single atomic transaction.
    /// </summary>
    ValueTask SaveBatchAsync(
        IEnumerable<(EntityRecord Entity, ProvenanceRecord Provenance, IEnumerable<RelationshipRecord>? Relationships)> facts,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an entity by its deterministic identifier with its highest-precedence provenance.
    /// </summary>
    ValueTask<ResolvedEntityFact?> GetEntityByIdAsync(EntityId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries all entities of a specified type with deterministic ORDER BY sorting.
    /// Precedence resolution: HumanApproved > UserCorrection > Extracted > AiInference.
    /// </summary>
    IAsyncEnumerable<ResolvedEntityFact> QueryByEntityTypeAsync(string entityType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries all entities originating from a specific source file path with deterministic ORDER BY sorting.
    /// </summary>
    IAsyncEnumerable<ResolvedEntityFact> QueryBySourceFileAsync(string sourceFilePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries outgoing relationships originating from a specified source entity.
    /// </summary>
    IAsyncEnumerable<RelationshipRecord> QueryOutgoingRelationshipsAsync(EntityId sourceId, string? relationshipType = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries incoming relationships pointing to a specified target entity.
    /// </summary>
    IAsyncEnumerable<RelationshipRecord> QueryIncomingRelationshipsAsync(EntityId targetId, string? relationshipType = null, CancellationToken cancellationToken = default);
}
