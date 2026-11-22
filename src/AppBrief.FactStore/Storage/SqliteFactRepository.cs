using System.Data;
using System.Runtime.CompilerServices;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;
using AppBrief.FactStore.Migrations;
using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// SQLite implementation of the Fact Store repository (FR-FACT-01..04, FR-FAC-08..10, NFR-REL-01, NFR-REL-03, NFR-REL-04).
/// All queries use explicit ORDER BY on deterministic keys (no free-text search).
/// Precedence resolution: HumanApproved > UserCorrection > Extracted > AiInference.
/// Crash-safe single-file SQLite database configured with rollback journal and synchronous=FULL.
/// </summary>
public sealed class SqliteFactRepository : IFactRepository
{
    private readonly string _databasePath;
    private SqliteConnection? _connection;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public SqliteFactRepository(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = Path.GetFullPath(databasePath);
    }

    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection != null)
            {
                return;
            }

            var dir = Path.GetDirectoryName(_databasePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = _databasePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            }.ToString();

            _connection = new SqliteConnection(connectionString);
            await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            // Configure single-file crash safety settings (Rollback journal + synchronous=FULL)
            using (var pragmaCmd = _connection.CreateCommand())
            {
                pragmaCmd.CommandText = """
                    PRAGMA journal_mode = DELETE;
                    PRAGMA synchronous = FULL;
                    PRAGMA foreign_keys = ON;
                    """;
                await pragmaCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Execute migrations
            var runner = new MigrationRunner();
            runner.Migrate(_connection);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask SaveEntityFactAsync(
        EntityRecord entity,
        ProvenanceRecord provenance,
        IEnumerable<RelationshipRecord>? relationships = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(provenance);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var transaction = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                try
                {
                    await InsertEntityAsync(entity, transaction, cancellationToken).ConfigureAwait(false);
                    await InsertProvenanceAsync(provenance, transaction, cancellationToken).ConfigureAwait(false);

                    if (relationships != null)
                    {
                        foreach (var rel in relationships)
                        {
                            await InsertRelationshipAsync(rel, transaction, cancellationToken).ConfigureAwait(false);
                        }
                    }

                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    throw;
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask SaveBatchAsync(
        IEnumerable<(EntityRecord Entity, ProvenanceRecord Provenance, IEnumerable<RelationshipRecord>? Relationships)> facts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(facts);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var transaction = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (transaction.ConfigureAwait(false))
            {
                try
                {
                    foreach (var item in facts)
                    {
                        await InsertEntityAsync(item.Entity, transaction, cancellationToken).ConfigureAwait(false);
                        await InsertProvenanceAsync(item.Provenance, transaction, cancellationToken).ConfigureAwait(false);

                        if (item.Relationships != null)
                        {
                            foreach (var rel in item.Relationships)
                            {
                                await InsertRelationshipAsync(rel, transaction, cancellationToken).ConfigureAwait(false);
                            }
                        }
                    }

                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    throw;
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask<ResolvedEntityFact?> GetEntityByIdAsync(EntityId id, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Highest precedence provenance query: ORDER BY p.layer DESC, p.id DESC LIMIT 1
            const string sql = """
                SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                       p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                       p.file_path, p.line_number, p.database_object, p.document_location
                FROM entities e
                JOIN (
                    SELECT * FROM provenances
                    WHERE entity_id = @id
                    ORDER BY layer DESC, id DESC
                    LIMIT 1
                ) p ON e.id = p.entity_id
                WHERE e.id = @id;
                """;

            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@id", id.Value);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return ReadResolvedEntity(reader);
            }

            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async IAsyncEnumerable<ResolvedEntityFact> QueryByEntityTypeAsync(
        string entityType,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        // Deterministic query: explicit ORDER BY e.name ASC, e.id ASC
        // Precedence: window function or subquery partitioned by entity_id ORDER BY layer DESC, id DESC
        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (PARTITION BY entity_id ORDER BY layer DESC, id DESC) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE e.entity_type = @entityType
            ORDER BY e.name ASC, e.id ASC;
            """;

        var results = new List<ResolvedEntityFact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@entityType", entityType.Trim());

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadResolvedEntity(reader));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var fact in results)
        {
            yield return fact;
        }
    }

    public async IAsyncEnumerable<ResolvedEntityFact> QueryBySourceFileAsync(
        string sourceFilePath,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (PARTITION BY entity_id ORDER BY layer DESC, id DESC) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE p.file_path = @filePath
            ORDER BY p.line_number ASC, e.name ASC, e.id ASC;
            """;

        var results = new List<ResolvedEntityFact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@filePath", sourceFilePath.Trim());

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadResolvedEntity(reader));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var fact in results)
        {
            yield return fact;
        }
    }

    public async IAsyncEnumerable<RelationshipRecord> QueryOutgoingRelationshipsAsync(
        EntityId sourceId,
        string? relationshipType = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        var sql = string.IsNullOrEmpty(relationshipType)
            ? """
                SELECT source_id, target_id, relationship_type, metadata_json
                FROM relationships
                WHERE source_id = @sourceId
                ORDER BY relationship_type ASC, target_id ASC;
                """
            : """
                SELECT source_id, target_id, relationship_type, metadata_json
                FROM relationships
                WHERE source_id = @sourceId AND relationship_type = @relType
                ORDER BY target_id ASC;
                """;

        var results = new List<RelationshipRecord>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@sourceId", sourceId.Value);
            if (!string.IsNullOrEmpty(relationshipType))
            {
                cmd.Parameters.AddWithValue("@relType", relationshipType.Trim());
            }

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var isMetadataNull = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false);
                results.Add(new RelationshipRecord(
                    SourceId: new EntityId(reader.GetString(0)),
                    TargetId: new EntityId(reader.GetString(1)),
                    RelationshipType: reader.GetString(2),
                    MetadataJson: isMetadataNull ? null : reader.GetString(3)
                ));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var rel in results)
        {
            yield return rel;
        }
    }

    public async IAsyncEnumerable<RelationshipRecord> QueryIncomingRelationshipsAsync(
        EntityId targetId,
        string? relationshipType = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        var sql = string.IsNullOrEmpty(relationshipType)
            ? """
                SELECT source_id, target_id, relationship_type, metadata_json
                FROM relationships
                WHERE target_id = @targetId
                ORDER BY relationship_type ASC, source_id ASC;
                """
            : """
                SELECT source_id, target_id, relationship_type, metadata_json
                FROM relationships
                WHERE target_id = @targetId AND relationship_type = @relType
                ORDER BY source_id ASC;
                """;

        var results = new List<RelationshipRecord>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@targetId", targetId.Value);
            if (!string.IsNullOrEmpty(relationshipType))
            {
                cmd.Parameters.AddWithValue("@relType", relationshipType.Trim());
            }

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var isMetadataNull = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false);
                results.Add(new RelationshipRecord(
                    SourceId: new EntityId(reader.GetString(0)),
                    TargetId: new EntityId(reader.GetString(1)),
                    RelationshipType: reader.GetString(2),
                    MetadataJson: isMetadataNull ? null : reader.GetString(3)
                ));
            }
        }
        finally
        {
            _lock.Release();
        }

        foreach (var rel in results)
        {
            yield return rel;
        }
    }

    private static async ValueTask InsertEntityAsync(EntityRecord entity, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        // Enforce secret masking (FR-QG-05)
        var maskedName = SecretMasker.Mask(entity.Name);
        var maskedDisplay = entity.DisplayDataJson == null ? null : SecretMasker.Mask(entity.DisplayDataJson);

        const string sql = """
            INSERT INTO entities (id, entity_type, natural_key, name, display_data_json)
            VALUES (@id, @entityType, @naturalKey, @name, @displayJson)
            ON CONFLICT(id) DO UPDATE SET
                name = excluded.name,
                display_data_json = excluded.display_data_json;
            """;

        using var cmd = transaction.Connection!.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@id", entity.Id.Value);
        cmd.Parameters.AddWithValue("@entityType", entity.EntityType);
        cmd.Parameters.AddWithValue("@naturalKey", entity.NaturalKey);
        cmd.Parameters.AddWithValue("@name", maskedName);
        cmd.Parameters.AddWithValue("@displayJson", (object?)maskedDisplay ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask InsertProvenanceAsync(ProvenanceRecord provenance, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO provenances (
                entity_id, layer, confidence, extraction_method, run_version, source_hash,
                file_path, line_number, database_object, document_location
            ) VALUES (
                @entityId, @layer, @confidence, @method, @runVersion, @sourceHash,
                @filePath, @line, @dbObj, @docLoc
            );
            """;

        using var cmd = transaction.Connection!.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@entityId", provenance.EntityId.Value);
        cmd.Parameters.AddWithValue("@layer", (int)provenance.Layer);
        cmd.Parameters.AddWithValue("@confidence", (int)provenance.Confidence);
        cmd.Parameters.AddWithValue("@method", provenance.ExtractionMethod);
        cmd.Parameters.AddWithValue("@runVersion", provenance.RunVersion);
        cmd.Parameters.AddWithValue("@sourceHash", provenance.SourceHash);
        cmd.Parameters.AddWithValue("@filePath", (object?)provenance.Location.FilePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@line", (object?)provenance.Location.LineNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@dbObj", (object?)provenance.Location.DatabaseObject ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@docLoc", (object?)provenance.Location.DocumentLocation ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask InsertRelationshipAsync(RelationshipRecord rel, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        var maskedMetadata = rel.MetadataJson == null ? null : SecretMasker.Mask(rel.MetadataJson);

        const string sql = """
            INSERT INTO relationships (source_id, target_id, relationship_type, metadata_json)
            VALUES (@sourceId, @targetId, @relType, @metadata)
            ON CONFLICT(source_id, target_id, relationship_type) DO UPDATE SET
                metadata_json = excluded.metadata_json;
            """;

        using var cmd = transaction.Connection!.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@sourceId", rel.SourceId.Value);
        cmd.Parameters.AddWithValue("@targetId", rel.TargetId.Value);
        cmd.Parameters.AddWithValue("@relType", rel.RelationshipType);
        cmd.Parameters.AddWithValue("@metadata", (object?)maskedMetadata ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static ResolvedEntityFact ReadResolvedEntity(SqliteDataReader reader)
    {
        var id = new EntityId(reader.GetString(0));
        var entityType = reader.GetString(1);
        var naturalKey = reader.GetString(2);
        var name = reader.GetString(3);
        var displayDataJson = reader.IsDBNull(4) ? null : reader.GetString(4);

        var layer = (FactLayer)reader.GetInt32(5);
        var confidence = (ConfidenceLabel)reader.GetInt32(6);
        var extractionMethod = reader.GetString(7);
        var runVersion = reader.GetString(8);
        var sourceHash = reader.GetString(9);

        var filePath = reader.IsDBNull(10) ? null : reader.GetString(10);
        var line = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11);
        var dbObj = reader.IsDBNull(12) ? null : reader.GetString(12);
        var docLoc = reader.IsDBNull(13) ? null : reader.GetString(13);

        var entity = new EntityRecord(id, entityType, naturalKey, name, displayDataJson);
        var provenance = new ProvenanceRecord(
            EntityId: id,
            Layer: layer,
            Confidence: confidence,
            ExtractionMethod: extractionMethod,
            RunVersion: runVersion,
            SourceHash: sourceHash,
            Location: new SourceLocation(filePath, line, dbObj, docLoc));

        return new ResolvedEntityFact(entity, provenance);
    }

    private async ValueTask EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connection == null)
        {
            await InitializeAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _lock.Dispose();
        _connection?.Dispose();
        _disposed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _lock.Dispose();
        if (_connection != null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
        }
        _disposed = true;
    }
}
