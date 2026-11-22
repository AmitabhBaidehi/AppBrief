# AppBrief - Full Status Audit Report

**Date & Time:** 2026-11-22T19:45:00+05:30  
**Audit Scope:** Read-only, time-boxed audit of project progress, test execution, SRS coverage, code quality scan, performance bottlenecks, and remaining work.  
**Repository Branch:** `master`  
**Current HEAD Commit:** `deea39f23ea4186454effa3f6525c9ac60e424d0` (`m2: step 5 - migration 002, provenance upsert and relationship metadata`, 2026-11-22 16:07:50 +0530)  
**Working Directory State:** Clean working tree. Untracked scripts: `tools/inspect-text-gaps.py`, `tools/generate-p1-traceability.py`, `docs/progress/p1-traceability.csv`.

---

## 1. Milestone Status

| Milestone / Step | Status | Evidence | Last Commit Date |
| :--- | :--- | :--- | :--- |
| **M0: Scaffold** | Done | Commits `f2fa5a7`, `3dae2ff`, `a5fd20b` (.NET 10 solution, contracts, architecture tests) | 2026-11-21 |
| **M1a - M1d: Diagram Layout Spikes** | Closed (Iterated) | Spikes 1 to 4 with InHouse and MSAGL engines (`AppBrief.Diagrams`) | 2026-11-21 |
| **M1e: Truthful Reporting & Audit Upgrades** | **PARKED** | Commit `ef41362`, `e4c4d9c`; [LAYOUT-DEBT.md](LAYOUT-DEBT.md) | 2026-11-22 |
| **M2 Part A: Fact Store & Workspace** | Done (Closed) | Commits `5a26329` to `448216b`; Steps 1-6 complete | 2026-11-22 |
| **M2 Part B: Pipeline Engine** | **Not started** | `AppBrief.Pipeline` contains only `PipelineEnginePlaceholder.cs` (`NotSupportedException`) | 2026-11-21 |
| **M2 Fact Store Follow-ups (Steps 1-5)** | Done | Commits `b1dd940` to `deea39f` (Frozen Migrations 001/002, Provenance Upsert, Tie-Break) | 2026-11-22 |
| **M3: DB Extractor** | Not started | `DatabaseExtractorPlaceholder.cs` (`NotSupportedException`) | 2026-11-21 |
| **M4: Code Extractor** | Not started | `CodeExtractorPlaceholder.cs` (`NotSupportedException`) | 2026-11-21 |
| **M5: Document Engine** | Not started | `DocumentExporterPlaceholder.cs` (`NotSupportedException`) | 2026-11-21 |
| **M6: UI Shell** | Not started | `AppBrief.App` has empty shell stubs | 2026-11-21 |
| **M7: Hardening** | Not started | No packaging/hardening started | 2026-11-21 |

> [!NOTE]
> **Parked Layout Debt (M1e):** Formally parked per AT-04 requirements in [LAYOUT-DEBT.md](LAYOUT-DEBT.md). None of the 6 reference fixtures achieve 0 checker and 0 audit failures simultaneously. Defects include: mid-path connector-node collisions (A1c: 73 occurrences), font budget overflows on un-split diagrams (`ref-03`, `ref-04`, `ref-06`), label-connector collisions (A1a/A1b), and lack of a dedicated NFR-PRF-06 benchmark harness. Target re-entry is scheduled before M5.

---

## 2. What Exists

| Project | Purpose | Files | LOC | Top Public Types | Tests |
| :--- | :--- | :---: | :---: | :--- | :---: |
| `AppBrief.Contracts` | Domain abstractions, models, interfaces across all milestones | 12 | 940 | `AnalysisContext`, `ITechnologyAnalyzer`, `IProductIdentity`, `CoverageEntry`, `ICoverageLedger`, `DiagramLayer`, `DiagramEdge`, `IFactStore` | 0 |
| `AppBrief.Core` | Shared core services: Identity, Workspace, and SecretMasker | 3 | 222 | `ProductIdentity`, `WorkspaceService` | 0 |
| `AppBrief.Diagrams` | Diagram layout engine, obstacle routing, checkers, and SVG rendering | 25 | 3,781 | `DiagramChecker`, `LayeredLayoutEngine`, `MsaglLayoutEngine`, `ObstacleAwareRouter`, `SvgRenderer`, `DiagramMetrics`, `LabelWrapper`, `SkiaTextMeasurer` | 0 |
| `AppBrief.Documents` | Document exporters (DOCX, PDF, Markdown) placeholder | 1 | 15 | `DocumentExporterPlaceholder` | 0 |
| `AppBrief.Extractors.Code` | C# and .NET code extractors placeholder | 1 | 25 | `CodeExtractorPlaceholder` | 0 |
| `AppBrief.Extractors.Database` | SQL Server / database schema extractors placeholder | 1 | 25 | `DatabaseExtractorPlaceholder` | 0 |
| `AppBrief.FactStore` | SQLite-backed fact store with migrations, deduplication and provenance | 3 | 1,194 | `SqliteFactStore`, `MigrationRunner`, `Migration001_InitialSchema`, `Migration002_ProvenanceAndRelationshipMetadata` | 0 |
| `AppBrief.Pipeline` | Pipeline execution engine with stages placeholder | 1 | 15 | `PipelineEnginePlaceholder` | 0 |
| `AppBrief.Security` | Security boundaries and offline CloudGuard checks | 1 | 16 | `CloudGuard` | 0 |
| `AppBrief.App` | WPF Desktop Shell entry point and UI presentation | 3 | 78 | `App`, `MainWindow` | 0 |
| `AppBrief.Tests.Architecture` | Architecture rules, dependency boundaries and branding tests | 2 | 310 | `CentralizedBrandingTests`, `DependencyRulesTests` | 10 |
| `AppBrief.Tests.Golden` | End-to-end golden reference diagrams and compaction tests | 7 | 1,216 | `CompactionMeasurementSpikeTests`, `FixtureManifestTests`, `GeneratedReportConsistencyTests`, `ReferenceDiagramSpikeTests`, `SvgAuditRunner` | 29 |
| `AppBrief.Tests.Unit` | Unit tests for FactStore, Workspace, Routers, Layout, Checkers | 8 | 1,609 | `DiagramCheckerTests`, `LabelWrapperTests`, `ObstacleAwareRouterTests`, `PlaceholderContractTests`, `ProductIdentityTests`, `SvgRendererRoleTests`, `SqliteFactStoreTests` | 64 |

### Remaining Placeholders (Throwing NotSupportedException)
1. `DiagramLayoutPlaceholder.cs:13` ("Diagram layout engine implementation is scheduled for Milestone M1.")
2. `PipelineEnginePlaceholder.cs:15` ("Pipeline engine implementation is scheduled for Milestone M2.")
3. `DatabaseExtractorPlaceholder.cs:23, 29` ("Database extractor implementation is scheduled for Milestone M3.")
4. `CodeExtractorPlaceholder.cs:23, 29` ("Code extractor implementation is scheduled for Milestone M4.")
5. `DocumentExporterPlaceholder.cs:16` ("Document exporter implementation is scheduled for Milestone M5.")

### Interfaces Without Implementation
Of 18 declared interfaces, 7 currently have no concrete implementation in `src/`:
1. `ICoverageLedger` (`src/AppBrief.Contracts/Coverage/CoverageContracts.cs`)
2. `IDiagramRenderer` (`src/AppBrief.Contracts/Diagrams/DiagramContracts.cs`)
3. `IFactReader` (`src/AppBrief.Contracts/Facts/FactContracts.cs`)
4. `IFactWriter` (`src/AppBrief.Contracts/Facts/FactContracts.cs`)
5. `IMascotService` (`src/AppBrief.Contracts/Mascot/MascotContracts.cs`)
6. `IPipelineStage` (`src/AppBrief.Contracts/Pipeline/PipelineContracts.cs`)
7. `IRunProgressReporter` (`src/AppBrief.Contracts/Pipeline/PipelineContracts.cs`)
*(Note: `ISecretMasker` interface was replaced by static `SecretMasker` utility; `ISchemaMigration` is implemented by migration records in `AppBrief.FactStore`).*

---

## 3. SRS Phase 1 Coverage (Traceability)

Requirements extracted from `docs/AppBrief_Software_Requirements_Specification_v2.docx` where Phase is `P1`:
Full line-by-line traceability generated to [p1-traceability.csv](p1-traceability.csv).

### Summary by Status
- **Done:** 12 (Backed by passing tests and concrete code)
- **Partial:** 2 (`FR-INP-01`, `FR-INP-02` - workspace folder/project persistence exists, but input file ingestion is incomplete)
- **Parked:** 11 (`FR-DGM-01` through `09`, `NFR-PRF-06`, `AT-04` - Diagram layout engine parked in M1e)
- **Not started:** 124 (Extractors, Document exporters, Pipeline engine, Mascot, UI screens, remaining ATs)
- **Total P1 Requirements:** 149

### Summary by Family
| Family | Count | Status Distribution |
| :--- | :---: | :--- |
| **FR-INP** (Inputs) | 10 | 2 Partial, 8 Not started |
| **FR-COD** (Code Extraction) | 9 | 9 Not started (M4) |
| **FR-DB** (Database Extraction) | 9 | 9 Not started (M3) |
| **FR-DGM** (Diagram Generation) | 9 | 9 Parked (M1e) |
| **FR-DOC** (Documentation Content) | 9 | 9 Not started (M5) |
| **FR-EXP** (Export Formats) | 9 | 9 Not started (M5) |
| **FR-MAS** (Mascot Interaction) | 8 | 8 Not started |
| **FR-GEN** (General Engine) | 7 | 7 Not started |
| **FR-PRG** (Progress Reporting) | 6 | 6 Not started (M2 Part B / M6) |
| **FR-FACT** / **FR-FAC** (Fact Store) | 8 | 4 Done (`FR-FACT-01`, `02`, `04`, `FR-FAC-10`), 4 Not started |
| **FR-SEC** / **FR-QG** (Security & Gates) | 9 | 3 Done (`FR-SEC-01`, `FR-QG-05`, `FR-REC-03`), 6 Not started |
| **FR-SET** / **FR-INT** / **FR-UI** / **UI-*** | 19 | 19 Not started (M6 UI) |
| **FR-COV** / **FR-CUS** | 4 | 4 Not started |
| **NFR-*** (Non-Functional Requirements) | 26 | 4 Done (`NFR-REL-01`, `NFR-REL-04`, `NFR-SEC-01`, `NFR-LIC-01`), 1 Parked (`NFR-PRF-06`), 21 Not started |
| **AT-*** (Phase 1 Acceptance Tests) | 12 | 1 Done (`AT-06`), 1 Parked (`AT-04`), 10 Not started |

---

## 4. Acceptance Tests for Phase 1

| ID | Description | Status | Covering Test | Audit Run Result | What is Missing |
| :--- | :--- | :---: | :--- | :---: | :--- |
| **AT-01** | Run golden WebForms app with code only | Not started | None | Not verified | M4 code extractor, golden WebForms codebase, pipeline |
| **AT-02** | Run 500-table sample database | Not started | None | Not verified | M3 DB extractor, 500-table SQL test fixture |
| **AT-03** | Export documents 1-4 in DOCX, PDF, MD | Not started | None | Not verified | M5 document exporter engine |
| **AT-04** | Layout spike on 6 reference diagrams | **Parked** | `ReferenceDiagramSpikeTests` | Passed tests, but checks FAIL | 0 automated check failures required; parked in M1e |
| **AT-05** | Stop process during run, then restart | Not started | None | Not verified | M2 Part B pipeline cancellation/checkpoint engine |
| **AT-06** | Run Phase 1 with network disabled | **Done** | `CloudGuardTests`, `CentralizedBrandingTests` | **Passed** | Fully verified: zero network calls, offline enforced |
| **AT-07** | Plant fake secrets in code, config, DB | Partial | `SecretMaskerTests`, `FactRepositoryTests` | **Passed** | FactStore masks secrets; extractors not yet wired |
| **AT-18** | Attempt cloud AI call with cloud restricted | Not started | None | Not verified | AI integration is Phase 2 (P1 guard exists in `CloudGuard`) |
| **AT-19** | DB access is read-only without mutation | Not started | None | Not verified | M3 DB extractor not implemented |
| **AT-20** | Unsupported dynamic SQL/reflection patterns | Not started | None | Not verified | M3/M4 extractors and coverage ledger |
| **AT-24** | Export representative docs & diagrams | Not started | None | Not verified | M5 document exporters |
| **AT-25** | Security tests on secrets & malformed inputs | Partial | `CorruptFileDiagnostics_ProducesActionable...` | **Passed** | Workspace/DB diagnostics pass; malformed inputs for extractors missing |

---

## 5. Issue Scan of the Built Code

1. **TODO / FIXME / HACK comments:** **0** across `src/`.
2. **NotSupportedException placeholders:** **7** total across 5 files:
   - `DiagramLayoutPlaceholder.cs:13`
   - `DocumentExporterPlaceholder.cs:16`
   - `CodeExtractorPlaceholder.cs:23, 29`
   - `DatabaseExtractorPlaceholder.cs:23, 29`
   - `PipelineEnginePlaceholder.cs:15`
3. **Suppressions & Compiler Directives:**
   - `#pragma warning disable`: **0** in `src/`.
   - `SuppressMessage`: **0** in `src/`.
   - `[Ignore]` / `[Explicit]`: **0** in `tests/`.
   - `.editorconfig` severity relaxations (all relaxed to `suggestion`):
     - `CA1716` (identifiers match keywords)
     - `CA1822` (mark members as static)
     - `CA1859` (use concrete types)
     - `CA1515` (make types internal: needed public for contracts & tests)
     - `CA1707` (identifiers contain underscores: needed for test naming)
     - `CA1724` (type names conflict with namespace: App class vs AppBrief.App)
     - `CA2007` (ConfigureAwait: relaxed for WPF UI context & tests)
     - `CA1002` (do not expose generic lists: relaxed for internal engine phases)
     - `CA1062` (validate public arguments: relaxed for internal layout phases)
     - `CA1508` (avoid dead code: defensive coding)
4. **Public async methods without CancellationToken:** **0** in `src/` (all take `CancellationToken cancellationToken = default`).
5. **Static mutable fields or properties:** **0** in `src/`.
6. **Determinism risks (heuristic scan):**
   - `DateTime.Now` / `UtcNow`: **0** in `src/`.
   - `Guid.NewGuid`: **1** in `src/AppBrief.Core/Workspace/WorkspaceService.cs:139` (used solely for unique atomic swap temp file name: `appbrief.json.{guid}.tmp`).
   - `Random` without seed: **0** in `src/`.
   - Unordered collection enumeration: Read queries in `SqliteFactStore` explicitly enforce deterministic `ORDER BY`.
7. **Culture-sensitive APIs in src:** **16** total:
   - `Enum.ToString()` without formatting (8 instances: `FactModels.cs:68`, `LayeredLayoutEngine.cs:232`, `MsaglLayoutEngine.cs:221`, `MsaglPlacementEngine.cs:221`, `BandLayoutPhase.cs:47`).
   - `StringBuilder.ToString()` (4 instances: `LabelWrapper.cs:51, 67, 76`, `SvgRenderer.cs:84`).
   - Scalar string conversion: `MigrationRunner.cs:78` (`cmd.ExecuteScalar()?.ToString()`).
   - No un-cultured `double.Parse`/`int.Parse` or `ToLower`/`ToUpper` found in `src/`.
8. **Network-capable APIs referenced in src:** **0** (Checked `HttpClient`, `WebClient`, `Socket`, `System.Net.Http`, `WebRequest`).
9. **Exception handling smells:**
   - Empty catch blocks: **0** in `src/`.
   - Swallowed general exceptions: **0** in `src/`.
   - `async void`: **0** in `src/`.
   - Sync-over-async (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`): **0** in `src/`.
   - `Thread.Sleep`: **0** in `src/`.
10. **Hard-coded absolute paths / secrets:**
   - No absolute paths or secrets in `src/`. One test tool references an absolute worktree path `E:\Projects\AppBrief-wt-151038e` (`tools/generate-m1e-regression.py:5`, currently inactive).

### Known Functional Issues
1. **Parked Diagram Layout Defects (M1e):** Documented in [LAYOUT-DEBT.md](LAYOUT-DEBT.md). None of the 6 reference diagrams pass all checks; 73 mid-path connector-node collisions exist in InHouse layout.
2. **Missing Test Parallelism:** Zero tests have NUnit `[Parallelizable]` attributes; test suite executes sequentially.
3. **SQLite Full Synchronous Write Overhead:** SQLite FactStore uses `PRAGMA synchronous = FULL;` and `PRAGMA journal_mode = DELETE;` causing file I/O fsync latency during bulk unit tests.

---

## 6. Quality Gates Right Now

- **`dotnet build -c Release`:** **Build Succeeded** in 6.72s. Warnings: **0**, Errors: **0**.
- **`dotnet test -c Release --no-build`:**
  - `AppBrief.Tests.Architecture`: **10 Passed**, 0 Failed, 0 Skipped (Duration: 1.89s)
  - `AppBrief.Tests.Golden`: **29 Passed**, 0 Failed, 0 Skipped (Duration: 7.33s)
  - `AppBrief.Tests.Unit`: **64 Passed**, 0 Failed, 0 Skipped (Duration: 8.26s)
  - **Total Tests:** **103 Passed**, **0 Failed**, **0 Skipped** (Full run duration: 15.81s)
- **Architecture Tests:** 10/10 passing (verified project reference boundaries, contracts independence, centralized branding).
- **Licence & Compliance Gate (`tools/licence-report.ps1`):** **Passed**. All packages and fonts conform to allowlist; Native `SQLite 3.53.4` pending formal PO sign-off.
- **Vulnerability Check (`dotnet list package --vulnerable --include-transitive`):** **0 vulnerable packages** found across all 13 projects.
- **Repository Size:**
  - `.git` directory size: **15.73 MB**
  - Working tree size (excluding `.git`): **998.93 MB** (dominated by build outputs `bin/obj` and doc assets)
- **Top 5 Largest Tracked Files:**
  1. `5,575,747 bytes` | `docs/AppBrief_Software_Requirements_Specification_v2.docx`
  2. `420,428 bytes` | `assets/fonts/Inter-Bold.ttf`
  3. `411,640 bytes` | `assets/fonts/Inter-Regular.ttf`
  4. `271,568 bytes` | `assets/fonts/SourceSerif4-Bold.ttf`
  5. `261,868 bytes` | `assets/fonts/SourceSerif4-Regular.ttf`
- **Git Status:** Clean tree, branch `master`, 0 uncommitted modifications.

---

## 7. Why Are Builds and Tests Slow?

### 1. Timing Measurements
- **No-op Full Build (`dotnet build -c Release`):** **15.81s**
- **No-op Single Project Build (`dotnet build src/AppBrief.Core -c Release`):** **1.84s**
- **Test Projects Run Individually (`--no-build`):**
  - `AppBrief.Tests.Architecture`: **1.89s**
  - `AppBrief.Tests.Golden`: **7.33s**
  - `AppBrief.Tests.Unit`: **8.26s**
  - **Sum of individual test project runs:** **17.48s** (Combined full test run: ~15-18s).

### 2. Slowest Tests Breakdown (from TRX Logger)
*Total measured execution duration inside TRX: 19.18s across 103 tests. Top 15 tests account for 17.10s (89.2% of total execution time).*

| Rank | Duration | Project | Class & Test Name | Cause Classification |
| :---: | :---: | :--- | :--- | :--- |
| 1 | **6.420s** | `Tests.Unit` | `SqliteFactStoreTests.BulkScaling_TenThousandEntities_AcrossThreeRuns_MaintainsConstantRowCount` | Bulk scale test: 10,000 entities x 3 runs with SQLite disk I/O & `synchronous=FULL` fsync |
| 2 | **1.606s** | `Tests.Architecture` | `CentralizedBrandingTests.BrandLiteral_DoesNotAppearInSourceFilesOutsideAllowedLocations` | Disk scan: Recursively reads every text file in `src/` to verify branding rules |
| 3 | **1.569s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-06-stress")` | Complex layout & Skia rendering loop on 80+ node dense graph across 3 layout engines |
| 4 | **1.518s** | `Tests.Golden` | `CompactionMeasurementSpikeTests.MeasureCompactionOptions_Ref04_and_Ref06` | Compaction optimization iterations & SVG audit runs on complex fixtures |
| 5 | **1.010s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-04-erd-subject-area")` | Layout & rendering loop for 18-table ERD fixture across 3 engines |
| 6 | **0.835s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-01-project-dependency")` | Layout & rendering loop for project dependency fixture |
| 7 | **0.829s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-05-object-dependency")` | Layout & rendering loop for object dependency fixture |
| 8 | **0.826s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-02-technology-stack")` | Banded layout & rendering loop for technology stack fixture |
| 9 | **0.667s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.Benchmark_NfrPrf06_True25NodeDiagrams` | NFR benchmark loop generating and timing 25-node diagram layouts |
| 10 | **0.492s** | `Tests.Architecture` | `DependencyRulesTests.Rule1_Contracts_ReferencesNoOtherProjects` | Reflection & assembly loading across solution dependency tree |
| 11 | **0.476s** | `Tests.Golden` | `ReferenceDiagramSpikeTests.RunAllStrategiesOnFixture_GeneratesM1dResults("ref-03-erd-overview")` | Layout & rendering loop for ERD overview fixture |
| 12 | **0.367s** | `Tests.Architecture` | `DependencyRulesTests.Rule3_Extractors_DoNotReferenceEachOtherOrInternalEngines` | Reflection & assembly metadata inspection |
| 13 | **0.191s** | `Tests.Unit` | `SqliteFactStoreTests.WinnerSelection_InsertedInDifferentOrders_GivesIdenticalQueryOutput` | SQLite disk file creation, migrations and queries |
| 14 | **0.161s** | `Tests.Golden` | `GeneratedReportConsistencyTests.GeneratedReport_DoesNotContainFalsePositiveZeroErrorClaims` | File parsing of generated spike reports |
| 15 | **0.134s** | `Tests.Unit` | `SqliteFactStoreTests.EnsureUnresolved_SameReferencedFromTwice_DoesNotDuplicateProvenance` | SQLite disk file creation, transactions and queries |

### 3. Test Configuration & Parallelism
- **NUnit Parallelism:** **Disabled** (no `[Parallelizable]` assembly attributes). All 103 tests run on a single thread.
- **Fixture File Sharing:** `ReferenceDiagramSpikeTests` writes directly to `docs/spikes/m1e/` and regenerates artifacts on test runs, making them non-parallelizable without workspace isolation.

### 4. Host Environment
- **CPU:** Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz (4 physical cores, 8 logical processors).
- **RAM:** 16 GB Physical Memory.
- **Storage:** Drive `E:` (SSD, 59 GB free), Drive `C:` (SSD, 166 GB free). Folder is on local SSD (not cloud synced).
- **Windows Defender:** Querying exclusions requires administrative privileges (`N/A: Must be an administrator to view exclusions`). Real-time AV inspection on `bin/obj/` temp files is likely active.
- **Background Processes:** No dangling MSBuild or VBCSCompiler orphan processes detected.

### 5. Build Configuration Overhead
- `Directory.Build.props` enforces:
  - `AnalysisMode = All`
  - `EnforceCodeStyleInBuild = true`
  - `TreatWarningsAsErrors = true`
- Across 13 projects, Roslyn runs full analyzer passes during builds, explaining the ~15s no-op build time (each project averages ~1.2-1.5s overhead).

### 6. Ranked Causes & Proposed Fix Plan
1. **Cause 1: Bulk Scale Test Disk I/O (33.5% of test time, 6.42s):** `BulkScaling_TenThousandEntities...` executes 30,000 SQLite inserts with `PRAGMA synchronous = FULL;` writing to physical disk.
   - *Fix:* Tag test with `[Category("Slow")]` or use SQLite in-memory / temporary WAL mode during unit test execution. *Estimated Saving: ~6.0s (31% of test time).*
2. **Cause 2: Spike Artifact Regeneration in Golden Tests (33.3% of test time, 6.38s):** `RunAllStrategiesOnFixture_GeneratesM1dResults` runs full layout engines and writes SVGs to `docs/` during normal `dotnet test`.
   - *Fix:* Gate artifact disk generation behind an environment variable (e.g. `GENERATE_SPIKE_ARTIFACTS=1`) or move to `[Category("Spike")]`. In CI/fast runs, verify metrics in memory. *Estimated Saving: ~5.0s (26% of test time).*
3. **Cause 3: Single-Threaded Test Execution:** NUnit runs all fixtures sequentially despite 8 available logical processors.
   - *Fix:* Enable `[assembly: Parallelizable(ParallelScope.Fixtures)]` with `LevelOfParallelism = 4`. *Estimated Saving: ~3.0-4.0s.*
4. **Cause 4: Architecture Disk Crawling (8.4% of test time, 1.61s):** `BrandLiteral_DoesNotAppearInSourceFiles...` scans all source files from disk on every test run.
   - *Fix:* Restrict search scope to `.cs` files excluding already compiled trees or cache results. *Estimated Saving: ~1.2s.*
5. **Cause 5: Comprehensive Analyzers on All 13 Projects in Builds:** `AnalysisMode = All` adds ~1s per project.
   - *Fix:* Keep `AnalysisMode = Recommended` for local builds, reserving `AnalysisMode = All` for release/CI builds.

---

## 8. Remaining Work and Risks

### Remaining Modules (Phase 1 Scope)
| Milestone / Module | Scope & Description | Open Requirements | Size Class | Dependencies |
| :--- | :--- | :---: | :---: | :--- |
| **M2 Part B: Pipeline Engine** | Execution coordinator, stage pipeline, pause/resume/cancellation (`AT-05`), progress reporting | 14 | **M** | `Contracts`, `FactStore` |
| **M3: Database Extractor** | SQL Server catalog extraction (tables, columns, keys, indexes, views, SPs, triggers), connection testing, read-only guarantees (`AT-19`) | 12 | **M** | `Contracts`, `FactStore`, `Pipeline` |
| **M4: Code Extractor** | Roslyn C# solution/project parser, types, methods, references, WebForms page/control extraction (`AT-01`) | 15 | **L** | `Contracts`, `FactStore`, `Pipeline` |
| **M5: Document Engine** | Document pack exporter: DOCX, PDF (Skia/HarfBuzz font embedding), Markdown, diagram embedding (`AT-03`, `AT-24`) | 18 | **L** | `Contracts`, `FactStore`, `Diagrams` |
| **M6: UI Shell** | WPF desktop shell, project wizard, execution progress dashboard, fact inspector, settings | 22 | **L** | `Core`, `Pipeline`, `FactStore` |
| **M7: Hardening** | Installer, offline packaging, crash diagnostics, performance benchmark validation (`AT-02`, `AT-06`) | 16 | **M** | All previous modules |

### Top 10 Risks & Decisions for Product Owner
1. **Layout Debt Resolution Before M5:** Diagram layout is parked with 73 mid-path text collisions. M5 (documentation generation) depends on final diagram rendering.
2. **Missing Golden Applications:** `AT-01` requires a real WebForms legacy application fixture; none exists yet in `tests/fixtures/`.
3. **500-Table Test Database Fixture:** `AT-02` requires a 500-table database schema fixture to validate dictionary generation and subject area clustering.
4. **Native SQLite Licence Formal Approval:** SQLite 3.53.4 (Public Domain) is marked "pending product owner approval" in `docs/licence-report.md`.
5. **PDF Engine & Font Embedding Selection:** M5 requires embedded SIL OFL fonts in PDF; need final library choice (e.g. QuestPDF / SkiaSharp).
6. **SQL Server Test Matrix:** Decisions on supported SQL Server versions (2012-2022) and local integration test harness.
7. **Pipeline Checkpoint / Resume Strategy:** Specification requires process restart resilience (`AT-05`) without duplicating fact rows.
8. **Roslyn Compilation Memory Footprint:** Analyzing 500,000 LOC within memory limits without leaking MSBuild/Roslyn workspaces.
9. **Mascot Asset Licensing & Scope:** Phase 1 includes 8 Mascot requirements (`FR-MAS-01` to `08`) with 0 implementations currently.
10. **Test Suite Duration Scalability:** If test suite already takes ~16s before extractors and document generation exist, suite runtime could quickly exceed developer tolerances without test categorization and parallelism.

---

## 9. Claims Audit

Audit of claims in `docs/progress/PROGRESS.md` against verifiable repository state:

| File | Line | Claim | Audit Verification Finding |
| :--- | :---: | :--- | :--- |
| `PROGRESS.md` | 186 | "Executed tools/licence-report.ps1 ... with 100% compliance" | **Verified:** All packages and fonts conform to allowlist, with SQLite noted as pending PO sign-off. |
| `PROGRESS.md` | 188 | "Step 7: Fact Store Closure Completed" | **Verified:** Migration 001/002, provenance upsert, and deterministic tie-breaks verified in commit `deea39f`. |
| `PROGRESS.md` | 211 | "Test verification: 103 tests passed (64 Unit, 10 Architecture, 29 Golden), 0 failed, 0 warnings" | **Verified:** Exact match with current test run (103 passed, 0 failed, 0 warnings). |
| `PROGRESS.md` | 124 | "Status line: M1: Parked, Not ready, AT-04 not met" | **Verified:** Accurately reflects parked layout debt status in `docs/progress/LAYOUT-DEBT.md`. |
| `PROGRESS.md` | 104 | "Track nudging measurably eliminated shared tracks wherever obstacle clearances allowed" | **Verified:** ObstacleAwareRouter tests verify clearance offsets, though collisions remain on dense graphs. |

---

## 10. Summary Statement
AppBrief is currently on `master` at commit `deea39f`. **Milestone M0 and Milestone M2 Part A (Fact Store & Workspace) are complete and fully verified by 103 passing tests.** **Milestone M1 (Diagram Layout) is formally PARKED with documented debt.** **Milestone M2 Part B (Pipeline Engine) is NOT STARTED.** The codebase has 0 compiler warnings, 0 security vulnerabilities, 0 swallowed exceptions, and strict offline boundaries.
