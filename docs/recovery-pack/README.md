# AppBrief Recovery Pack v1.2

## Start here
1. Read `00_AppBrief_SRS_v2.1_Baseline.docx` and `01_AppBrief_SRS_v3.1_Addendum_v1.2.docx` together. The addendum does not replace the baseline.
2. Read `05_Fast_Track_Demo_Delivery_Plan_v1.2.docx`.
3. Run WP0, then WP1, then WP2 using the prompts under `/prompts`.
4. Do not parallelise feature work before the eight shared contracts are committed.

## What changed in v1.2
- Tier A/B/C cut-line and person-hour estimates; Friday capacity explicitly unknown.
- Thin E2E slice first; corrections persistence and 20 seeded links moved to Tier B.
- Demo uses cached/pre-generated AI by default; max two live sections and six minutes total.
- Restores security/offline/source-non-execution/transaction/licence/traceability controls.
- Adds InputAsset, HumanCorrection and CorrelationLink schemas; tightens all eight schemas.
- Exact 10-document + 3-diagram cardinality enforced by DeliverablePlan schema.
- Adds lexical anchor validation for wrong-but-existing FactIds.
- Reuses golden WebForms + db500 fixtures as the first-choice baseline; WP1 owns readiness.
- HLD/workflow diagrams show read-only DB boundary, correction overlay, Product Owner gate and no-AI fallback.

## Benchmark status
Qwen benchmark is **TBD / not verified** in this pack. No local Ollama log was supplied during preparation. Do not represent a model tag or speed as measured. Demo strategy therefore defaults to cached output.

## Source/evidence boundary
The supplied `AppBrief_Software_Requirements_Specification_v2.docx` was included unchanged as the baseline reference. Repository contents, 23 Nov audit/handover files, golden WebForms fixture and db500 DB were not directly inspected during v1.2 preparation; WP0/WP1 must verify them.

## Contents
- SRS baseline + v1.2 addendum
- HLD, agent constitution, recovery assessment, delivery plan, shared contracts
- Eight JSON schemas
- WP0–WP2 Codex prompts
- Updated HLD/workflow diagrams
