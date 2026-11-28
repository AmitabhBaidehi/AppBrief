# AppBrief handover audit — 2026-11-28

## 1. Summary (Hinglish)
App ka Release build bana: 0 warnings, 0 errors.
Ek full test run hua; 432 tests discover hue, par combined final summary capture nahi hua.
Jo details mili: Unit 298/298 pass; App 92 pass, 1 fail.
App failure mein WebForms fixture ke Entities 8 mile, expected 7.
Live app khula aur Inputs, Analysis plan, Documents, Settings dekhe.
Documents panel 13 outputs dikhata hai; Analysis plan “2 now, 14 later” bolta hai.
Isliye Monday demo ka main deliverable plan abhi confusing aur risky hai.
Source extraction, database boundary, generators aur mock AI ka backend kaafi reusable lagta hai.
Project bana kar complete run/export UI se verify nahi hua.
Live UI screenshots dekhe, lekin computer-use connector mein local PNG-save action nahi hai.
Supplied-file parsing, correlation aur corrections abhi built nahi dikhte.
Monday se pehle output count/status ek jaisa karo, demo copy par flow chalao, aur output kholkar dikhao.
Yeh audit hai; Amitabh hi acceptance denge.

## 2. Facts and test results

| Fact | Evidence |
|---|---|
| Branch / HEAD | master / 73f8fbcbe38254d66c4bed35e5824f11080ecbb7 (audit start). |
| Git history | 40 commits after pre-recovery-v1.2; latest 73f8fbc rec: step 37 - documents visible and openable, progress reaches 100%. |
| Initial worktree | 2 changed/untracked entries: modified docs/AppBrief_Software_Requirements_Specification_v2.docx and untracked docs/recovery-pack/00_AppBrief_SRS_v2.1_Baseline.docx. Neither was edited here. |
| Release build | dotnet build AppBrief.slnx -c Release --no-restore: succeeded, 0 warnings, 0 errors, 24.71 s. |
| One full test command | dotnet test AppBrief.slnx -c Release --no-build --no-restore --logger "console;verbosity=normal". One run only. |
| Discovered | App 93 + Golden 29 + Architecture 12 + Unit 298 = 432 discovered. |
| Captured outcomes | Unit 298 passed. App 92 passed, 1 failed. Parallel output was truncated before Golden/Architecture summaries were retained. Aggregate passed/failed/skipped totals and skipped names are Not verified; do not infer from discovery totals. |
| Failure captured | RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters: expected vm.Entities == 7, actual 8 (tests/AppBrief.Tests.App/RealEngineLiveRunTests.cs:46). |
| Other failure/skipped names | Not verified: no complete result summary or TRX was produced. No second run was made. |
| Solution/runtime | AppBrief.slnx; repo test guide specifies .NET 10. |

The suite ended before the 10-minute stop condition. Test-generated PNGs went under ignored artifacts/ui-snapshots/; these are automated test snapshots, not live-app screenshots.

## 3. Architecture map and backend/UI verdict

### Projects

| Project | Responsibility |
|---|---|
| AppBrief.Contracts | Shared DTOs and boundary contracts. |
| AppBrief.Core | Domain/workspace logic, product identity, AI providers and generation support. |
| AppBrief.Security | Cloud policy guards and DPAPI secret storage. |
| AppBrief.FactStore | SQLite facts/provenance and schema migration runner. |
| AppBrief.Pipeline | Deterministic plans, dependency ordering, execution and progress. |
| AppBrief.Extractors.Code | Source inventory and syntax-level code/framework extraction. |
| AppBrief.Extractors.Database | SQL Server metadata reads, query gateway and T-SQL/ScriptDom parsing. |
| AppBrief.Diagrams | Diagram layout orchestration and SVG rendering. |
| AppBrief.Documents | Generators, citation validation, document models and DOCX/PDF/Markdown export. |
| AppBrief.App | WPF shell, composition root, view models, navigation, settings, inputs and document UI. |
| AppBrief.ProviderCheck | Provider/configuration diagnostic CLI. |
| Tests: Architecture / App / Unit / Golden | Dependency guards; view-model/UI states; domain/store/extractor/provider tests; synthetic fixture and output/layout tests. |

### Runtime and dependency map

Most domain projects depend on Contracts and/or Core; FactStore, Pipeline, extractors, diagrams and documents do not reference WPF. AppBrief.App composes the domain. Architecture rules constrain Microsoft.Data.SqlClient to Extractors.Database and Roslyn to Extractors.Code.

Composition root: src/AppBrief.App/Services/CompositionRoot.cs. It registers workspace, secrets, pickers, exporters, PipelineRunHost, and screen view models. Run host: src/AppBrief.App/Run/PipelineRunHost.cs. It assembles source stages (code.inventory, code.csharp) and DB stages (db.catalog, db.modules, db.subjectareas) as applicable, then document writing through PipelineEngine. SQLite Fact Store and coverage ledgers live under the selected workspace; migration runner/schema code is in src/AppBrief.FactStore/Migrations/.

Generator registry: src/AppBrief.Documents/Catalog/DocumentGeneratorRegistry.cs. Registered legacy IDs observed in code: 1, 2, 3, 4, 5, 10, 11, 12, 15, 16. Recovery panel maps D01–D10 onto these legacy IDs and lists G01–G03. PipelineRunHost constructs deterministic producers for 1–5 and 15, and AI producers for 16 and 10–12. Exporter: src/AppBrief.Documents/Exporters/StandardDocumentExporter.cs; UI adapter: src/AppBrief.App/Services/DocumentExportService.cs.

WPF structure: MainWindow.xaml, MainShellViewModel; InputsView, AnalysisPlanView, LiveRunView, DocumentsView, SettingsView; corresponding InputsViewModel, AnalysisPlanViewModel, LiveRunViewModel, DocumentsViewModel, SettingsPageViewModel. Styles/resources: src/AppBrief.App/Themes/ (Styles.xaml, Colors.xaml, ForestCream.xaml).

### Verdict: keep backend, rebuild/simplify UI

This is realistic: extraction, SQLite, pipeline, providers/security, document generation and export have project boundaries outside WPF. Reuse contracts, store/migrations, stages, gateway, provider gates, citation/schema validation and exporters. First extract presentation-neutral run orchestration: PipelineRunHost currently assembles run stages/producers inside the WPF app. Other seams are WPF pickers/dialogs, settings persistence, document selection mappings shared by plan/documents view models, preview/open behavior, and duplicated legacy/recovery catalogs. Reconcile IDs/counts before replacing the shell.

## 4. Live app test

Release app launched from src/AppBrief.App/bin/Release/net10.0-windows/AppBrief.App.exe; accessibility state and live screenshots were inspectable. The connector did not expose a supported local PNG-save operation, so no docs/handover/screens files were created. No project was created, no inputs were added, and no provider/key/settings were changed.

| State/journey | Observation | Status / evidence |
|---|---|---|
| Inputs empty | Project/source/DB fields visible; supplied files say create/open a project first. Mascot persists in lower-left. | Observed screen only; inline screenshot, not saved. |
| Inputs filled / Open existing | Not exercised. | Could not test; no disposable project created. |
| Analysis plan | Empty plan says no usable input; “Documents – 2 now, 14 in later releases”; rows 15/16 say will be produced. | Observed; inline screenshot/tree. |
| Live run | Nav disabled until run starts; no project run performed. | Could not test live. |
| Documents empty | 16-document catalog and 13-row D/G panel side by side; Planned: 13; Preview says no documents; “Export all generated documents as ZIP” enabled. | Observed; inline screenshot/tree. |
| Settings | Local only / Confidential; consent and replay controls; Ollama; key not found; model disabled until connect. No values changed. | Observed; inline screenshot/tree. |
| Error state | Plan shows missing project/results folder explanations. Provider/DB failures not induced. | Partly observed. |
| Narrow window | Not resized. | Could not test. |
| Completed results / restart | No live run, generated result, export or restart. | Could not test live. Prior dated progress notes cited below where useful. |

### J1–J11 journeys

Work 0 / Partly 11 / Broken 0 / Not built 0. Partly includes implementation/test evidence without the requested live journey; it does not mean acceptance.

| Journey | Status | Evidence / limit |
|---|---|---|
| J1 Create project | Partly | Inputs screen; CreateProject_WritesProjectFileWithoutCredentials passed in captured App output. No live project. |
| J2 Add source, DB and mixed docs | Partly | UI lists md/txt/docx/xlsx/pdf/vsdx/png/jpg; source scan exists. Docs are saved for reference; progress notes say parsing is not implemented. No live files added. |
| J3 See 10+3 plan | Partly | Documents says 13 planned; Analysis plan says 2 now/14 later; legacy catalog has 16. |
| J4 Run/cancel/status | Partly | View-model tests cover cancellation/status. No live run. RealEngine test fails 8 vs 7 entities. |
| J5 Browse results | Partly | Empty Documents screen opened. Prior PROGRESS.md Step 37 describes copied-project D07 preview; not repeated here. |
| J6 Configure AI/key | Partly | Settings screen opened only; no key or persistence action. Provider/settings tests exist. |
| J7 AI docs (mock/Live/Replay) | Partly | Captured console includes GoldenWebFormsAnalysisThenD01_WritesValidatedDocxWithoutNetworkCalls; no Live/Replay UI run. No cloud call. |
| J8 Preview/Sources/Revision | Partly | Empty preview observed. Prior Step 37 reports D07 preview; no source/revision inspection here. |
| J9 Export/open DOCX/PDF/MD/ZIP | Partly | Writer/export code and tests exist; no live export/open/manifest check. |
| J10 Reopen after restart | Partly | Existing-project restoration tests in progress notes; no UI restart/reopen. |
| J11 Provider/input failures | Partly | Missing input errors visible; provider/cloud gate tests exist; no live provider-unavailable/cloud-blocked/empty-model run. |

## 5. Completion matrix and estimate

Statuses: Implementation = Not started / Partly / Implemented / Broken. Test observation = Observed OK / Defect / Could not test. Implemented means evidence exists, not Product Owner acceptance.

| Area | Tier | Status | Evidence | Notes |
|---|---|---|---|---|
| D01 Project Overview | A | Implemented | Producer 16; captured golden mock test wrote validated DOCX without network. | Maps to legacy 16. |
| D02 Inventory & Tech Stack | A | Implemented | Producer 1; combined run test passed in captured output. | Output quality not reviewed here. |
| D03 Reverse-engineered SRS | A | Implemented | Multi-section producer maps to 10; progress/run notes. | No live generation here. |
| D04 HLD/SAD | A | Implemented | Producer 11; progress/run notes. | No live generation here. |
| D05 LLD | A | Implemented | Producer 12; progress/run notes. | No live generation here. |
| D06 Database docs | A | Implemented | Producer 2; combined source/database test. | Live DB principal not checked. |
| D07 Code structure | A | Implemented | Producer 3; prior Step 37 UI preview. | Not opened in this audit. |
| D08 Interfaces/integrations | A | Implemented | Producer 4. | Prior audit found zero rows on a WebForms project; content quality unverified. |
| D09 Roles/security | A | Implemented | Producer 5. | Prior audit found zero rows on a WebForms project; content quality unverified. |
| D10 Gaps/risks | A | Implemented | Producer 15. | Output not reviewed. |
| G01 ERD | A | Partly | D06 producer accepts diagram service; UI maps G01 to 2. | Evidence supports ERD embedded in D06; standalone artifact not verified. |
| G02 System Context | C | Not started | UI says New; no registry mapping. | Plan label is not generation evidence. |
| G03 Component/Dependency | A/C | Partly | UI says New; older plan includes dependency diagram. | Dedicated P0 mapping/output not verified. |
| Source never executed | A safety | Implemented | Syntax/inventory stages; AT_01_GoldenWebForms_CompleteVerification passed in captured output. | No live UI run. |
| DB read-only | A safety | Implemented | ReadOnlyQueryGateway; CombinedCodeAndDatabaseRun_WritesDocumentsAndErdsWithoutSourceMutation passed. | Real SQL principal permissions not checked. |
| Secret masking | A safety | Implemented | Captured output includes ConfigCanary_IsMaskedFromFactStoreLogsPromptCacheAndAllExportFormats. | No live artifact sweep. |
| Cloud gates/no fallback | A safety | Implemented | Captured tests CloudAllowedWithConfidentialData_IsBlockedBeforeHttp and LocalOnlyHasNoNonLocalOutboundCallAndDoesNotFallbackToCloud. | No live network test. |
| Eight contracts | A | Implemented | Eight JSON files in docs/recovery-pack/contracts/; contract tests in run. | — |
| Citation validation | A | Implemented | Golden D01 output had schema/anchor-valid accepted statement; prior contract notes. | Lexical anchor check is not semantic entailment. |
| Mock/Ollama/OpenAI-compatible | A | Implemented | Provider code/tests; D01 mock generated without network. | Live provider not called. |
| Multi-provider task routing | B | Not started | PROGRESS.md Step 28 says routing/spread not done. | Single selected provider. |
| Source inventory / C# extraction | A | Implemented | CodeInventoryStage, CSharpExtractorStage; Unit 298 captured passed. | Synthetic test coverage. |
| SQL catalog/T-SQL parse | A | Implemented | DB stages/gateway; combined-run test passed. | No real server used. |
| Supplied MD/TXT/DOCX/PDF/XLSX/VSDX/image parsing | A | Not started | Inputs says saved for reference; progress says parsing not implemented. | Listed extensions do not prove parsing. |
| Per-file status | A | Partly | Inputs status lists; SelectedFiles_ProduceOneStatusRow... passed. | No live upload. |
| Versions/supersedes | B | Partly | Prior Step 15 notes supersedes link on repeated selection. | No live repetition/recovery. |
| Claims/COR-01..06 | B | Not started | Recovery context says no extraction/correlation pipeline evidence. | Contract presence alone is insufficient. |
| Human correction persistence | B | Not started | Correction contract listed; no UI/store evidence. | — |
| WPF screens | A | Partly | Inputs/Plan/Documents/Settings opened; Live Run needs a run. | Layout/catalog conflicts reduce clarity. |
| DOCX/PDF/MD/ZIP export | A/C | Partly | Exporter exists; tests produced DOCX/MD/PDF. | UI export/ZIP manifest not checked. |
| Test suite | A | Partly | 432 discovered; Unit 298 pass; App 92/93, one known fail. | Golden/Architecture totals and skips Not verified. |
| Qwen benchmark | Demo | Not verified | No production-PC log in evidence read. | Prior context defers until log attached. |

Monday estimate: backend/mock D01 thin slice and deterministic documents are evidenced; trustworthy UI-driven 10+3 demo is Not ready. Plan count conflict, one confirmed real-engine failure, missing full-suite aggregate and unexercised run/export make the demo risky.

## 6. Issues (severity order)

| ID | Severity | Screen | Steps | Expected | Actual | Evidence |
|---|---|---|---|---|---|---|
| F-01 | Blocker for demo | Plan / Documents | Open Analysis plan, then Documents before a run. | One honest 10+3 promise and consistent statuses. | Plan says 2 now/14 later; Documents says 13 planned beside 16-item legacy catalog; D01 maps to 16. | Live UI tree; DocumentGeneratorRegistry, RecoveryDeliverablePlanBuilder. |
| F-02 | Major | Inputs | Inspect supplied-document help. | Supported formats parse or get clear unsupported status. | UI says files saved for reference; progress notes say parsing is not implemented. | Live Inputs tree; progress upload notes. |
| F-03 | Major | Documents | Open empty Documents. | One primary catalog and ID scheme. | Two catalogs, different IDs/statuses, clipped rows. | Live Documents tree: D01→16, D02→1, D10→15. |
| F-04 | Major | Run | Run RealEngine test. | Fixture counter matches assertion. | Entities 8; expected 7. | RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters, line 46. |
| F-05 | Major | Documents/Export | Open Documents before any generated docs. | Empty export explains no content or is unavailable. | Export-all ZIP is enabled while preview says no documents. Not clicked. | Live Documents tree. |
| U-01 | Major | Inputs | Open at default size. | Intake actions dominate. | Persistent mascot consumes lower-left area; dense panels and scroll. | Inline live screenshot (not saved). |
| U-02 | Major | Documents | Open Documents. | Clear list/preview/status hierarchy. | Three narrow columns and competing catalog/plan lists. | Inline live screenshot/tree. |
| U-03 | Minor | Settings | Open Settings. | Single title, aligned controls. | Shell title plus inner Settings title; large unused right/bottom area. | Inline live screenshot/tree. |
| U-04 | Major | Analysis plan | Open without inputs. | Plan count matches recovery target. | 2 now/14 later and D15/D16 current labels conflict with 10+3. | Inline live screenshot/tree. |

### UI ratings (1 weak – 5 strong; N/V not visually tested)

| Screen | Hierarchy | Density | Typography | Contrast | Spacing | Wording | Empty/error | Navigation | Verdict / effort |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| Inputs | 2 | 2 | 3 | 4 | 2 | 3 | 3 | 3 | RESTYLE, M: keep structure; reduce mascot prominence and clarify primary action. |
| Analysis plan | 2 | 3 | 3 | 4 | 3 | 2 | 3 | 3 | REBUILD, L: plan/count model conflict is structural. |
| Live run | N/V | N/V | N/V | N/V | N/V | N/V | N/V | N/V | Not rated; no live run. |
| Documents | 2 | 2 | 3 | 4 | 2 | 2 | 3 | 3 | REBUILD, L: unify catalogs and prioritize recovery outputs. |
| Settings | 2 | 3 | 3 | 4 | 2 | 3 | 3 | 3 | RESTYLE, S/M: remove duplicate title and use available width. |

Visual verdict: light palette and readable body text, but oversized/competing elements and two document models make the flow feel unfinished. Inputs and Settings can be restyled; Plan and Documents need one underlying catalog first.

## 7. Remaining work backlog

### Monday demo

| Priority | Work | Size | Reason |
|---|---|---:|---|
| P0 | Reconcile old 16-item catalog, Plan and D01–D10/G01–G03 mappings. | L | Current UI makes conflicting promises. |
| P0 | Run copied fixture through create → scan → plan → mock run → browse → export; record truthful outputs/status. | M | No live project journey was performed. |
| P0 | Diagnose 8-vs-7 entity failure without changing the oracle. | M | Confirmed test failure. |
| P1 | Inspect D01–D10 content for empty/zero outputs. | M | Prior audit found zero interface/role data on one WebForms app. |
| P1 | Open DOCX/PDF/MD, verify ZIP manifest, Preview/Sources/Revision and final status. | M | Export code/tests do not prove usable UI output. |
| P1 | Capture live screenshots for all requested states. | S | No local PNG files were deliverable through this connector. |

### After Monday

| Work | Size | Reason |
|---|---:|---|
| Parse supplied docs and record format-specific facts/provenance. | L | Current UI saves files for reference. |
| Implement claims, COR-01..06 correlations and persistent corrections/version UX. | L | Tier B evidence absent. |
| Generate standalone G02/G03 outputs with provenance. | M/L | Listed as new/unmapped. |
| Extract WPF-independent run orchestration for UI replacement. | L | PipelineRunHost currently owns composition. |
| Capture complete full-suite summary/TRX, including skips. | S | 41 Golden/Architecture outcomes missing from retained output. |
| Run Qwen 14B benchmark on production PC and attach log. | M | No benchmark evidence found. |

## 8. Risks and unknowns

- Full-suite aggregate passed/failed/skipped counts and Golden/Architecture outcomes are Not verified; parallel output was truncated and no TRX was generated. One App failure is confirmed.
- Live UI stayed at empty project state. No DB connection, provider, key, cloud consent, source scan, upload, run, restart or export occurred.
- Screenshots were rendered inline but not saved. Automated artifacts/ui-snapshots/ are not live evidence.
- Supplied-file parsing, real SQL permissions, live artifact-wide secret scan, export quality, provider compatibility and production Qwen timing are Not verified.
- Worktree began with two user changes. During this audit docs/handover/ appeared with separate BLOAT-AUDIT.md and CSV data; those files were not authored or modified here.

## 9. Start here

    cd E:\Projects\AppBrief
    dotnet build AppBrief.slnx -c Release --no-restore
    dotnet test AppBrief.slnx -c Release --no-build --no-restore --logger "console;verbosity=normal"
    dotnet run --project src\AppBrief.App\AppBrief.App.csproj -c Release

Use a unique disposable copy of tests\fixtures\golden-webforms and a temporary results folder for the next UI run; do not reuse a real project or provider profile. Read docs\progress\HOW-TO-TEST.md for standard filters.

Key paths: composition root src\AppBrief.App\Services\CompositionRoot.cs; run host src\AppBrief.App\Run\PipelineRunHost.cs; store src\AppBrief.FactStore\; registry src\AppBrief.Documents\Catalog\DocumentGeneratorRegistry.cs; exporters src\AppBrief.Documents\Exporters\ and src\AppBrief.App\Services\DocumentExportService.cs; view models src\AppBrief.App\ViewModels\; recovery contracts docs\recovery-pack\contracts\.

Conventions: work on master unless directed; one commit per phase mXX: phase N - ...; progress docs\progress\PROGRESS.md, traceability docs\progress\p1-traceability.csv; never alter tests/oracles to hide a defect. Wording: Implemented; Ready for product owner review or Not ready, never “PASSED”. Amitabh alone accepts work.

