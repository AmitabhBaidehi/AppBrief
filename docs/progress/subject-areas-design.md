# Subject Area Clustering Algorithm & Design Note

## 1. Context and Goals
Per **FR-DB-06 (P1)**:
- Generate ERDs deterministically with no table limit.
- Large schemas/databases must be split into subject areas (by key connectivity, naming prefix or user grouping) plus one overview diagram.
- Target size: at most about 40 tables per area (components exceeding ~40 tables must be split further deterministically).
- Every table must belong to exactly one subject area (**AT-02** fact validation).
- Inter-area relationships must be recorded to support high-level overview ERD generation.
- Deterministic output: 100% reproducible across multiple runs and invariant under arbitrary input sorting/shuffling.
- General design: algorithm is not hardcoded or tuned to any single fixture.

## 2. Clustering Architecture

The subject area clustering operates as a multi-stage deterministic graph partitioning process:

### Stage 1: Seed Grouping (Schema & Naming Boundaries)
1. Tables are initially partitioned by their primary logical container: **Schema** (or schema prefix if configured).
2. Within schemas, foreign key connectivity (`ReferencesTable`) defines an undirected adjacency graph between tables in the same schema.

### Stage 2: Connected Component Analysis
1. Within each schema group, connected components are extracted via deterministic breadth-first search (visiting neighbor nodes in lexicographical order: `Ordinal` comparison on `schema.table`).
2. Self-referencing foreign keys (`A -> A`) are captured as single-node components (or internal loops) without splitting.
3. Isolated tables with zero foreign keys form single-node components.

### Stage 3: Deterministic Size Constraint Enforcement (Target <= 40 tables)
1. If all connected components within a schema total $\le 40$ tables, the entire schema forms a single unified subject area (e.g. `Schema: sales`).
2. If the total tables in a schema exceed the target (40 tables):
   - Components are examined:
     - Any single component exceeding 40 tables is split along secondary naming prefixes (e.g. `sales_order_*`, `sales_customer_*`) or lexicographical chunking with size $\le 40$.
     - Smaller components and isolated tables are packed deterministically using First-Fit Bin Packing (ordered by component size descending, tie-broken by component minimum table name ascending) such that no bin exceeds 40 tables.
3. If an input database has a single default schema (`dbo`) containing hundreds of tables:
   - Foreign key connected components are formed across the whole graph.
   - Any giant connected component is partitioned by table name prefixes (e.g. tokens preceding `_` or CamelCase roots) and size-bounded chunks.

### Stage 4: Stable Area Naming & Entity ID Generation
1. Each Subject Area receives a human-readable, deterministic name:
   - E.g. `{SchemaName}` (if 1 area for that schema), or `{SchemaName} - Part {N}` / `{SchemaName} - {Prefix}`.
2. Natural key:
   - `SubjectArea:{databaseName}:{AreaName}`
3. Stable Entity ID:
   - Computed via `EntityIdGenerator.Compute(EntityType.Diagram, naturalKey)` or `EntityType.Module`.
   - Following FactStore conventions, `EntityType.Diagram` or `EntityType.Module` with `Method: "clustering"`, status `Derived` / `Extracted`, and `Confidence: Confirmed`.

### Stage 5: Inter-Area Overview Relationships
1. Every foreign key whose source table is in Area A and target table is in Area B ($A \ne B$) creates an inter-area relationship:
   - Source: Area A EntityId
   - Target: Area B EntityId
   - RelationshipType: `ConnectsSubjectArea`
   - Metadata: contains list of cross-area foreign key names and participating tables.
2. Every table has a membership relationship:
   - Source: Table EntityId
   - Target: Area EntityId
   - RelationshipType: `BelongsToSubjectArea`

## 3. Complexity & Performance
- Graph traversal: $O(V + E)$ where $V \le 500$, $E \le 1000$.
- Bin packing / sorting: $O(V \log V)$.
- Total execution time for 500 tables: $< 50$ ms.
- Memory: minimal transient allocations ($< 2$ MB), perfectly streamed and compliant with NFR-PRF-02 (< 4 GB).
