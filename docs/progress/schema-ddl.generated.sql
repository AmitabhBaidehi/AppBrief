-- Schema DDL Snapshot generated from sqlite_master via MigrationRunner
CREATE TABLE entities (
    id TEXT NOT NULL PRIMARY KEY,
    entity_type TEXT NOT NULL,
    natural_key TEXT NOT NULL,
    name TEXT NOT NULL,
    display_data_json TEXT,
    created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
);

CREATE TABLE fact_conflicts (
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

CREATE TABLE provenances (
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

CREATE TABLE relationships (
    source_id TEXT NOT NULL,
    target_id TEXT NOT NULL,
    relationship_type TEXT NOT NULL,
    metadata_json TEXT,
    created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')), confidence INTEGER NOT NULL DEFAULT 0, layer INTEGER NOT NULL DEFAULT 2, extraction_method TEXT NOT NULL DEFAULT 'Unknown', run_version TEXT NOT NULL DEFAULT '1.0', source_hash TEXT NOT NULL DEFAULT '', file_path TEXT, line_number INTEGER,
    PRIMARY KEY (source_id, target_id, relationship_type),
    FOREIGN KEY (source_id) REFERENCES entities(id) ON DELETE CASCADE,
    FOREIGN KEY (target_id) REFERENCES entities(id) ON DELETE CASCADE
);

CREATE TABLE schema_version (
    version INTEGER PRIMARY KEY,
    description TEXT NOT NULL,
    applied_at TEXT NOT NULL
);
