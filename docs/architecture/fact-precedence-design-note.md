# Fact Precedence and Conflict Resolution Design Note (FR-FAC-10)

## 1. Overview
AppBrief stores software engineering facts extracted deterministically from source code, databases, configuration files, and documentation, alongside user-supplied corrections, human architecture validations, and optional AI inferences.
To ensure predictability, transparency, and trust, conflicting assertions about the same entity or relationship must be resolved according to an explicit precedence order.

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
   - Facts observed directly in code (Roslyn syntax/symbol trees), database schemas (DacFx metadata), or config files.
   - Overrides heuristic or generative AI guesses.
4. **AiInference (`FactKind.AiInference` / Layer 1)**:
   - Inferences synthesized via heuristic models or AI reasoning. Lowest precedence.

## 3. Conflict Preservation (No Silent Dropping)
- When a new fact is written that conflicts with an existing fact for the same `EntityId`:
  - **Losing facts are never deleted**: All assertions and provenance history are preserved in the append-only `provenances` table.
  - **Conflict Row Recorded**: A row is inserted into the `fact_conflicts` table documenting:
    - `entity_id`: The affected entity.
    - `winning_layer`: The winning layer number (e.g. 4 or 3).
    - `losing_layer`: The losing layer number (e.g. 2 or 1).
    - `conflict_reason`: Explicit diagnostic message (e.g. `Precedence resolution: layer 4 wins over layer 2`).
    - `created_at`: UTC timestamp.
  - **Query Resolution**: Read queries (`GetFactByIdAsync`, `QueryByTypeAsync`, etc.) automatically project the highest precedence assertion using `ORDER BY layer DESC, id DESC LIMIT 1`.

## 4. Stability and Determinism
- If two assertions originate from the exact same layer, the conflict is tie-broken deterministically by row ID (`id DESC`), ensuring identical, repeatable query outputs across processes and machines.
