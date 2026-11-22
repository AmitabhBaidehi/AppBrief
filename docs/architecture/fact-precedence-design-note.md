# Fact Precedence and Conflict Resolution Design Note (FR-FAC-10)

## 1. Overview
AppBrief stores software engineering facts extracted deterministically from source code, databases, configuration files, and documentation, alongside user-supplied corrections, human architecture validations, and optional AI inferences.
To ensure predictability, transparency, and trust, conflicting assertions about the same entity or relationship are resolved according to an explicit precedence order.

## 2. Precedence Hierarchy
Per requirements **FR-FAC-09** and **FR-FAC-10**, the four origin layers follow a strict total ordering:

$$\text{Approved (Level 4)} > \text{UserCorrection (Level 3)} > \text{Extracted (Level 2)} > \text{AiInference (Level 1)}$$

1. **Approved (`FactKind.Approved` / Layer 4)**:
   - Validated and signed off by a human architect, lead engineer, or reviewer.
   - Takes absolute precedence over all other sources.
2. **UserCorrection (`FactKind.UserCorrection` / Layer 3)**:
   - Explicit manual override or correction provided by the user in AppBrief.
   - Overrides automatically extracted facts and AI inferences.
3. **Extracted (`FactKind.Extracted` / Layer 2)**:
   - Facts observed directly in code (Roslyn syntax/symbol trees), database schemas, or config files.
   - Overrides heuristic or generative AI guesses.
4. **AiInference (`FactKind.AiInference` / Layer 1)**:
   - Inferences synthesized via heuristic models or AI reasoning. Lowest precedence.

## 3. Actual DDL (Frozen Migration 001)
The initial Fact Store schema is created by `Migration001_InitialSchema` within `src/AppBrief.FactStore/Migrations/SchemaMigrations.cs`. The exact DDL as reported by `sqlite_master` on a freshly migrated database is:

```sql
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

CREATE TABLE schema_version (
    version INTEGER PRIMARY KEY,
    description TEXT NOT NULL,
    applied_at TEXT NOT NULL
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

CREATE TABLE run_steps (
    run_id TEXT NOT NULL,
    step_id TEXT NOT NULL,
    status TEXT NOT NULL,
    started_at TEXT,
    finished_at TEXT,
    diagnostic TEXT,
    PRIMARY KEY (run_id, step_id),
    FOREIGN KEY (run_id) REFERENCES runs(id) ON DELETE CASCADE
);

CREATE TABLE run_units (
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

CREATE TABLE runs (
    id TEXT NOT NULL PRIMARY KEY,
    plan_hash TEXT NOT NULL,
    plan_json TEXT NOT NULL,
    status TEXT NOT NULL,
    created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now')),
    updated_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ', 'now'))
);
```

Foreign keys are strictly enforced in SQLite connections (`PRAGMA foreign_keys = ON;`).

## 4. Winner-Selection Query
The active, winning fact for an entity is resolved deterministically by projecting the highest layer (`layer DESC`), tie-broken by content ordering:
`ORDER BY layer DESC, confidence ASC, IFNULL(file_path, '') ASC, IFNULL(line_number, -1) ASC, IFNULL(database_object, '') ASC, IFNULL(document_location, '') ASC, extraction_method ASC`:

### Point Lookup (`GetFactByIdAsync`)
```sql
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
```

### Batch / Filtered Queries (`QueryByTypeAsync`, `QueryByModuleAsync`, `QueryTableFactsAsync`)
```sql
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
WHERE e.entity_type = @entityType
ORDER BY e.name ASC, e.id ASC;
```

## 5. Conflict Tracking and Deduplication
When an incoming fact is written for an existing entity:
1. `provenances` uses an upsert keyed by `(entity_id, layer, extraction_method, COALESCE(file_path, ''), COALESCE(line_number, -1), COALESCE(database_object, ''), COALESCE(document_location, ''))`: re-running the extraction updates the provenance entry without unbounded duplicate accumulation.
2. If the entity already has an existing highest layer `currentHighestLayer` that differs from `incomingLayer`:
   - A conflict row is recorded in `fact_conflicts`:
     - `entity_id`: ID of the conflicting entity.
     - `winning_layer`: `Math.Max(currentHighestLayer, incomingLayer)`.
     - `losing_layer`: `Math.Min(currentHighestLayer, incomingLayer)`.
     - `conflict_reason`: `Precedence resolution: layer {winningLayer} wins over layer {losingLayer}`.
     - `dedupe_key`: Computed as the first 24 hex characters of the SHA-256 hash of:
       `"{winningLayer}:{losingLayer}:{method}:{sourceHash}:{maskedName}"`.
     - An `ON CONFLICT(entity_id, dedupe_key) DO UPDATE` ensures re-running the same extractor run updates the diagnostic without creating duplicate conflict rows.

## 6. Same-Layer Re-Writes
When the same layer writes an entity again:
- In `entities`, the name and display data are updated if `incomingLayer >= currentHighestLayer`.
- In `provenances`, provenance is upserted on the location key, recording the new run version, source hash, and location.
- Because `currentHighestLayer == incomingLayer`, no new row is written to `fact_conflicts`. Ties between provenances within the same layer are broken deterministically by content (confidence ascending, file_path, line_number, database_object, document_location, extraction_method ordinal).

## 7. Decision D4: Database Entity IDs
Per Decision D4:
- Database entity IDs are built strictly from catalog-canonical names by the extractor in M3 (e.g., lowercase schema + lowercase table: `dbo.customers`).
- `EntityIdGenerator` remains unchanged and agnostic to database quoting quirks. Extractor components are solely responsible for normalizing database identifiers before calling `EntityIdGenerator.ForTable`, `ForColumn`, etc.

## 8. Not Implemented Yet
The following capabilities defined in requirements are planned for subsequent milestones and are not implemented yet in M2:
- **FR-FAC-11 (P2)**: Invalidation or superseding of a user correction, restoring the latest extracted payload.
- **FR-REV (P2)**: Interactive review workflow and human architectural approval state transitions.
- **FR-RUN-01 (P2)**: Cross-run comparison and differential analysis between runs.

## 9. Unresolved References (FR-COD-18, FR-COV-02)
- Handled via `EntityType.UnresolvedReference` placeholders created through `IFactStore.EnsureUnresolvedAsync`:
  ```csharp
  ValueTask<EntityId> EnsureUnresolvedAsync(
      EntityType expectedType,
      string naturalKey,
      string hintName,
      SourceLocation referencedFrom,
      string reason,
      CancellationToken cancellationToken = default);
  ```
- Creates a placeholder row in `entities` with `display_data_json` containing `expectedType`, `hintName`, and `reason`.
- Each invocation records the caller's `referencedFrom` location and reason into `provenances` with `layer = Extracted` (Layer 2) and `confidence = NeedsReview`.
- Foreign key constraints (`PRAGMA foreign_keys = ON;`) remain strictly active for all relationships. If a relationship targets an unresolved entity, the extractor calls `EnsureUnresolvedAsync` first so that foreign keys are satisfied without relaxing schema constraints.
