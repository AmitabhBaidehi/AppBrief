# AppBrief Status Audit — 2026-11-27

## 1. Summary

App ka Release build fresh run mein zero warnings aur zero errors ke saath bana.
Full suite mein 427 tests report hue: 422 pass aur 5 fail; isliye review abhi ready nahi hai.
Ek failure architecture branding test ka hai; App test output mein 4 failures hain, jinmein se kuch ke details capture nahi hue.
Tier A ka D01 path mock ke saath evidence bundle, citation validation, cache/replay, fallback aur editable DOCX tak test hua hai.
D02–D10 ke generators/pipeline tests maujood hain; standalone G02/G03 diagrams ready nahi dikhte.
App Inputs aur Documents screens khulte hain; plan panel 10 documents + 3 diagrams dikhata hai.
Mere is run mein project nahi banaya, kyunki test brief sirf report aur screenshots create karne deta hai.
Isliye mixed-format intake, analysis, Settings save/restart, exports aur DOCX visual review UI se test nahi hue.
Monday ke liye main risk: full suite failures resolve nahi hue aur end-to-end UI demo rehearse nahi hua.
Cloud/live providers aur Qwen benchmark ko is audit mein call nahi kiya.
Acceptance ka faisla Product Owner ka hi hai; yeh audit acceptance set nahi karta.

## 2. Build and test facts

| Fact | Observation |
|---|---|
| Branch | `master` |
| HEAD at build/test start | `a7deabe3b0e9c6333ccfcf12465a7395c3149e20` (`master`) |
| HEAD when preparing this report | `b29869f53d321814155d61d1c5aa1447744bef36` (`master`); `b29869f` was committed during the audit and contains the five initially dirty progress/UI files. Build/tests ran against those source contents before they were committed. |
| Existing uncommitted entries at audit start | 7 (`git status --porcelain`). During the audit, commit `b29869f` recorded five of those progress/UI paths. Two original uncommitted documents remained before this audit commit; this was observed in Git status/history. |
| Release build | `dotnet build AppBrief.slnx -c Release --no-restore`: build succeeded, 0 warnings, 0 errors, 19.36 s |
| Full suite | One run: `dotnet test AppBrief.slnx -c Release --no-build --no-restore --logger "console;verbosity=normal"`; total 427, 422 passed, 5 failed, 0 skipped; 4m 21s |
| Project case totals | App 92: 88 passed / 4 failed / 0 skipped; Architecture 29: 28 / 1 / 0; Golden 12 and Unit 294 discovered. The captured combined output showed no Golden/Unit failures. |
| Failure details retained in command output | `BrandLiteral_DoesNotAppearInSourceFilesOutsideAllowedLocations`; `CombinedCodeAndDatabaseRun_WritesDocumentsAndErdsWithoutSourceMutation`; `Run_WritesDocumentOne_PublishesIt_AndSkipsDocumentTwoWithAReason`; a failure in `RealEngineLiveRunTests.cs` (method name truncated); and one further App failure whose name was not retained in the truncated output. No second test run was made. |
| History at report prep | 32 commits after `pre-recovery-v1.2`; latest is `b29869f rec: clarify document upload and saved key status`. |

The combined-run assertion expected document numbers `1,2,3,4,5,15` and observed `1,2,3,4,5,10,11,12,15,16`. This may reflect an outdated expectation, a product mismatch, or both; this audit does not change or waive the test oracle. The branding failure points to `src/AppBrief.App/Services/UserProviderProfilesStore.cs:15`, where the architecture test rejects the literal `AppBrief`.

## 3. Progress matrix and Left-to-do

Status uses the allowed implementation vocabulary. “Observed OK” means the cited test or UI state was observed; it does not mean Product Owner acceptance. “Not verified” means no direct run or visual observation.

| Item | Requirement/tier | Implementation status | Evidence (file/commit/test) | Test observation | Notes |
|---|---|---|---|---|---|
| D01 Project Overview | Tier A | Implemented | `docs/agent/CONTRACT-CHANGES.md`; `GoldenWebFormsAnalysisThenD01_WritesValidatedDocxWithoutNetworkCalls` | Observed OK | Mock generated editable DOCX; bundle, validation, traceability and fallback paths have focused tests. |
| D02 Inventory & Technology Stack | Tier A | Implemented | `docs/agent/CONTRACT-CHANGES.md`; combined-run output includes document 1 | Observed OK | Existing generator mapping. |
| D03 Reverse-engineered SRS | Tier A | Implemented | `docs/progress/PROGRESS.md` Steps 17–19; combined-run output includes document 10 | Observed OK | Multi-section DOCX generation has tests. |
| D04 HLD / SAD | Tier A | Implemented | Steps 17–19; combined-run output includes document 11 | Observed OK | Multi-section DOCX generation has tests. |
| D05 LLD | Tier A | Implemented | Steps 17–19; combined-run output includes document 12 | Observed OK | Multi-section DOCX generation has tests. |
| D06 Database Documentation | Tier A | Implemented | Contract changes; combined-run output includes document 2 | Observed OK | ERD imagery is reported as embedded in its output. |
| D07 Code Structure & Architecture | Tier A | Implemented | Contract changes; combined-run output includes document 3 | Observed OK | Existing generator mapping. |
| D08 Interfaces & Integrations | Tier A | Implemented | Contract changes; combined-run output includes document 4 | Observed OK | Existing generator mapping. |
| D09 Roles & Security | Tier A | Implemented | Contract changes; combined-run output includes document 5 | Observed OK | Existing generator mapping. |
| D10 Gaps & Risks | Tier A | Implemented | Contract changes; combined-run output includes document 15 | Observed OK | Existing generator mapping. |
| G01 Database ERD | Tier A / existing output | Implemented | `CONTRACT-CHANGES.md`, mapping note says D06 Section 8 embeds ERD imagery | Could not test (no project run in UI) | Evidence supports an embedded equivalent, not a standalone G01 output-index file. Plan panel shows Planned. |
| G02 System Context | Tier C | Not started | `CONTRACT-CHANGES.md`: no equivalent existing output | Could not test (no project run in UI) | No separate generator/output was evidenced. |
| G03 Component / Project Dependency | Tier C | Not started | `CONTRACT-CHANGES.md`: no equivalent existing output | Could not test (no project run in UI) | No separate generator/output was evidenced. |
| Tier A thin slice: asset → facts → EvidenceBundle → AI section → validation → editable DOCX | Tier A | Implemented | `ProjectOverviewDocumentProducer`; D01 Golden test; Step 10 notes 67 facts / mock / DOCX schema errors 0 | Observed OK | Mock path tested; visual Word review not done. |
| Source treated as data, never executed | A-Safety | Implemented | Golden source analysis tests and safety rules in `PROJECT-CONTEXT.md` | Observed OK | No live UI source-folder run in this audit. |
| Database read-only boundary | A-Safety | Implemented | `ReadOnlyQueryGateway` architecture invariant; combined-run mutation test | Observed OK | Live DB account permissions not verified. |
| Secret masking, including API-key canaries | A-Safety | Implemented | Contract changes and provider canary tests in full suite | Observed OK | Artifact-wide UI/live verification not done. |
| Cloud off by default; consent + Synthetic-only gate | A-Safety | Implemented | `CONTRACT-CHANGES.md`; cloud gate tests | Observed OK | Runtime UI consent flow not exercised. |
| No silent local-to-cloud fallback | A-Safety | Implemented | Contract changes; `LocalOnlyHasNoNonLocalOutboundCallAndDoesNotFallbackToCloud` | Observed OK | Selected provider only, no fallback. |
| Offline mode has no egress | A-Safety | Implemented | Offline / LocalOnly provider tests | Observed OK | Test handlers are synthetic; live machine-wide egress was not monitored. |
| Eight JSON contracts | Tier A | Implemented | `docs/recovery-pack/contracts/`, root `contracts/`, `CONTRACT-CHANGES.md` | Observed OK | Tests validate schemas and fixed deliverable counts. |
| Tier A DTOs / adapters | Tier A | Implemented | `InputAsset`, `EvidenceBundle`, `AISectionOutput`, `DeliverablePlan`, `DocumentModelContractAdapter` in `CONTRACT-CHANGES.md` | Observed OK | Five DTOs claimed in task scope; wire types are present. |
| Citation validator: structure + IDs + anchors | Tier A | Implemented | `CitationValidator`; fake-ID / wrong-anchor / extra-field tests | Observed OK | Anchor match is lexical, not entailment, per contract note. |
| Providers: Ollama, Gemini/Groq/OpenRouter/NVIDIA-compatible, mock | Tier A | Implemented | `CONTRACT-CHANGES.md`; provider tests; Settings profile list | Observed OK | Custom user profiles supported by Settings implementation. Live providers not called. |
| Failover behavior | Tier A | Implemented | Contract note: selected provider is the only provider used | Observed OK | Failover is deliberately absent; provider failure uses explicit fallback/no-AI path, not another provider. |
| Task routing, section spreading, bounded parallel generation | Tier B | Not started | `PROGRESS.md` Steps 25–28 state routing/spread not done; Settings says “Coming next” | Not verified | No per-task routing controls evidenced. |
| Per-section provider/model record | Tier A/B | In progress | Multi-section engine and section metadata work in Steps 17–19 | Not verified | No UI/result inspection of provider/model on each section. |
| Per-file status list | Tier A | Implemented | `PROGRESS.md` Step 15; Inputs screen exposes file/status lists | Observed OK | Empty-state UI seen; actual file rows not exercised. |
| Supplied formats MD, TXT, DOCX, PDF, XLSX, VSDX, images | Tier A breadth | In progress | Inputs text lists extensions; progress says files save for reference and parsing is not implemented | Could not test (no files added) | Accepted/listed extensions do not establish content parsing. |
| Versions / supersedes | Tier B | Implemented | Step 15 reports repeat-selection creates supersedes link | Not verified | No repeat-file UI run. |
| Claims extraction | Tier B | Not started | `CONTRACT-CHANGES.md`: no claim extraction pipeline evidenced | Not verified | Claim schema/type presence is not extraction. |
| COR-01..06 correlation links | Tier B | Not started | `PROJECT-CONTEXT.md` says seeded 20-link fixture is Tier B; no implementation evidence in supplied progress | Not verified | No correlation screen or seeded-link run. |
| Human correction persistence | Tier B | Not started | `PROJECT-CONTEXT.md` says corrections persistence is Tier B; contract remains schema-only | Not verified | No correction UI/store evidence. |
| New Project / Inputs | Tier A | Implemented | Release Inputs screen screenshot; `InputsViewModel`/`InputsView.xaml` | Observed OK | Screen exposes project, source, DB and supplied documents. Project was not created. |
| Deliverables panel | Tier A | Implemented | Release Documents screen screenshot; 13 rows rendered | Observed OK | Shows Planned: 13 before any run. |
| Mode badge and Settings page | Tier A | Implemented | Release screenshots; `PROGRESS.md` Steps 14, 25, 28 | Observed OK | Header showed Local only, Ollama / model not set, Live. Settings persistence not exercised. |
| Documents preview, sources, revision | Tier A | In progress | Documents screen has Preview, Sources, Revision history tabs | Could not test (no generated document) | Empty preview observed; no source/revision rows to inspect. |
| Progress and cancel | Tier A/B | Implemented | `RenderLiveRunStates`; cancellation tests | Observed OK | Test UI rendering only; no actual interactive run or cancel. |
| DOCX/PDF/Markdown/ZIP exports | Tier A/C | Implemented | Standard exporter/service and Documents UI controls; unit tests cover DOCX/Markdown | Not verified | PDF/ZIP opening, searchable text and manifest were not checked. |
| Existing M13: six generators | Tier A | Implemented | `PROJECT-CONTEXT.md`, `CONTRACT-CHANGES.md`, generator registry tests | Observed OK | Six listed legacy generators exist; combined-run assertion itself failed on extra IDs. |
| Existing M13: exports | Tier A/C | In progress | Standard exporter and UI controls | Not verified | UI buttons are disabled without a project/document; empty-plan “Export all generated documents as ZIP” remained enabled. |
| Existing M13: DPAPI store | Tier B | Implemented | `DpapiSecureSecretStore`; save/round-trip tests | Observed OK | No real credential entered. |
| Cached/replay path | Tier A | Implemented | `ProjectOverviewDocumentProducer`; D01 replay test | Observed OK | Cache path tested by mock tests; no UI Live/Replay session. |
| No-AI fallback | Tier A | Implemented | D01 provider-unavailable and replay-miss tests | Observed OK | UI banner and badge not runtime-tested. |
| ProviderCheck package | Demo | Implemented | `PROGRESS.md` Step 0; mock package run documented | Observed OK | Package was not rerun in this audit. |
| Fixtures manifest | Demo | Implemented | `FixtureManifest_ObjectCounts_MatchExpectedFacts` | Observed OK | Synthetic fixture only. |
| Qwen benchmark | Demo | Deferred | `PROJECT-CONTEXT.md` and progress: unverified without local log | Not verified | No benchmark log evidenced in the read set. |

**Matrix tally (47 rows):** Implemented 36; In progress 4; Not started 6; Deferred 1. The tally describes implementation evidence only, not acceptance.

### Left to do, by tier cut-line

- **Tier A:** investigate and resolve the four App test failures and one Architecture failure; do a clean isolated UI run on a disposable fixture copy; verify mixed-input file statuses, D01–D10 generation and honest output statuses; inspect DOCX and validate PDF/Markdown/ZIP output, including the ZIP manifest; confirm end-to-end no-AI/cached messaging and UI restart persistence.
- **Tier B:** implement six-rule COR-01..06 seeded correlations and persistent human corrections; complete immutable-version UX and recovery behavior; add section routing/spread with per-section provider/model evidence.
- **Tier C:** add standalone G02/G03 diagram generation and broader file parsers; complete Visio/image semantics and polish; capture the Qwen benchmark log.

### Product Owner requirement checks

| Requirement | Check | Evidence |
|---|---|---|
| (a) At project creation, add source code + database + existing mixed-format documents and see each file’s status | Partly | Inputs screen presents source folder, database connection, supplied documents and per-file status lists. Supported document formats are saved for reference; parsing is not implemented, and this audit did not add files. |
| (b) See how many documents and diagrams will be produced before running | Yes | Release Documents screen displayed all D01–D10 and G01–G03 rows and “Planned: 13”. |
| (c) Main user functionality is reachable from UI without code/config files | Yes | Inputs, Analysis plan, Live run, Documents and Settings navigation is present; UI includes provider setup and export actions. Full end-to-end reachability is not verified. |

## 4. App test scenarios

| # | Scenario | Test observation | Evidence |
|---:|---|---|---|
| 1 | Start app; first screen; create/open project | Observed OK (screen opened); Could not test (project create/open) | Release app launched to Inputs; no project exists. Project creation would write a workspace. |
| 2 | Add golden source, database, each file format, malformed DOCX and large file; inspect status rows | Could not test (no disposable project copy under current file-creation limit) | Inputs screen shows source/DB/document areas and format list; per-file rows empty. |
| 3 | Plan before run: 10 + 3 rows and counts | Observed OK | Documents screen showed D01–D10/G01–G03 and Planned: 13; all rows were Planned. |
| 4 | Run analysis; progress, elapsed, warnings, cancel, final status | Could not test (no project created) | Test evidence only: `RenderLiveRunStates` and cancellation tests. |
| 5 | Browse inventory/facts/Fact Store, sources and confidence | Could not test (no generated project documents) | Empty Documents preview; source/quality panes present. |
| 6 | Settings controls, masked key, connection, provider CRUD/routing, save/restart | Could not test (settings actions could persist user profile/key state; no isolated settings profile) | Read-only screenshot captured; screen showed Local only, Ollama/model not set in header. Prior focused settings tests are recorded in `PROGRESS.md`. |
| 7 | Generate AI documents Live and Replay; progress/cancel/result states | Could not test (no project) | Mock D01 and multi-section tests exist; no UI generation. |
| 8 | Open docs; preview/sources/revision/labels/validation/traceability; Word/OpenXML review | Could not test (no UI-generated doc) | Documents screen shows tabs; generated DOCX schema checks are in test output; visual review not done. |
| 9 | Export DOCX/PDF/MD/ZIP; open and inspect | Could not test (no project/output) | Export buttons for open document/selected pack disabled in empty state; ZIP-all button remains enabled. |
| 10 | Provider unavailable, cloud blocked, empty model, malformed input, missing fixture | Could not test through UI | Gate, malformed JSON, fake ID, wrong anchor, fallback, replay-miss and synthetic mock cases are covered by automated tests; no cloud/live call made. |
| 11 | Resize/DPI, themes, keyboard order/dialogs, clipping | Could not test systematically | Screenshot shows long document labels clipped in narrow catalog pane; automated snapshots include 150% DPI but were not visually reviewed here. |
| 12 | Restart and reopen project | Could not test (no project created) | Persistence tests exist for workspace/settings; no UI restart cycle. |

Screenshots: [01 Documents empty](screens/01-documents-empty.png), [02 Inputs empty](screens/02-inputs-empty.png), [03 Settings default](screens/03-settings-default.png).

## 5. Issues list

Counts: Blocker 0; Major 4; Minor 3; Cosmetic 0.

| ID | Severity | Screen/area | Steps to reproduce (max 3 lines) | Expected | Actual | Evidence |
|---|---|---|---|---|---|---|
| F-01 | Major | Combined run / deliverable mapping | Run `dotnet test AppBrief.slnx -c Release --no-build --no-restore`. | Test and product deliverable numbering agree. | Assertion expected 1,2,3,4,5,15; produced collection included 10,11,12,16 as well. Cause not determined. | `CombinedCodeAndDatabaseRun_WritesDocumentsAndErdsWithoutSourceMutation` |
| F-02 | Major | Document stage wiring | Run full suite. | Document one is published and document two is skipped with reason. | Test failed; assertion detail was truncated in captured command output. | `Run_WritesDocumentOne_PublishesIt_AndSkipsDocumentTwoWithAReason` |
| F-03 | Major | Live run | Run full suite. | Real engine live run satisfies its test assertions. | A test in `RealEngineLiveRunTests.cs` failed; exact method and assertion were truncated. | Full-suite command output; file/line 42 visible. |
| F-04 | Major | App test suite | Run full suite once. | App suite has no failures. | App reported 4 failures; only three failure names/classes were retained in command output, so the fourth is unidentified. | `AppBrief.Tests.App`: 88 passed / 4 failed. |
| F-05 | Minor | Architecture / user profile store | Run full suite. | Brand identity literal is centralized in allowed identity files. | Architecture test flags literal `AppBrief` at `UserProviderProfilesStore.cs:15`. | `BrandLiteral_DoesNotAppearInSourceFilesOutsideAllowedLocations` |
| U-01 | Minor | Documents catalog | Open Documents on an empty project. | Full document titles remain readable. | Long item names are cut off at the right edge of the narrow catalog pane. | `docs/agent/audit/screens/01-documents-empty.png` |
| U-02 | Minor | Documents export | Open Documents with no project/documents. | ZIP-all action gives an empty-state explanation or is unavailable. | “Export all generated documents as ZIP” is enabled while preview says “No documents yet”; click behavior not tested. | Documents screen screenshot / accessibility tree. |

## 6. Not verified / could not test

- No project was created and no fixture was copied. The user task limited new files to the report/screenshots and required a copy to avoid touching existing data; this prevented full UI scenario execution.
- The fourth App failure’s exact name and the assertion details for F-02/F-03 were not recoverable from the bounded command output. No rerun was made.
- Live Ollama/cloud provider calls, API-key entry, real DB connection permissions, machine-wide network egress, and secret-canary checks across all exported artifacts.
- UI restart persistence; add/edit/remove provider interactions; mixed-format parsing; malformed/large file outcomes; actual cancel behavior; generated DOCX review in Word; PDF text searchability; ZIP manifest; 125%/150% DPI and theme/keyboard flows.
- COR-01..06, human-correction persistence, standalone G02/G03, and Qwen benchmark log.
- Product Owner acceptance for every requirement.

## 7. Top 10 recommended next tasks

1. Diagnose the five full-suite failures and determine whether expectations or implementation disagree. **M**
2. Reconcile the combined-run document IDs against the approved D01–D10 mapping and report the decision. **M**
3. Run the full UI flow in an isolated disposable workspace copy with the golden fixture and mock provider. **L**
4. Verify every mixed-format input row, including malformed and oversized files, and state parser limitations. **L**
5. Open D01–D10 outputs and inspect traceability, validation labels, and editable DOCX appearance. **M**
6. Exercise PDF, Markdown, DOCX, and ZIP exports; validate searchable PDF text and ZIP manifest. **M**
7. Verify cached/replay/no-AI states, progress, cancellation, and honest final status through the UI. **M**
8. Complete Tier B COR-01..06 links and persist human corrections with provenance. **L**
9. Add task routing/section spreading with per-section provider/model records. **L**
10. Generate standalone G02/G03 diagrams and attach the Qwen benchmark log. **L**

---

Tool calls used: `functions.exec`, `mcp__cua_repl.js`, and `mcp__node_repl.js`. No source, test, settings, schema, fixture, `PROGRESS.md`, or traceability edits were made by this audit. At audit start there were seven dirty entries; five tracked progress/UI paths were committed during the audit as `b29869f` (not by this audit), leaving two pre-existing uncommitted document files. This report/screens are the only files staged for the requested audit commit.
