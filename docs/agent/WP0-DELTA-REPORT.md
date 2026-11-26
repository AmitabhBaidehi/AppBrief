# WP0 Delta Report — 2026-11-26

**Mode:** read-only delta check. **Baseline:** `5931f7f143da58cb897f76c838e3adc9227a8e97` (from `docs/progress/AUDIT-2026-11-23.md`). **HEAD:** `8762425e82a19de4e5e6afdd3693273b0d429323` (`master`). Git diff reports 70 changed paths since baseline. The pre-existing working tree is also dirty (130 status entries); none were reverted or staged for this report. Tag `pre-recovery-v1.2` points to HEAD.

## Reusable

- Fact Store, code and SQL extraction, read-only SQL catalog gateway, synthetic `golden-webforms` and `db500` fixtures remain available.
- All six M13 generators now exist: `InventoryAndTechnologyStackGenerator`, `DatabaseDocumentationGenerator`, `CodeStructureGenerator`, `InterfacesAndIntegrationsGenerator`, `RolesAndSecurityGenerator`, and `GapsAndRisksGenerator`.
- DocumentModel, DOCX writer, exporter wiring, Documents UI, and create-project flow within Inputs are present.

## Changed

- Since audit: pipeline/document-stage wiring, deliverable catalog, generators, supplied-document storage, coverage reporting, Documents UI and related tests were added or changed. These map to audit gaps for missing documents/UI/export wiring and requirements FR-GEN, FR-UI, FR-INP-06, and FR-EXP.
- The current working tree additionally changes UI, diagram routing, database document generation, exporters, and related tests; those edits are pre-existing and remain untouched.
- Source locations: `src/AppBrief.App/Run/PipelineRunHost.cs`, `src/AppBrief.Documents/`, `src/AppBrief.Core/Workspace/SuppliedDocumentStore.cs`, `src/AppBrief.App/Views/DocumentsView.xaml`.

## New

- Since the audit, dedicated document generators, `DocumentWritingStage`, `DocumentGeneratorRegistry`, `DocumentsViewModel`, supplied-document storage, and their focused tests were added.
- Presence check: AI/Ollama provider — **No** found in targeted source search; supplied DOCX/PDF/MD parsers — **No** found. DocumentModel — **Yes**, `src/AppBrief.Documents/Model/DocumentModel.cs`. DOCX writer — **Yes**, `src/AppBrief.Documents/Writers/DocxDocumentWriter.cs`.
- New Project screen — **Yes, as a create-project flow in the Inputs screen**, `src/AppBrief.App/Views/InputsView.xaml` and `src/AppBrief.App/ViewModels/InputsViewModel.cs`. Documents UI — **Yes**, `src/AppBrief.App/Views/DocumentsView.xaml`. DPAPI store — **Yes**, `src/AppBrief.Security/Credentials/DpapiSecureSecretStore.cs`.
- Generator paths: `src/AppBrief.Documents/Generators/{InventoryAndTechnologyStackGenerator,DatabaseDocumentationGenerator,CodeStructureGenerator,InterfacesAndIntegrationsGenerator,RolesAndSecurityGenerator,GapsAndRisksGenerator}.cs`.

## Regressed / known issue

- The audit's known cancellation-latency failure remains an open issue: `CancellationLatency_ReachesCancelledUnderOneSecond_NFR_VAL_02` measured 1091.5914 ms against a 1000 ms limit. It was not changed or rerun for this delta.
- Latest progress still reports AT-04 not ready (ref-06 crossings exceed its ceiling); this report did not re-audit diagram output.

## Unknown / blockers

- The current uncommitted tree has not been built or tested as part of WP0; behavior and acceptance status of those edits are **Not verified**.
- Recovery v1.2 schemas exist under `docs/recovery-pack/contracts/`, but no source-level AI provider, supplied-document parser, evidence-bundle/citation pipeline, or canonical application contracts were found in the targeted checks. Tier A AI/cached section path is **Not verified**.
- Required clean `git status` after commits cannot be achieved without touching the 130 pre-existing status entries. They are being preserved; commits will include only this task's intended files where practical.

## Tests

- Run now: **Not run** (WP0 default; no focused test was needed to record file/status deltas).
- Last audit record: fast subset 240 successful, 0 failed across three runs; full suite 249 total, 248 successful, 1 failed, 0 skipped (source: `docs/progress/AUDIT-2026-11-23.md`).

## Evidence

- `git diff --name-status 5931f7f143da58cb897f76c838e3adc9227a8e97 HEAD`
- `git status --short`
- Targeted source file/symbol searches under `src/`; no broad audit performed.

### Generator wiring snapshot (2026-11-26)

- `InventoryAndTechnologyStackGenerator`: class exists; availability registry ID 1; pipeline producer ID 1 invokes it.
- `DatabaseDocumentationGenerator`: class exists; availability registry ID 2; pipeline producer ID 2 invokes it.
- `CodeStructureGenerator`: class exists; availability registry ID 3; pipeline producer ID 3 invokes it.
- `InterfacesAndIntegrationsGenerator`: class exists; availability registry ID 4; pipeline producer ID 4 invokes it.
- `RolesAndSecurityGenerator`: class exists; availability registry ID 5; pipeline producer ID 5 invokes it.
- `GapsAndRisksGenerator`: class exists; availability registry ID 15; pipeline producer ID 15 invokes it.
- The registry records legacy numeric IDs rather than generator types. These legacy IDs differ from recovery pack deliverable IDs (D02/D06-D10); no mapping was changed in this task.
