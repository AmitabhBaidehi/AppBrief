using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using AppBrief.Contracts.Facts;
using AppBrief.Core.Security;
using AppBrief.FactStore.Migrations;
using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Storage;

/// <summary>
/// SQLite implementation of IFactStore per FR-FACT-01..04, FR-FAC-08..10.
/// Manages schema creation, migrations, transaction-wrapped writes, precedence resolution,
/// conflict recording, and typed deterministic queries.
/// </summary>
public sealed class SqliteFactStore : IFactStore
{
    private readonly string _databasePath;
    private SqliteConnection? _connection;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public SqliteFactStore(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = Path.GetFullPath(databasePath);
    }

    public async ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection != null) return;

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

            using (var pragmaCmd = _connection.CreateCommand())
            {
                pragmaCmd.CommandText = """
                    PRAGMA journal_mode = DELETE;
                    PRAGMA synchronous = FULL;
                    PRAGMA foreign_keys = ON;
                    """;
                await pragmaCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            var runner = new MigrationRunner();
            runner.Migrate(_connection);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask SaveFactAsync(
        Fact fact,
        IEnumerable<Relationship>? relationships = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fact);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var tx = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tx.ConfigureAwait(false))
            {
                try
                {
                    await WriteFactInternalAsync(fact, tx, cancellationToken).ConfigureAwait(false);

                    if (relationships != null)
                    {
                        foreach (var rel in relationships)
                        {
                            await WriteRelationshipInternalAsync(rel, tx, cancellationToken).ConfigureAwait(false);
                        }
                    }

                    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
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
        IEnumerable<(Fact Fact, IEnumerable<Relationship>? Relationships)> facts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(facts);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var tx = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tx.ConfigureAwait(false))
            {
                try
                {
                    foreach (var (fact, relationships) in facts)
                    {
                        await WriteFactInternalAsync(fact, tx, cancellationToken).ConfigureAwait(false);

                        if (relationships != null)
                        {
                            foreach (var rel in relationships)
                            {
                                await WriteRelationshipInternalAsync(rel, tx, cancellationToken).ConfigureAwait(false);
                            }
                        }
                    }

                    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    throw;
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask<Fact?> GetFactByIdAsync(EntityId id, CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            const string sql = """
                SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                       p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                       p.file_path, p.line_number, p.database_object, p.document_location
                FROM entities e
                JOIN (
                    SELECT * FROM provenances
                    WHERE entity_id = @id
                    ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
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
                return ReadFact(reader);
            }

            return null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async IAsyncEnumerable<Fact> QueryByTypeAsync(
        EntityType type,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        // MARKER: WINNER_SELECTION_SQL_START
        const string sql = """
            WITH RankedProvenance AS (
                SELECT p.*,
                       ROW_NUMBER() OVER (
                           PARTITION BY p.entity_id
                           ORDER BY p.layer DESC, p.confidence ASC, IFNULL(p.file_path, '') ASC, IFNULL(p.line_number, -1) ASC, IFNULL(p.database_object, '') ASC, IFNULL(p.document_location, '') ASC, p.extraction_method ASC
                       ) as rn
                FROM provenances p
                JOIN entities e_filter ON e_filter.id = p.entity_id
                WHERE e_filter.entity_type = @entityType
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE e.entity_type = @entityType
            ORDER BY e.name ASC, e.id ASC;
            """;
        // MARKER: WINNER_SELECTION_SQL_END

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@entityType", type.ToString());

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async IAsyncEnumerable<Fact> QueryByModuleAsync(
        string moduleName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (
                           PARTITION BY entity_id
                           ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
                       ) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE (p.file_path LIKE @modulePrefix OR e.natural_key LIKE @modulePrefix)
            ORDER BY e.name ASC, e.id ASC;
            """;

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@modulePrefix", $"%{moduleName}%");

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async IAsyncEnumerable<Fact> QueryByLayerAsync(
        FactKind kind,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        int layer = ToLayer(kind);
        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (
                           PARTITION BY entity_id
                           ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
                       ) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE p.layer = @layer
            ORDER BY e.name ASC, e.id ASC;
            """;

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@layer", layer);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async IAsyncEnumerable<Fact> QueryByFeatureAsync(
        string featureKey,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(featureKey);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (
                           PARTITION BY entity_id
                           ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
                       ) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE e.natural_key LIKE @featurePattern OR e.display_data_json LIKE @featurePattern
            ORDER BY e.name ASC, e.id ASC;
            """;

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@featurePattern", $"%{featureKey}%");

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async IAsyncEnumerable<Fact> QueryByTableAsync(
        string tableName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            WITH RankedProvenance AS (
                SELECT *,
                       ROW_NUMBER() OVER (
                           PARTITION BY entity_id
                           ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
                       ) as rn
                FROM provenances
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE (e.entity_type = 'Table' AND e.name = @tableName)
               OR (p.database_object = @tableName)
            ORDER BY e.name ASC, e.id ASC;
            """;

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@tableName", tableName);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async ValueTask<EntityId> EnsureUnresolvedAsync(
        EntityType expectedType,
        string naturalKey,
        string hintName,
        SourceLocation referencedFrom,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(naturalKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(hintName);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        var id = EntityIdGenerator.Compute(EntityType.UnresolvedReference, naturalKey);
        var maskedHint = SecretMasker.Mask(hintName);
        var displayDataJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            expectedType = expectedType.ToString(),
            hintName = maskedHint,
            reason
        });

        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var tx = (SqliteTransaction)await _connection!.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tx.ConfigureAwait(false))
            {
                try
                {
                    const string checkSql = "SELECT id FROM entities WHERE id = @id LIMIT 1;";
                    using (var checkCmd = _connection.CreateCommand())
                    {
                        checkCmd.Transaction = tx;
                        checkCmd.CommandText = checkSql;
                        checkCmd.Parameters.AddWithValue("@id", id.Value);
                        var existing = await checkCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                        if (existing == null)
                        {
                            const string entitySql = """
                                INSERT INTO entities (id, entity_type, natural_key, name, display_data_json)
                                VALUES (@id, @entityType, @naturalKey, @name, @displayData);
                                """;
                            using var cmd = _connection.CreateCommand();
                            cmd.Transaction = tx;
                            cmd.CommandText = entitySql;
                            cmd.Parameters.AddWithValue("@id", id.Value);
                            cmd.Parameters.AddWithValue("@entityType", EntityType.UnresolvedReference.ToString());
                            cmd.Parameters.AddWithValue("@naturalKey", naturalKey);
                            cmd.Parameters.AddWithValue("@name", maskedHint);
                            cmd.Parameters.AddWithValue("@displayData", displayDataJson);
                            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                        }
                    }

                    // Check if an identical provenance for this reference location already exists
                    const string provCheckSql = """
                        SELECT id FROM provenances
                        WHERE entity_id = @entityId
                          AND layer = @layer
                          AND (file_path IS @filePath OR (file_path IS NULL AND @filePath IS NULL))
                          AND (line_number IS @line OR (line_number IS NULL AND @line IS NULL))
                          AND (database_object IS @dbObj OR (database_object IS NULL AND @dbObj IS NULL))
                          AND (document_location IS @docLoc OR (document_location IS NULL AND @docLoc IS NULL))
                        LIMIT 1;
                        """;
                    using (var provCheckCmd = _connection.CreateCommand())
                    {
                        provCheckCmd.Transaction = tx;
                        provCheckCmd.CommandText = provCheckSql;
                        provCheckCmd.Parameters.AddWithValue("@entityId", id.Value);
                        provCheckCmd.Parameters.AddWithValue("@layer", (int)FactKind.Extracted);
                        provCheckCmd.Parameters.AddWithValue("@filePath", (object?)referencedFrom.FilePath ?? DBNull.Value);
                        provCheckCmd.Parameters.AddWithValue("@line", (object?)referencedFrom.LineNumber ?? DBNull.Value);
                        provCheckCmd.Parameters.AddWithValue("@dbObj", (object?)referencedFrom.DatabaseObject ?? DBNull.Value);
                        provCheckCmd.Parameters.AddWithValue("@docLoc", (object?)referencedFrom.DocumentLocation ?? DBNull.Value);

                        var existingProv = await provCheckCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                        if (existingProv == null)
                        {
                            const string provSql = """
                                INSERT INTO provenances (
                                    entity_id, layer, confidence, extraction_method, run_version, source_hash,
                                    file_path, line_number, database_object, document_location
                                )
                                VALUES (
                                    @entityId, @layer, @confidence, @method, @runVersion, @sourceHash,
                                    @filePath, @line, @dbObj, @docLoc
                                );
                                """;
                            using var provCmd = _connection.CreateCommand();
                            provCmd.Transaction = tx;
                            provCmd.CommandText = provSql;
                            provCmd.Parameters.AddWithValue("@entityId", id.Value);
                            provCmd.Parameters.AddWithValue("@layer", (int)FactKind.Extracted); // Layer 2
                            provCmd.Parameters.AddWithValue("@confidence", (int)Confidence.NeedsReview);
                            provCmd.Parameters.AddWithValue("@method", $"UnresolvedReference: {reason}");
                            provCmd.Parameters.AddWithValue("@runVersion", "1.0.0");
                            provCmd.Parameters.AddWithValue("@sourceHash", id.Value);
                            provCmd.Parameters.AddWithValue("@filePath", (object?)referencedFrom.FilePath ?? DBNull.Value);
                            provCmd.Parameters.AddWithValue("@line", (object?)referencedFrom.LineNumber ?? DBNull.Value);
                            provCmd.Parameters.AddWithValue("@dbObj", (object?)referencedFrom.DatabaseObject ?? DBNull.Value);
                            provCmd.Parameters.AddWithValue("@docLoc", (object?)referencedFrom.DocumentLocation ?? DBNull.Value);
                            await provCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                        }
                    }

                    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                    return id;
                }
                catch
                {
                    await tx.RollbackAsync(cancellationToken).ConfigureAwait(false);
                    throw;
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    public async IAsyncEnumerable<Fact> QueryUnresolvedAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        // MARKER: WINNER_SELECTION_SQL_START
        const string sql = """
            WITH RankedProvenance AS (
                SELECT p.*,
                       ROW_NUMBER() OVER (
                           PARTITION BY p.entity_id
                           ORDER BY p.layer DESC, p.confidence ASC, IFNULL(p.file_path, '') ASC, IFNULL(p.line_number, -1) ASC, IFNULL(p.database_object, '') ASC, IFNULL(p.document_location, '') ASC, p.extraction_method ASC
                       ) as rn
                FROM provenances p
                JOIN entities e_filter ON e_filter.id = p.entity_id
                WHERE e_filter.entity_type = @entityType
            )
            SELECT e.id, e.entity_type, e.natural_key, e.name, e.display_data_json,
                   p.layer, p.confidence, p.extraction_method, p.run_version, p.source_hash,
                   p.file_path, p.line_number, p.database_object, p.document_location
            FROM entities e
            JOIN RankedProvenance p ON e.id = p.entity_id AND p.rn = 1
            WHERE e.entity_type = @entityType
            ORDER BY e.name ASC, e.id ASC;
            """;
        // MARKER: WINNER_SELECTION_SQL_END

        var results = new List<Fact>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@entityType", EntityType.UnresolvedReference.ToString());

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(ReadFact(reader));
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

    public async IAsyncEnumerable<Relationship> QueryOutgoingRelationshipsAsync(
        EntityId sourceId,
        string? relationshipType = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT source_id, target_id, relationship_type, metadata_json,
                   confidence, layer, extraction_method, run_version, source_hash,
                   file_path, line_number
            FROM relationships
            WHERE source_id = @sourceId
              AND (@relType IS NULL OR relationship_type = @relType)
            ORDER BY target_id ASC, relationship_type ASC;
            """;

        var results = new List<Relationship>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@sourceId", sourceId.Value);
            cmd.Parameters.AddWithValue("@relType", (object?)relationshipType ?? DBNull.Value);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var metadata = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(3);
                var confidence = (Confidence)reader.GetInt32(4);
                var kind = ToFactKind(reader.GetInt32(5));
                var extractionMethod = reader.GetString(6);
                var runVersion = reader.GetString(7);
                var sourceHash = reader.GetString(8);
                var filePath = await reader.IsDBNullAsync(9, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(9);
                var line = await reader.IsDBNullAsync(10, cancellationToken).ConfigureAwait(false) ? (int?)null : reader.GetInt32(10);
                var location = (filePath != null || line.HasValue) ? new SourceLocation(filePath, line, null, null) : null;

                results.Add(new Relationship(
                    new EntityId(reader.GetString(0)),
                    new EntityId(reader.GetString(1)),
                    reader.GetString(2),
                    metadata,
                    kind,
                    confidence,
                    extractionMethod,
                    runVersion,
                    sourceHash,
                    location));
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

    public async IAsyncEnumerable<Relationship> QueryIncomingRelationshipsAsync(
        EntityId targetId,
        string? relationshipType = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT source_id, target_id, relationship_type, metadata_json,
                   confidence, layer, extraction_method, run_version, source_hash,
                   file_path, line_number
            FROM relationships
            WHERE target_id = @targetId
              AND (@relType IS NULL OR relationship_type = @relType)
            ORDER BY source_id ASC, relationship_type ASC;
            """;

        var results = new List<Relationship>();
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var cmd = _connection!.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@targetId", targetId.Value);
            cmd.Parameters.AddWithValue("@relType", (object?)relationshipType ?? DBNull.Value);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var metadata = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(3);
                var confidence = (Confidence)reader.GetInt32(4);
                var kind = ToFactKind(reader.GetInt32(5));
                var extractionMethod = reader.GetString(6);
                var runVersion = reader.GetString(7);
                var sourceHash = reader.GetString(8);
                var filePath = await reader.IsDBNullAsync(9, cancellationToken).ConfigureAwait(false) ? null : reader.GetString(9);
                var line = await reader.IsDBNullAsync(10, cancellationToken).ConfigureAwait(false) ? (int?)null : reader.GetInt32(10);
                var location = (filePath != null || line.HasValue) ? new SourceLocation(filePath, line, null, null) : null;

                results.Add(new Relationship(
                    new EntityId(reader.GetString(0)),
                    new EntityId(reader.GetString(1)),
                    reader.GetString(2),
                    metadata,
                    kind,
                    confidence,
                    extractionMethod,
                    runVersion,
                    sourceHash,
                    location));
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

    private static async ValueTask WriteFactInternalAsync(Fact fact, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        var maskedName = SecretMasker.Mask(fact.Name);
        var maskedDisplay = fact.DisplayDataJson == null ? null : SecretMasker.Mask(fact.DisplayDataJson);

        int incomingLayer = ToLayer(fact.Kind);

        // Check existing highest layer to determine precedence and record conflicts if necessary
        const string checkSql = """
            SELECT layer FROM provenances
            WHERE entity_id = @entityId
            ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC
            LIMIT 1;
            """;

        int? currentHighestLayer = null;
        using (var checkCmd = transaction.Connection!.CreateCommand())
        {
            checkCmd.Transaction = transaction;
            checkCmd.CommandText = checkSql;
            checkCmd.Parameters.AddWithValue("@entityId", fact.Id.Value);
            var result = await checkCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (result != null && result != DBNull.Value)
            {
                currentHighestLayer = Convert.ToInt32(result, CultureInfo.InvariantCulture);
            }
        }

        // Upsert entity
        const string entitySql = """
            INSERT INTO entities (id, entity_type, natural_key, name, display_data_json)
            VALUES (@id, @entityType, @naturalKey, @name, @displayData)
            ON CONFLICT(id) DO UPDATE SET
                entity_type = excluded.entity_type,
                natural_key = excluded.natural_key,
                name = CASE WHEN @incomingLayer >= IFNULL(@currentLayer, 0) THEN excluded.name ELSE entities.name END,
                display_data_json = CASE WHEN @incomingLayer >= IFNULL(@currentLayer, 0) THEN excluded.display_data_json ELSE entities.display_data_json END;
            """;

        using (var cmd = transaction.Connection!.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = entitySql;
            cmd.Parameters.AddWithValue("@id", fact.Id.Value);
            cmd.Parameters.AddWithValue("@entityType", fact.Type.ToString());
            cmd.Parameters.AddWithValue("@naturalKey", fact.NaturalKey);
            cmd.Parameters.AddWithValue("@name", maskedName);
            cmd.Parameters.AddWithValue("@displayData", (object?)maskedDisplay ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@incomingLayer", incomingLayer);
            cmd.Parameters.AddWithValue("@currentLayer", (object?)currentHighestLayer ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        // Upsert provenance: idempotent per (entity_id, layer, extraction_method, location)
        const string provSql = """
            INSERT INTO provenances (
                entity_id, layer, confidence, extraction_method, run_version, source_hash,
                file_path, line_number, database_object, document_location
            )
            VALUES (
                @entityId, @layer, @confidence, @method, @runVersion, @sourceHash,
                @filePath, @line, @dbObj, @docLoc
            )
            ON CONFLICT (
                entity_id,
                layer,
                extraction_method,
                COALESCE(file_path, ''),
                COALESCE(line_number, -1),
                COALESCE(database_object, ''),
                COALESCE(document_location, '')
            ) DO UPDATE SET
                confidence = excluded.confidence,
                run_version = excluded.run_version,
                source_hash = excluded.source_hash,
                created_at = strftime('%Y-%m-%dT%H:%M:%fZ', 'now');
            """;

        using (var cmd = transaction.Connection!.CreateCommand())
        {
            cmd.Transaction = transaction;
            cmd.CommandText = provSql;
            cmd.Parameters.AddWithValue("@entityId", fact.Id.Value);
            cmd.Parameters.AddWithValue("@layer", incomingLayer);
            cmd.Parameters.AddWithValue("@confidence", (int)fact.Confidence);
            cmd.Parameters.AddWithValue("@method", fact.ExtractionMethod);
            cmd.Parameters.AddWithValue("@runVersion", fact.RunVersion);
            cmd.Parameters.AddWithValue("@sourceHash", fact.SourceHash);
            cmd.Parameters.AddWithValue("@filePath", (object?)fact.Location.FilePath ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@line", (object?)fact.Location.LineNumber ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@dbObj", (object?)fact.Location.DatabaseObject ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@docLoc", (object?)fact.Location.DocumentLocation ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        // Record conflict row if layers differ
        if (currentHighestLayer.HasValue && currentHighestLayer.Value != incomingLayer)
        {
            int winningLayer = Math.Max(currentHighestLayer.Value, incomingLayer);
            int losingLayer = Math.Min(currentHighestLayer.Value, incomingLayer);

            var dedupePayload = $"{winningLayer}:{losingLayer}:{fact.ExtractionMethod}:{fact.SourceHash}:{maskedName}";
            var dedupeKey = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(dedupePayload)))[..24];

            const string conflictSql = """
                INSERT INTO fact_conflicts (entity_id, winning_layer, losing_layer, conflict_reason, dedupe_key)
                VALUES (@entityId, @winning, @losing, @reason, @dedupeKey)
                ON CONFLICT(entity_id, dedupe_key) DO UPDATE SET
                    conflict_reason = excluded.conflict_reason;
                """;

            using var cmd = transaction.Connection!.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = conflictSql;
            cmd.Parameters.AddWithValue("@entityId", fact.Id.Value);
            cmd.Parameters.AddWithValue("@winning", winningLayer);
            cmd.Parameters.AddWithValue("@losing", losingLayer);
            cmd.Parameters.AddWithValue("@reason", $"Precedence resolution: layer {winningLayer} wins over layer {losingLayer}");
            cmd.Parameters.AddWithValue("@dedupeKey", dedupeKey);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static async ValueTask WriteRelationshipInternalAsync(Relationship rel, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        var maskedMetadata = rel.MetadataJson == null ? null : SecretMasker.Mask(rel.MetadataJson);
        int incomingLayer = ToLayer(rel.Kind);
        int incomingConfidence = (int)rel.Confidence;

        // Relationship precedence logic: replace when incomingLayer > existing.layer, or equal layer with deterministic content tie-break
        const string checkSql = """
            SELECT confidence, layer, extraction_method, file_path, line_number
            FROM relationships
            WHERE source_id = @sourceId AND target_id = @targetId AND relationship_type = @relType
            LIMIT 1;
            """;

        bool shouldReplace = true;
        using (var checkCmd = transaction.Connection!.CreateCommand())
        {
            checkCmd.Transaction = transaction;
            checkCmd.CommandText = checkSql;
            checkCmd.Parameters.AddWithValue("@sourceId", rel.SourceId.Value);
            checkCmd.Parameters.AddWithValue("@targetId", rel.TargetId.Value);
            checkCmd.Parameters.AddWithValue("@relType", rel.RelationshipType);

            using var reader = await checkCmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var existingConfidence = reader.GetInt32(0);
                var existingLayer = reader.GetInt32(1);
                var existingMethod = reader.GetString(2);
                var existingFilePath = await reader.IsDBNullAsync(3, cancellationToken).ConfigureAwait(false) ? "" : reader.GetString(3);
                var existingLine = await reader.IsDBNullAsync(4, cancellationToken).ConfigureAwait(false) ? -1 : reader.GetInt32(4);

                var incomingFilePath = rel.Location?.FilePath ?? "";
                var incomingLine = rel.Location?.LineNumber ?? -1;

                if (incomingLayer < existingLayer)
                {
                    shouldReplace = false;
                }
                else if (incomingLayer == existingLayer)
                {
                    // Deterministic tie-break: confidence ASC, file_path ASC, line_number ASC, extraction_method ASC
                    int comp = incomingConfidence.CompareTo(existingConfidence);
                    if (comp == 0) comp = string.CompareOrdinal(incomingFilePath, existingFilePath);
                    if (comp == 0) comp = incomingLine.CompareTo(existingLine);
                    if (comp == 0) comp = string.CompareOrdinal(rel.ExtractionMethod, existingMethod);

                    if (comp > 0)
                    {
                        shouldReplace = false;
                    }
                }
            }
        }

        const string sql = """
            INSERT INTO relationships (
                source_id, target_id, relationship_type, metadata_json,
                confidence, layer, extraction_method, run_version, source_hash,
                file_path, line_number
            )
            VALUES (
                @sourceId, @targetId, @relType, @metadata,
                @confidence, @layer, @method, @runVersion, @sourceHash,
                @filePath, @line
            )
            ON CONFLICT(source_id, target_id, relationship_type) DO UPDATE SET
                metadata_json = CASE WHEN @shouldReplace = 1 THEN excluded.metadata_json ELSE relationships.metadata_json END,
                confidence = CASE WHEN @shouldReplace = 1 THEN excluded.confidence ELSE relationships.confidence END,
                layer = CASE WHEN @shouldReplace = 1 THEN excluded.layer ELSE relationships.layer END,
                extraction_method = CASE WHEN @shouldReplace = 1 THEN excluded.extraction_method ELSE relationships.extraction_method END,
                run_version = CASE WHEN @shouldReplace = 1 THEN excluded.run_version ELSE relationships.run_version END,
                source_hash = CASE WHEN @shouldReplace = 1 THEN excluded.source_hash ELSE relationships.source_hash END,
                file_path = CASE WHEN @shouldReplace = 1 THEN excluded.file_path ELSE relationships.file_path END,
                line_number = CASE WHEN @shouldReplace = 1 THEN excluded.line_number ELSE relationships.line_number END;
            """;

        using var cmd = transaction.Connection!.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@sourceId", rel.SourceId.Value);
        cmd.Parameters.AddWithValue("@targetId", rel.TargetId.Value);
        cmd.Parameters.AddWithValue("@relType", rel.RelationshipType);
        cmd.Parameters.AddWithValue("@metadata", (object?)maskedMetadata ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@confidence", incomingConfidence);
        cmd.Parameters.AddWithValue("@layer", incomingLayer);
        cmd.Parameters.AddWithValue("@method", rel.ExtractionMethod);
        cmd.Parameters.AddWithValue("@runVersion", rel.RunVersion);
        cmd.Parameters.AddWithValue("@sourceHash", rel.SourceHash);
        cmd.Parameters.AddWithValue("@filePath", (object?)rel.Location?.FilePath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@line", (object?)rel.Location?.LineNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@shouldReplace", shouldReplace ? 1 : 0);
        try
        {
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            // Foreign key failure
            throw new FactStoreException(
                $"Failed to write relationship '{rel.RelationshipType}' from '{rel.SourceId.Value}' to '{rel.TargetId.Value}': One or both entity IDs do not exist in the Fact Store entities table. Foreign key constraint failed.",
                ex);
        }
    }

    private static Fact ReadFact(SqliteDataReader reader)
    {
        var id = new EntityId(reader.GetString(0));
        var entityTypeStr = reader.GetString(1);
        var type = Enum.TryParse<EntityType>(entityTypeStr, true, out var parsedType) ? parsedType : EntityType.Project;
        var naturalKey = reader.GetString(2);
        var name = reader.GetString(3);
        var displayDataJson = reader.IsDBNull(4) ? null : reader.GetString(4);

        var layerInt = reader.GetInt32(5);
        var kind = ToFactKind(layerInt);
        var confidence = (Confidence)reader.GetInt32(6);
        var method = reader.GetString(7);
        var runVersion = reader.GetString(8);
        var sourceHash = reader.GetString(9);

        var filePath = reader.IsDBNull(10) ? null : reader.GetString(10);
        var line = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11);
        var dbObj = reader.IsDBNull(12) ? null : reader.GetString(12);
        var docLoc = reader.IsDBNull(13) ? null : reader.GetString(13);

        return new Fact(
            Id: id,
            Type: type,
            NaturalKey: naturalKey,
            Name: name,
            Kind: kind,
            Confidence: confidence,
            Location: new SourceLocation(filePath, line, dbObj, docLoc),
            ExtractionMethod: method,
            RunVersion: runVersion,
            SourceHash: sourceHash,
            DisplayDataJson: displayDataJson);
    }

    private static int ToLayer(FactKind kind) => kind switch
    {
        FactKind.Approved => 4,
        FactKind.UserCorrection => 3,
        FactKind.Extracted => 2,
        FactKind.AiInference => 1,
        _ => 2
    };

    private static FactKind ToFactKind(int layer) => layer switch
    {
        4 => FactKind.Approved,
        3 => FactKind.UserCorrection,
        2 => FactKind.Extracted,
        1 => FactKind.AiInference,
        _ => FactKind.Extracted
    };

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
