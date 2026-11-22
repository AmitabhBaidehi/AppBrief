using Microsoft.Data.Sqlite;

namespace AppBrief.FactStore.Migrations;

/// <summary>
/// Contract for an individual transactional, versioned database schema migration.
/// </summary>
public interface ISchemaMigration
{
    /// <summary>
    /// Target schema version applied by this migration.
    /// </summary>
    int Version { get; }

    /// <summary>
    /// Human-readable description of the migration.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Executes the migration within an active transaction.
    /// </summary>
    void Upgrade(SqliteConnection connection, SqliteTransaction transaction);
}

/// <summary>
/// Applies Migration v1 creating the initial Fact Store schema tables and indexes.
/// Tables: schema_version, entities, provenances, relationships.
/// </summary>
public sealed class Migration001_InitialSchema : ISchemaMigration
{
    public int Version => 1;
    public string Description => "Create core Fact Store tables (entities, provenances, relationships)";

    public void Upgrade(SqliteConnection connection, SqliteTransaction transaction)
    {
        const string ddl = """
            -- Entities table
            CREATE TABLE IF NOT EXISTS entities (
                id TEXT NOT NULL PRIMARY KEY,
                entity_type TEXT NOT NULL,
                natural_key TEXT NOT NULL,
                name TEXT NOT NULL,
                display_data_json TEXT,
                created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
            );

            CREATE INDEX IF NOT EXISTS ix_entities_type_name ON entities (entity_type, name, id);
            CREATE INDEX IF NOT EXISTS ix_entities_natural_key ON entities (entity_type, natural_key);

            -- Provenance table
            CREATE TABLE IF NOT EXISTS provenances (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                entity_id TEXT NOT NULL,
                layer INTEGER NOT NULL, -- 1=AiInference, 2=Extracted, 3=UserCorrection, 4=HumanApproved
                confidence INTEGER NOT NULL, -- 0=Confirmed, 1=Inferred, 2=NeedsReview
                extraction_method TEXT NOT NULL,
                run_version TEXT NOT NULL,
                source_hash TEXT NOT NULL,
                file_path TEXT,
                line_number INTEGER,
                database_object TEXT,
                document_location TEXT,
                created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
                FOREIGN KEY (entity_id) REFERENCES entities(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_provenances_entity_layer ON provenances (entity_id, layer DESC, id DESC);
            CREATE INDEX IF NOT EXISTS ix_provenances_file_path ON provenances (file_path, entity_id);

            -- Relationships table
            CREATE TABLE IF NOT EXISTS relationships (
                source_id TEXT NOT NULL,
                target_id TEXT NOT NULL,
                relationship_type TEXT NOT NULL,
                metadata_json TEXT,
                created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
                PRIMARY KEY (source_id, target_id, relationship_type),
                FOREIGN KEY (source_id) REFERENCES entities(id) ON DELETE CASCADE,
                FOREIGN KEY (target_id) REFERENCES entities(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_relationships_target ON relationships (target_id, relationship_type, source_id);

            -- Fact conflicts table for preserving losing facts per FR-FAC-10
            CREATE TABLE IF NOT EXISTS fact_conflicts (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                entity_id TEXT NOT NULL,
                winning_layer INTEGER NOT NULL,
                losing_layer INTEGER NOT NULL,
                conflict_reason TEXT NOT NULL,
                dedupe_key TEXT,
                created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
                FOREIGN KEY (entity_id) REFERENCES entities(id) ON DELETE CASCADE,
                CONSTRAINT uq_fact_conflicts_dedupe UNIQUE (entity_id, dedupe_key)
            );

            CREATE INDEX IF NOT EXISTS ix_fact_conflicts_entity ON fact_conflicts (entity_id);
            """;

        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = ddl;
        cmd.ExecuteNonQuery();
    }
}
