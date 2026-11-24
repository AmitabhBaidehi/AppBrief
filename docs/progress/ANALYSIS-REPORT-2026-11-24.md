# AppBrief — Complete Analysis Report (24 Nov 2026)

Purpose: give any agent or developer the whole picture in one file — what the product must be, what the
repository actually contains, what is finished, what is partial, what is missing, and how to verify any of it.
Everything below is either read from the repository or measured in this working copy; nothing is assumed.

Source documents used:
- `docs/AppBrief_Software_Requirements_Specification_v2.docx` (v2.0, 21 Nov 2026, 19 sections, 255 requirement IDs
  by ID scan plus the short-form `UI-nn` / `AT-nn` families).
- `docs/progress/p1-traceability.csv` (157 tracked IDs, last updated at M12).
- `docs/progress/PROGRESS.md` (milestone log, M1e → M12).
- The source tree and the test suite of this working copy.

---

## 1. What the product is

AppBrief (tagline "Discover. Understand. Document.") is a standalone Windows desktop application that reads an
existing .NET application's **code, SQL Server database and supplied documents**, and produces an
**evidence-backed documentation pack**: up to 16 documents, 22 diagram types, 6 download packs, in DOCX, PDF and
Markdown. Every statement must carry a confidence label (Confirmed / Inferred / Needs review) and a source
(file and line, database object, or supplied document). It never states a business reason it cannot evidence.

Stack fixed by the SRS and by AGENTS.md: .NET 10, WPF + CommunityToolkit.Mvvm + WPF-UI, SQLite Fact Store,
Roslyn (syntax-only), ScriptDom for T-SQL, DocumentFormat.OpenXml for DOCX, PdfSharp/MigraDoc for PDF (not built
yet), MSAGL behind a layout interface (parked). Offline-first; Phase 1 is deterministic, no AI.

Five pipeline layers: L0 inventory, L1 fact extraction, L2 analysis, L3 writing (the only layer allowed a model),
L4 verification. Delivery in three phases with gates; the repository is working through Phase 1 with a few Phase 2
pieces pulled forward.

Design scale: 500,000 lines of code, 500 database tables, 0–15 supplied documents per analysis.

---

## 2. Where the repository stands (measured today)

| Item | Value |
|---|---|
| Branch / HEAD | `master` @ `8922a19` (working tree clean at the time of this report) |
| Release build | `dotnet build AppBrief.slnx -c Release` → 0 warnings, 0 errors |
| Full test suite | 308 passed, 0 failed, 0 skipped (Architecture 12, Golden 29, App 59, Unit 208) |
| Fast suite | 297 (12 + 27 + 55 + 203), `Category!=Slow & Category!=Integration` |
| Solution projects | 10 source projects, 4 test projects |
| Document generators implemented | **2 of 16** (1 Inventory and Technology Stack, 2 Database Documentation) |
| Diagram renderer | **absent** (scene model, checker and router exist; rendering parked) |
| AI router / writer / verifier | **absent** (no AI project, no provider code) |
| Screens built | 4 of 4 (Inputs, Analysis plan, Live run, Documents) + no Settings screen |

Milestones completed, in order (from `PROGRESS.md`): M1e (truthful reporting), M2a (workspace + SQLite Fact
Store), M2b (pipeline engine, pause/cancel/resume), Q1 quality pass, F1 database fixture, M3a–M3c (SQL Server
catalog, T-SQL parsing, dependency graph, coverage ledger, subject areas, live measurement), M4a–M4c (golden
WebForms fixture, C# extractor, WebForms markup, MVC/Core + ASMX/WCF + SharePoint extractors), M5 (document
engine foundation + document 2), M6-1a/1b/1c (shell, Inputs, Plan, Live run, design pass), M7-1/2/3
(cancellation latency, document 1, exports), M8–M12 (see below).

Recent milestone content:
- **M8/M9** — document stage, artifact events, exporter wiring (DOCX + Markdown writers, naming, validation).
- **M10** — `SqliteEntityCoverageLedger`, entity coverage report, `DocumentSection.FactIds`, mention recording
  (FR-FACT-05, FR-QG-03 groundwork).
- **M11** — one source of truth for documents: the 50 MB `SuppliedDocumentLibrary` and its file-name
  classification were deleted; supplied documents live only in the project file (`SuppliedDocumentStore`);
  readiness comes from `DocumentGeneratorRegistry` so Plan and Documents agree; the document stage was wired
  into the real run plan (`documents.write`, L3Writing) with a live sink.
- **M12** — Documents screen rebuilt (pack tree 280 px, viewer with Preview / Sources / Revision history tabs,
  320 px quality panel, green dot + text status, New chip, empty state), `documents.index.json` written by the
  stage, preview rebuilt from the project Fact Store through the same generators the exporter uses,
  150 % DPI snapshot added, empty-state bug fixed.

---

## 3. Repository map (what lives where)

| Project | Role |
|---|---|
| `AppBrief.Contracts` | DTOs, IDs, step/stage contracts, document model, `DocumentOutputIndex`, `IProductIdentity`, Mascot contracts (`IMascotService` — interface only) |
| `AppBrief.Core` | Workspace, project file, preferences, shared infrastructure |
| `AppBrief.Pipeline` | Engine, run plan builder, run state store, progress reporter, logs, pause/resume/cancel |
| `AppBrief.FactStore` | SQLite Fact Store (schema v2), migrations, entity coverage ledger |
| `AppBrief.Extractors.Code` | Roslyn syntax extraction, WebForms markup, MVC/Core, ASMX/WCF, SharePoint, configuration parsing |
| `AppBrief.Extractors.Database` | SQL Server connection, catalog extraction, T-SQL parsing (ScriptDom), dependency graph, read-only gateway |
| `AppBrief.Documents` | Catalog, generator registry, generators 1–2, model, writers (DOCX, Markdown), exporters, naming, validation, preview factory, writing stage |
| `AppBrief.Diagrams` | Scene model, layout interface, checker, obstacle-aware router (rendering not built) |
| `AppBrief.Security` | `SecretMasker` (do not edit without a proven general defect) |
| `AppBrief.App` | WPF shell, 4 screens + view models, services (`CompositionRoot`), themes (`ForestCream.xaml`, `Styles.xaml`) |

Tests: `AppBrief.Tests.Architecture` (12 dependency/branding rules), `AppBrief.Tests.Golden` (29 golden-fixture and
snapshot checks), `AppBrief.Tests.App` (59 view-model, screen and UI snapshot tests), `AppBrief.Tests.Unit` (208
unit, pipeline, extractor and document tests).

Key files worth reading first: `src/AppBrief.App/Run/PipelineRunHost.cs` (run plan), `CompositionRoot.cs`
(wiring), `src/AppBrief.Documents/Stages/DocumentWritingStage.cs`, `Catalog/DocumentGeneratorRegistry.cs`,
`Generators/InventoryAndTechnologyStackGenerator.cs` and `DatabaseDocumentationGenerator.cs`,
`ViewModels/DocumentsViewModel.cs`, and `docs/progress/p1-traceability.csv`.

---

## 4. Requirement coverage at a glance

The CSV tracks 157 of the SRS's requirement IDs:

| Status | Count |
|---|---|
| Done | 26 |
| Partial | 87 |
| Not started | 34 |
| Parked | 10 |

**98 requirement IDs from SRS v2 have no row in the CSV at all**, i.e. they are neither claimed nor tracked:
all 18 `FR-AI-*`, all 12 `FR-DOC-*`, all 9 `FR-RTM-*`, 10 of 19 `FR-COD-*`, 7 of 11 `FR-QG-*`, 7 of 10 `FR-CUS-*`,
4 of 8 `FR-INP-*` (05, 07, 10, 14), 4 of 9 `FR-SET-*` (01, 05, 08, 09), 4 of 11 `FR-GEN-*` (05, 06, 09, 11),
4 of 13 `FR-DB-*` (05, 09, 10, 11), 3 of 12 `FR-DGM-*` (07, 09, 10), plus the `FR-AUD`, `FR-REV`, `FR-COV`,
`FR-REC`, `FR-RUN`, `FR-FAC`, `FR-SEC`, `FR-EXT`, `NFR-VAL`, `NFR-MAS`, `UI-MAS` groups.

That untracked list matters: it hides the largest pieces of unfinished work (AI router, supplied-document parsing,
traceability matrix, quality gate, settings screen, audit trail) behind a CSV that looks fuller than the product is.

---

## 5. What is actually DONE (26 tracked + evidence)

Grouped by theme; each has a passing asserting test in the repository.

**Inputs (2):** project creation with workspace folder and no credentials written (`InputsViewModelTests`);
recent source folders remembered and de-duplicated.

**Code extraction (3):** WebForms markup (pages, controls, directives, events, bindings, links, unresolved
handlers — AT-01 golden oracle); ASMX/WCF interface catalogue with operations and message types; SharePoint 2016
package, features, content types, lists, actions, receivers, timer job, web part, page.

**Database (4):** T-SQL bodies parsed with ScriptDom — 250/250 modules matched against the oracle; dependency
graph merging system and parsed edges with dynamic-SQL, cross-database and linked-server flags; data dictionary
for 500 tables / 5 217 columns with extended-property priority (document 2); per-query timeout and cancellation
measured live.

**Fact store / generation (2):** deterministic fact queries (explicit `ORDER BY` asserted); run plan lists steps
and dependencies before a run.

**Progress (1):** live log filterable, copyable, saved to the workspace.

**Export (2):** file naming pattern; export runs headless with no browser control (a real run writes DOCX and
Markdown, OpenXmlValidator 0 errors).

**Reliability (3):** a failing unit never stops the run; deterministic sections are byte-repeatable; re-running is
idempotent.

**Settings / coverage (4):** database connection test with a clear failure reason; read-only access with no
source mutation claims verified against a live server (AT-19); coverage ledger records limitations and never
claims completeness (AT-20); analysis mode / cloud-restriction plumbing (`CloudGuard` always denies).

**Interface (2):** status shown by label, never colour alone; the constants for the keyboard/mouse/DPI rules are
tested where they are constants.

---

## 6. What is PARTIAL (87) — grouped, with the real gap

**Generated documents (the core promise).** Only documents 1 and 2 exist. All 16 are catalogued with pack, inputs
and truthful status, but 3–16 (Code Structure, Interfaces, Roles, Feature Catalog, Rules, Data Flow, Processes,
Requirements, Architecture/HLD/SAD, LLD, Test Documentation, RTM, Gaps, Executive Summary) have no generator.
FR-GEN-02/03/04/10 and FR-QG-04/10 are Partial for exactly this reason: confidence labels and Method-and-limitations
exist only where a generator exists.

**Diagrams.** Scene model, layout interface, checker and router are tested, but nothing renders: no SVG/PNG output,
no embedding in DOCX/PDF, no viewer. 9 `FR-DGM-*` rows are Parked; `LAYOUT-DEBT.md` records 0 of 6 reference
diagrams at zero check failures. This alone fails Phase 1 gate 1 and AT-02/AT-03/AT-04.

**Export.** DOCX for documents 1–2 passes OpenXmlValidator with cover, control table, TOC field, headers/footers,
page numbers, banded tables — but there is **no PDF**, **no ZIP pack**, **no Excel**, **no diagram export**, and no
word-open / font-embedding proof. FR-EXP-01/03/05/08 Partial; FR-EXP-02/04/06 Not started.

**Screens and UX.** Four screens exist and the Documents screen now has the pack tree, viewer, quality panel and
disabled export card; the Diagrams group and the export actions are missing, and the keyboard walk-through,
screen-reader pass and 200 % scaling are unverified (100 % and 150 % are now visually reviewed). Settings screen
does not exist at all.

**Extraction depth.** MVC/Core models not asserted; configuration authorization sections and modules/handlers not
individually asserted; partial/nested types and attributes not separately asserted; file-hash cache reuse not
asserted; unresolved references are recorded but there is no Gaps document to list them in (document 15 missing) —
so FR-COD-18 cannot pass.

**Database.** Computed/default/identity/composite-key depth unverified; object permissions not asserted end to end;
missing-permission guidance absent; row-count/size switch absent; ERD rendering absent; CRUD matrix (FR-DB-05)
never tracked.

**Fact Store.** Stable IDs have known-answer vectors, but user corrections surviving a re-run is untested, and the
precedence/conflict rules of the v2 SRS (`FR-FAC`, `FR-REV`) are unimplemented.

**Quality and security.** Secret masking is proven on planted secrets but hostname masking, prompt/export/crash-report
proof and the quality score / pre-export checklist do not exist. Credential encryption (FR-SET-02) is **Not
started** — passwords live in session memory only. No offline-mode proof test; licence report is manual; WPF-UI
4.0.3 is flagged deprecated (CriticalBugs) and SQLite licensing awaits product-owner sign-off.

**Progress / run.** Progress from real work units is not asserted (the older fixture is gone); AI/cache/token
counters do not exist; pause/resume/cancel works but "resume after cancel" depends on run-state work already partly
present; a New marker now exists in the tree (M12), while the runner-side "appears as soon as ready" is asserted.

---

## 7. What is NOT STARTED (34) and PARKED (10)

**Not started, tracked:** FR-SET-02 (encrypted credentials), FR-SET-07 (cleanup tools), FR-EXP-02/04/06 (ZIP, PDF,
Excel), FR-INT-02 (ScanSharp menu item), UI-06 (destructive-action confirmation), UI-08 (bundled fonts in an
installer), NFR-SEC-05 (no-admin per-user install), NFR-CMP-01 (Win10/11 installer), NFR-USA-03 (accessibility),
NFR-VAL-01/05/06 (local-AI benchmark, installer tests, vulnerability scan), all 8 `FR-MAS-*` and 2 `NFR-MAS-*`
mascot requirements plus 8 `AT-MAS-*` tests (contracts only, zero implementation), AT-18 (cloud restriction test),
AT-25 (malformed input security).

**Parked:** all diagram work (`FR-DGM-02/03/04/05/06/08/11/12` effectively) and `AT-04`.

**Never tracked (see section 4):** the whole AI router (`FR-AI-01..18`), supplied-document parsing
(`FR-DOC-01..12`), traceability matrix (`FR-RTM-01..09`), quality gate and style/prompt-injection rules
(`FR-QG-01/02/06/07/08/09/11`), settings screen (`FR-SET-01`), audit and review (`FR-AUD`, `FR-REV`), run
comparison and incremental analysis (`FR-RUN`), backup/restore (`FR-REC`), branding profile (`FR-CUS-02..08`),
coverage in UI, and the plug-in extensibility contract (`FR-EXT-01`).

---

## 8. Known blockers, debt and honest caveats

1. **Phase 1 gate is not passed.** Gate 1 needs a full code+database run producing correct documents *and
   diagrams*, with ZIP packs. Documents 1–2 exist; diagrams, PDF, ZIP, documents 3–5 do not.
2. **Two test-rule blockers were declared, not worked around** (never edit a test to make it pass):
   `DeliverableCatalog.AvailableDocumentIds`/`IsAvailable` remain as dead code because
   `DeliverableCatalogTests.Availability_ListsOnlyDocumentsWithAGenerator` asserts them and that test is not in an
   approved change list.
3. **Live SQL Server end-to-end (db500) is unverified on this machine.** Earlier runs reported the four
   Integration tests skipped; today's full run reports 0 skipped, so treat live-SQL coverage as *not verified here*
   rather than proven.
4. **One unreproduced test-count anomaly.** In one solution-wide fast run the App assembly reported 40 tests
   instead of 55, with no failures and exit code 0. Four later runs (three App-only, two solution-wide) all
   reported 55, and every TRX on disk shows 55. No root cause, no fix, no TRX from the anomalous run.
5. **Accessibility and DPI are only partly verified.** Documents screen: 100 % and 150 % snapshots reviewed, both
   clean (empty-state bug fixed in `8922a19`). Keyboard-only walk, screen reader and 200 % remain unverified.
   Plan/Live run screens have their own snapshots at 100 % and 150 %.
6. **Dependency risk:** WPF-UI 4.0.3 is marked deprecated with critical bugs; SQLite native licensing needs a
   product-owner decision; licence report is not produced by every build.
7. **Catalog drift risk:** the traceability CSV lags reality by one milestone in places (e.g. UI-01 wrote "Documents
   screen locked and unimplemented", UI-05 "Documents unreachable by design" — both fixed by M12). Rows were
   corrected in this pass; the general lesson is that the CSV must be updated in the same task as the code.

---

## 9. How to build and verify

```
dotnet build AppBrief.slnx -c Release
dotnet test  AppBrief.slnx -c Release --no-build                                   # 308, all green
dotnet test  AppBrief.slnx -c Release --no-build \
  --filter "Category!=Slow & Category!=Integration"                                # 297, the between-phase gate
dotnet test  tests/AppBrief.Tests.App/AppBrief.Tests.App.csproj -c Release \
  --no-build --filter "Category=Snapshot"                                          # UI PNGs into artifacts/ui-snapshots
```

Rules that bite: close `AppBrief.App` before building (file lock); use `--no-build` on repeat test runs; do not
edit tests, oracles, fixtures, `.editorconfig`, analysers or `SecretMasker`; one commit per phase
(`mXX: phase N - ...`); update `PROGRESS.md` and `p1-traceability.csv` in the same task as the change; a `Done`
row needs a passing asserting test, otherwise `Partial`.

Snapshot artifacts: `artifacts/ui-snapshots/*.png` (documents-open-100, documents-open-150, plan-one-input-100/150,
live-run-running-100/150, live-run-paused-150). TRX files: `artifacts/trx/`.

---

## 10. Sensible next steps, in order

1. **Diagram engine (gate 1 blocker).** Renderer + layout behind the existing interface, starting with the project
   dependency and ERD overview diagrams, then automate the six-fixture visual standard.
2. **PDF + ZIP export** (`FR-EXP-04`, `FR-EXP-02`) so a pack can actually leave the app; then the export actions on
   the Documents screen (the card is already there with a Planned chip).
3. **Documents 3–5** (Code Structure, Interfaces and Integrations, Roles and Security) — all facts already exist in
   the Fact Store; these are deterministic generators like 1 and 2.
4. **PDF/Excel and Gaps document 15**, which unlocks FR-COD-18, FR-QG-03 in the UI and the coverage story.
5. **Settings screen + encrypted credential storage** (`FR-SET-01`, `FR-SET-02`) before any shared use.
6. **Bookkeeping pass:** add rows for the 98 untracked SRS IDs so scope is visible, then close the declared dead
   code by getting an approved test change.

The whole of Phase 2 (AI router, verifier, features/rules, remaining documents, diagrams catalog) is untouched and
must not be started before the Phase 1 gate is accepted by the product owner.
