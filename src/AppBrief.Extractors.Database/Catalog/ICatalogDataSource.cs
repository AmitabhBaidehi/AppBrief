namespace AppBrief.Extractors.Database.Catalog;

/// <summary>
/// Abstraction for retrieving database catalog metadata (enables offline unit testing with fake catalog data).
/// </summary>
public interface ICatalogDataSource
{
    ValueTask<DatabaseCatalogSnapshot> LoadCatalogSnapshotAsync(
        bool includePartitionStats = false,
        CancellationToken cancellationToken = default);
}
