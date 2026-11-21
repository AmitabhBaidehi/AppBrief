using AppBrief.Contracts.Facts;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// Placeholder for SQLite-backed fact store to be implemented in Milestone M2.
/// </summary>
public sealed class SqliteFactStorePlaceholder : IFactWriter, IFactReader
{
    /// <inheritdoc />
    public ValueTask WriteFactAsync(FactRecord fact, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Fact Store implementation is scheduled for Milestone M2.");
    }

    /// <inheritdoc />
    public ValueTask WriteFactsAsync(IEnumerable<FactRecord> facts, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Fact Store implementation is scheduled for Milestone M2.");
    }

    /// <inheritdoc />
    public ValueTask<FactRecord?> GetByIdAsync(EntityId id, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Fact Store implementation is scheduled for Milestone M2.");
    }

    /// <inheritdoc />
    public IAsyncEnumerable<FactRecord> QueryByTypeAsync(string entityType, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Fact Store implementation is scheduled for Milestone M2.");
    }

    /// <inheritdoc />
    public IAsyncEnumerable<FactRecord> QueryRelationshipsAsync(EntityId sourceId, string relationshipType, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Fact Store implementation is scheduled for Milestone M2.");
    }
}
