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

/// <summary>
/// Applies Migration v2 adding provenances unique location index and relationship provenance metadata.
/// </summary>
public sealed class Migration002_ProvenanceAndRelationshipMetadata : ISchemaMigration
{
    public int Version => 2;
    public string Description => "Add provenance idempotence index and relationship provenance metadata";

    public void Upgrade(SqliteConnection connection, SqliteTransaction transaction)
    {
        const string ddl = """
            -- Deduplicate existing provenances keeping highest id
            DELETE FROM provenances
            WHERE id NOT IN (
                SELECT MAX(id)
                FROM provenances
                GROUP BY entity_id, layer, extraction_method,
                         COALESCE(file_path, ''),
                         COALESCE(line_number, -1),
                         COALESCE(database_object, ''),
                         COALESCE(document_location, '')
            );

            -- Unique index ensuring provenance idempotence per entity, layer, and source location
            CREATE UNIQUE INDEX IF NOT EXISTS uq_provenances_entity_layer_location ON provenances (
                entity_id,
                layer,
                extraction_method,
                COALESCE(file_path, ''),
                COALESCE(line_number, -1),
                COALESCE(database_object, ''),
                COALESCE(document_location, '')
            );

            -- Relationship provenance metadata columns
            ALTER TABLE relationships ADD COLUMN confidence INTEGER NOT NULL DEFAULT 0;
            ALTER TABLE relationships ADD COLUMN layer INTEGER NOT NULL DEFAULT 2;
            ALTER TABLE relationships ADD COLUMN extraction_method TEXT NOT NULL DEFAULT 'Unknown';
            ALTER TABLE relationships ADD COLUMN run_version TEXT NOT NULL DEFAULT '1.0';
            ALTER TABLE relationships ADD COLUMN source_hash TEXT NOT NULL DEFAULT '';
            ALTER TABLE relationships ADD COLUMN file_path TEXT;
            ALTER TABLE relationships ADD COLUMN line_number INTEGER;
            """;

        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = ddl;
        cmd.ExecuteNonQuery();
    }
}

/// <summary>
/// Applies Migration v3 creating run state persistence tables: runs, run_steps, and run_units (NFR-REL-01, FR-REC-02, SRS 18.8).
/// </summary>
public sealed class Migration003_RunStateStore : ISchemaMigration
{
    public int Version => 3;
    public string Description => "Create run state tables (runs, run_steps, run_units)";

    public void Upgrade(SqliteConnection connection, SqliteTransaction transaction)
    {
        const string ddl = """
            -- Runs table
            CREATE TABLE IF NOT EXISTS runs (
                id TEXT NOT NULL PRIMARY KEY,
                plan_hash TEXT NOT NULL,
                plan_json TEXT NOT NULL,
                status TEXT NOT NULL,
                created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
                updated_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
            );

            CREATE INDEX IF NOT EXISTS ix_runs_status ON runs (status, updated_at DESC);

            -- Run steps table
            CREATE TABLE IF NOT EXISTS run_steps (
                run_id TEXT NOT NULL,
                step_id TEXT NOT NULL,
                status TEXT NOT NULL,
                started_at TEXT,
                finished_at TEXT,
                diagnostic TEXT,
                PRIMARY KEY (run_id, step_id),
                FOREIGN KEY (run_id) REFERENCES runs(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_run_steps_status ON run_steps (run_id, status);

            -- Run units table
            CREATE TABLE IF NOT EXISTS run_units (
                run_id TEXT NOT NULL,
                step_id TEXT NOT NULL,
                unit_key TEXT NOT NULL,
                status TEXT NOT NULL,
                attempt INTEGER NOT NULL DEFAULT 1,
                diagnostic TEXT,
                completed_at TEXT,
                PRIMARY KEY (run_id, step_id, unit_key),
                FOREIGN KEY (run_id) REFERENCES runs(id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS ix_run_units_status ON run_units (run_id, step_id, status);
            """;

        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = ddl;
        cmd.ExecuteNonQuery();
    }
}
