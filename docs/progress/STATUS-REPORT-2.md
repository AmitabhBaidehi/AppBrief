# AppBrief Status Audit Report 2

Date: 2026-11-23  
Repository: `e:\Projects\AppBrief`  
Branch: `master`  
Commit: `382f6b4` (`m4c: phase 1 - synthetic golden fixtures for MVC/Core, services, and SharePoint 2016`)

---

## 1 Baseline

### 1.1 Git Log (Last 40 Commits)
- `382f6b4` m4c: phase 1 - synthetic golden fixtures for MVC/Core, services, and SharePoint 2016
- `68cf9f2` m4b: phase 2 - ASP.NET WebForms markup extractor, control tree, and AT-01 verification
- `e3cba03` m4b: phase 1 - extend golden WebForms fixture with rich markup and oracle models
- `18b9994` m4a: phase 2 - C# extractor core, project graph, config, and reflection detection
- `d511138` m4a: phase 1 - synthetic golden WebForms fixture and manifest oracle tests
- `67e8212` m3c: phase 2 - pipeline integration, live end-to-end measurement, and AT-19 complete verification
- `c7b431f` m3c: phase 1 - subject areas deterministic clustering, fact persistence, and design note
- `e60b84c` m3b: phase 2 - dependency graph, coverage ledger, AT-20 and AT-02 fact validation
- `fc16267` m3b: phase 1 - T-SQL ScriptDom parser, reference visitor, and oracle verification
- `02d7626` m3b: step 0 - M3a hardening, generalized SecretMasker, AT-19 contained least privilege, and version-aware permissions
- `fdc67af` docs: update progress log and p1 traceability for milestone M3a
- `848ae21` m3a: phase 3 - live SQL Server integration tests, least privilege AT-19, and timeout verification
- `ede9388` m3a: phase 2 - catalog extraction into Fact Store as pipeline stage with failure isolation
- `3183e23` m3a: phase 1 - SQL Server connection layer, read-only query gateway, and permission model
- `5f13a0e` m3a: step 0 - decisions applied: linked-server static sample and SqlClient SNI exception
- `258ef52` f1: phase 3 - live SQL Server verification against throwaway db and documentation
- `b1734e4` f1: phase 2 - T-SQL schema emission, fixture manifest tests, and planted secret checks
- `9809cb2` f1: phase 1 - 500-table database fixture generator, model, and independent oracle
- `66da349` test: verify actionable diagnostic on concurrent run and temp file cleanup
- `75432b1` docs: refresh licence compliance report
- `cf9567b` q1: phase 3 - close m2b gaps, complete crash point verification, and update progress tracking
- `b36dfba` q1: phase 2 - fixture-level test parallelism, how-to-test guide, and dev run optimization
- `cf2ab58` q1: phase 1 - profile bottlenecks, no-op build root cause, fast bulk scaling, and spike test isolation
- `161ec1b` m2b: step 3 - AT-05 simulated crash recovery, actionable diagnostics, cancellation latency, and progress documentation
- `65f0ec2` m2b: step 2 - checkpointing, cooperative pause, resume, cancel, startup recovery, and single-step invalidation
- `ff83f52` m2b: step 1 - run state store, Migration003 schema, workspace locking, and persistence tests
- `a2b0ede` docs: correct P1 requirements overclaims to Partial in traceability
- `d327aee` docs: record milestone M2b-1 pipeline engine core progress
- `6fddc67` m2b: step 3 - progress reporter, ETA throughput window, artifact events, secret-masked run log, and placeholder retirement
- `73f21d5` m2b: step 2 - pipeline executor with bounded concurrency, failure isolation, and deterministic ordering
- `3416986` m2b: step 1 - run plan, topological sorting, wave decomposition, and subset closure
- `634235f` status: full project status report
- `deea39f` m2: step 5 - migration 002, provenance upsert and relationship metadata
- `3ece123` m2: step 4 - closure evidence and unresolved-reference dedupe
- `0ec083b` m2: step 3 - fact store closure completed and reports made truthful
- `e9bbd55` m2: fact store - closure: design note, frozen migrations, unresolved refs, legacy removal, benchmark truth
- `7604ea3` m2: fact store - follow-up tests and measurements
- `e4c4d9c` m1e: park - regression table, matrix definitions, determinism and benchmark corrections
- `3fa7d72` m2: step 2 - fact store tests and boundaries
- `b1dd940` m2: step 1 - fact store schema, migrations, stable ids

### 1.2 Git Working Tree Status
- Branch: `master`
- Status: Clean (0 uncommitted, 0 untracked files).

### 1.3 Release Build
- Build Command: `dotnet build -c Release`
- Diagnostics: **0 Warning(s), 0 Error(s)**
- Build Elapsed Time: 36.98 seconds.

### 1.4 Fast Test Counts (`Category!=Slow & Category!=Integration`)
Total fast tests passed: **187** (0 failed, 0 skipped).
- `AppBrief.Tests.Golden`: **27 passed** (0 failed, 0 skipped, Duration: ~5-6 s)
- `AppBrief.Tests.Architecture`: **12 passed** (0 failed, 0 skipped, Duration: ~1 s)
- `AppBrief.Tests.Unit`: **148 passed** (0 failed, 0 skipped, Duration: ~9-11 s)

### 1.5 Full Test Suite Run (Once)
Total tests discovered and executed: **194** (194 passed, 0 failed, 0 skipped, 0 inconclusive).
- `AppBrief.Tests.Unit`: 153 passed (including 1 Slow, 4 Integration)
- `AppBrief.Tests.Golden`: 29 passed (including 2 Slow)
- `AppBrief.Tests.Architecture`: 12 passed
- Integration test status: 4 tests in `SqlServerLiveIntegrationTests` all passed against local SQL Server instance.
- Slow test status: 3 tests tagged `[Category("Slow")]` all passed.

### 1.6 Top 10 Slowest Tests
1. `LiveEndToEndPipeline_Db500Fixture_MeasuresTimeAndPeakWorkingSet_NFR_PRF_05`: 16,000 ms (16 s) - `SqlServerLiveIntegrationTests`
2. `AT_19_ReadOnlyLeastPrivilegeUser_ExtractionSucceedsWithoutSourceMutation`: 13,000 ms (13 s) - `SqlServerLiveIntegrationTests`
3. `CancellationAndTimeout_CommandTimeoutAndCancelLatencyUnderOneSecond`: 8,000 ms (8 s) - `SqlServerLiveIntegrationTests`
4. `LiveExtraction_500TableFixture_MatchesExpectedFactsAndMasksSecrets`: 8,000 ms (8 s) - `SqlServerLiveIntegrationTests`
5. `BulkScaling_TenThousandEntities_AcrossThreeRuns_MaintainsConstantRowCount`: 7,000 ms (7 s) - `SqliteFactStoreTests`
6. `AT20_DynamicSqlAndEncryptedProcedures_RecordedAsUnsupportedOrSkipped_CoveragePartial`: 5,000 ms (5 s) - `DependencyGraphAndCoverageTests`
7. `Generator_Is100PercentDeterministic_ByteIdentical`: 4,000 ms (4 s) - `GoldenWebFormsFixtureConsistencyTests`
8. `IncrementalRerun_IsDeterministic_AndDoesNotDuplicateFacts`: 4,000 ms (4 s) - `CSharpExtractorTests`
9. `GoldenWebForms_FullPipelineRun_MatchesExpectedFacts`: 3,000 ms (3 s) - `CSharpExtractorTests`
10. `SimulatedCrashPoints_EngineRecoversAndFinalFactsEqualUninterruptedRun_AT_05`: 2,000 ms (2 s) - `PipelineCrashAndDiagnosticsTests`

---

## 2 Milestones

| Milestone | Status | Key Commits | Evidence (Files & Tests) | PROGRESS.md Agreement & Discrepancies |
|---|---|---|---|---|
| **M0** (Spike & Arch Setup) | Done | Initial commits | `Directory.Build.props`, solution structure | Agrees with log and code. |
| **M1** (Diagram Engine Spike) | **Parked** | `e4c4d9c`, `fd17863`, `5df7f5a`, `710f33f` | `docs/spikes/m1e/`, `LAYOUT-DEBT.md`, `ReferenceDiagramSpikeTests.cs` | Agrees. Parked due to routing/text-collision layout debt. |
| **M2 Part A** (Fact Store Core) | Done | `b1dd940`, `3fa7d72`, `e9bbd55`, `0ec083b`, `deea39f` | `SqliteFactStore.cs`, Migrations 001/002, `SqliteFactStoreTests.cs` | Agrees. Frozen migrations verified. |
| **M2 Part B** (Pipeline Engine Core) | Done | `3416986`, `73f21d5`, `6fddc67`, `ff83f52`, `65f0ec2`, `161ec1b` | `PipelineEngine.cs`, `RunPlanBuilder.cs`, `RunStateStore.cs`, `PipelineCrashAndDiagnosticsTests.cs` | Agrees. Pipeline execution, pause/resume, and crash recovery verified. |
| **Q1** (Quality & Optimization) | Done | `cf2ab58`, `b36dfba`, `cf9567b` | Test parallelism, bulk scaling fast-path, `HOW-TO-TEST.md` | Agrees. |
| **F1** (db500 Fixture) | Done | `9809cb2`, `b1734e4`, `258ef52` | `tools/generate-db500-fixture.py`, `tests/fixtures/db500/`, `Db500FixtureConsistencyTests.cs` | Agrees. Determinism and planted secrets verified. |
| **M3a** (DB Connection & Catalog) | Done | `5f13a0e`, `3183e23`, `ede9388`, `848ae21` | `SqlServerCatalogDataSource.cs`, `ReadOnlyQueryGateway.cs`, `SqlServerLiveIntegrationTests.cs` | Agrees. |
| **M3b** (T-SQL Parsing & Dependency) | Done | `02d7626`, `fc16267`, `e60b84c` | `TSqlModuleParser.cs`, `SqliteCoverageLedger.cs`, `TSqlParserOracleComparisonTests.cs` | Agrees. Denominator bug fixed (counts all 250 modules). |
| **M3c** (Subject Areas & Live E2E) | Done | `c7b431f`, `67e8212` | `SubjectAreaClusterer.cs`, `DatabasePipelineIntegrationTests.cs`, `LiveEndToEndPipeline_Db500Fixture` | Agrees. 500 tables extracted in 11.39s (<120s), peak 117 MB (<4GB). |
| **M4a** (WebForms Fixture & C# Core) | Done | `d511138`, `18b9994` | `tools/generate-golden-webforms-fixture.py`, `CSharpSyntaxExtractor.cs`, `CSharpExtractorTests.cs` | Agrees. Roslyn syntax tree parsing without semantic model. |
| **M4b** (WebForms Markup & AT-01) | Done | `e3cba03`, `68cf9f2` | `WebFormsMarkupScanner.cs`, `WebFormsMarkupStage.cs`, `WebFormsMarkupExtractorTests.cs` | Agrees. 100% oracle match on pages/controls/handlers. |
| **M4c Phase 1** (Golden Fixtures) | Done | `382f6b4` | `tools/generate-golden-mvc-core.py`, `tools/generate-golden-services.py`, `tools/generate-golden-sharepoint2016.py`, `GoldenFixturesConsistencyTests.cs` | **Code ahead of PROGRESS.md**: committed in git with passing tests, but not yet logged in PROGRESS.md. |
| **M4c Phase 2** (MVC/Services Extractor) | Not started | None | Code placeholders | Agrees with code state. |
| **M4c Phase 3** (SharePoint & Gate) | Not started | None | Code placeholders | Agrees with code state. |
| **M1e-R** (Layout Re-entry) | Not started | None | Parked | Agrees. |

---

## 3 Traceability Audit (Mechanical)

### 3.1 Traceability Counts
From `docs/progress/p1-traceability.csv` (149 rows total):
- **Done**: 46
- **Partial**: 17
- **Parked**: 11
- **Not started**: 75

#### Breakdown by Requirement Family
- **AT** (Acceptance Tests): Done 4, Partial 3, Not started 4, Parked 1 (Total: 12)
- **FR-COD** (Code Extractor): Done 6, Not started 3 (Total: 9)
- **FR-COV** (Coverage Ledger): Done 3, Not started 0 (Total: 3)
- **FR-CUS** (Customizations): Not started 1 (Total: 1)
- **FR-DB** (Database Extractor): Done 4, Partial 5 (Total: 9)
- **FR-DGM** (Diagrams): Parked 9 (Total: 9)
- **FR-EXP** (Export/Documents): Not started 9 (Total: 9)
- **FR-FAC / FR-FACT** (Fact Store): Done 5, Not started 3 (Total: 8)
- **FR-GEN** (Pipeline & Core): Done 2, Partial 2, Not started 3 (Total: 7)
- **FR-INP** (Input & Workspace): Done 4, Partial 3, Not started 3 (Total: 10)
- **FR-INT** (Interfaces): Not started 2 (Total: 2)
- **FR-MAS** (Mascot): Not started 8 (Total: 8)
- **FR-PRG** (Progress & ETA): Done 6, Not started 0 (Total: 6)
- **FR-QG** (Quality Gate): Done 1, Not started 3 (Total: 4)
- **FR-REC** (Recovery & Diagnostics): Done 1, Not started 0 (Total: 1)
- **FR-SEC** (Security): Done 2, Partial 2, Not started 1 (Total: 5)
- **FR-SET** (Settings & Testing): Done 1, Not started 4 (Total: 5)
- **FR-UI / UI** (User Interface): Not started 12 (Total: 12)
- **NFR-CMP** (Compatibility): Not started 3 (Total: 3)
- **NFR-LIC** (Licensing): Done 1, Not started 0 (Total: 1)
- **NFR-MAS** (Mascot NFR): Not started 2 (Total: 2)
- **NFR-MNT** (Maintainability): Not started 5 (Total: 5)
- **NFR-PRF** (Performance): Done 1, Partial 2, Parked 1 (Total: 4)
- **NFR-REL** (Reliability): Done 4, Not started 0 (Total: 4)
- **NFR-SEC** (Security NFR): Done 1, Not started 4 (Total: 5)
- **NFR-USA** (Usability): Not started 2 (Total: 2)
- **NFR-VAL** (Validation): Not started 3 (Total: 3)

### 3.2 Audit of Every Done Row
All 46 rows marked Done in `p1-traceability.csv`:
1. `FR-INP-03`: `SourceInventoryScanner.cs`, `CodeInventoryStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
2. `FR-INP-08`: `SourceInventoryScanner.cs` read-only FileAccess, `ReadOnlyQueryGateway.cs`, `ReadOnlyGatewayAndConnectionTests.cs` (fast, passing).
3. `FR-INP-09`: `CodeExtractorOptions.cs`, `CodeInventoryStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
4. `FR-INP-11`: `CSharpExtractorTests.IncrementalRerun_IsDeterministic_AndDoesNotDuplicateFacts` (fast, passing).
5. `FR-COD-01`: `CSharpSyntaxExtractor.cs`, `CSharpExtractorStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
6. `FR-COD-02`: `SourceInventoryScanner.cs`, `CodeInventoryStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
7. `FR-COD-03`: `CSharpSyntaxExtractor.cs`, `CSharpExtractorStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
8. `FR-COD-04`: `WebFormsMarkupScanner.cs`, `WebFormsMarkupStage.cs`, `WebFormsMarkupExtractorTests.cs` (fast, passing).
9. `FR-COD-08`: `ConfigFileParser.cs`, `CSharpExtractorStage.cs`, `CSharpExtractorTests.cs` (fast, passing).
10. `FR-COD-18`: `SourceInventoryScanner.cs`, `CodeInventoryStage.cs`, `CSharpExtractorTests.cs`, `SqliteFactStoreTests.cs` (fast, passing).
11. `FR-DB-03`: `TSqlModuleParser.cs`, `TSqlModuleParserTests.cs`, `TSqlParserOracleComparisonTests.cs` (fast, passing).
12. `FR-DB-04`: `SqlServerCatalogDataSource.cs`, `GetDependencies.sql`, `DependencyGraphAndCoverageTests.cs` (fast, passing).
13. `FR-DB-12`: `docs/DB-PERMISSIONS.md`, `SqlServerLiveIntegrationTests.cs` (Integration, passing).
14. `FR-DB-13`: `ReadOnlyQueryGateway.cs`, `SqlServerLiveIntegrationTests.cs` (Integration, passing).
15. `FR-FACT-01`: `SqliteFactStore.cs` schema v2, `SqliteFactStoreTests.cs` (fast, passing).
16. `FR-FACT-02`: `EntityIdGeneratorTests`, `FactRepositoryTests` (fast, passing).
17. `FR-FACT-04`: `SqliteFactStore` explicit ORDER BY, `SqliteFactStoreTests.cs` (fast, passing).
18. `FR-FACT-05`: `SqliteCoverageLedger.cs`, `CoverageLedgerTests.cs` (fast, passing).
19. `FR-GEN-07`: `RunPlanBuilderTests` (fast, passing).
20. `FR-GEN-08`: `PipelineRecoveryAndPauseTests.ReRunStep`, Pause/Resume (fast, passing).
21. `FR-QG-05`: `SecretMasker.cs`, BrandLiteral architecture tests, `CentralizedBrandingTests.cs` (fast, passing).
22. `FR-PRG-01`: `PipelineProgressReporterTests`, `ProgressReporterAndLogTests.cs` (fast, passing).
23. `FR-PRG-02`: `ProgressReporterAndLogTests.cs` (fast, passing).
24. `FR-PRG-03`: `ProgressReporterAndLogTests.cs` (fast, passing).
25. `FR-PRG-04`: `ProgressReporterAndLogTests.cs` (fast, passing).
26. `FR-PRG-05`: `ProgressReporterAndLogTests.cs` (fast, passing).
27. `FR-PRG-06`: `PipelineRecoveryAndPauseTests.Pause_StopsAtUnitBoundary` (fast, passing).
28. `FR-SET-04`: `SqlConnectionTester.cs`, `ReadOnlyGatewayAndConnectionTests.cs` (fast, passing).
29. `NFR-PRF-05`: `LiveEndToEndPipeline_Db500Fixture` measured 11.39s (<120s) in `SqlServerLiveIntegrationTests.cs` (Integration, passing).
30. `NFR-REL-01`: `WorkspaceService.SaveProjectAsync` atomic swap, `WorkspaceServiceTests.cs` (fast, passing).
31. `NFR-REL-02`: `PipelineEngineTests.UnitFailureIsolation` (fast, passing).
32. `NFR-REL-03`: `PipelineEngineTests.RepeatedRuns_AreDeterministic`, `CSharpExtractorTests.cs` (fast, passing).
33. `NFR-REL-04`: `SqliteFactStoreTests.ReRunIdempotency`, `DatabaseCatalogExtractorUnitTests.cs` (fast, passing).
34. `NFR-SEC-01`: `SecretMasker.cs`, `CentralizedBrandingTests.cs` (fast, passing).
35. `NFR-LIC-01`: `tools/licence-report.ps1`, `licence-allowlist.json` (verified passing via tool).
36. `AT-01`: `WebFormsMarkupExtractorTests.AT_01_GoldenWebForms_CompleteVerification` (fast, passing).
37. `AT-06`: `BrandLiteral_DoesNotAppearInSourceFiles`, `CloudGuardTests` (Architecture/Fast, passing).
38. `AT-07`: DB (M3), Golden WebForms code/config (M4a), and markup attributes (M4b) masked; `CSharpExtractorTests.cs`, `Db500FixtureConsistencyTests.cs`, `GoldenWebFormsFixtureConsistencyTests.cs`, `SqlServerLiveIntegrationTests.cs` (fast + Integration, passing).
39. `FR-SEC-01`: `SecretMasker.cs`, `CentralizedBrandingTests.cs` (fast, passing).
40. `FR-SEC-04`: `SqlConnectionOptions.cs`, `SqlServerLiveIntegrationTests.cs` (fast + Integration, passing).
41. `FR-FAC-10`: `FactRepositoryTests.PrecedenceResolver_HigherLayerWins` (fast, passing).
42. `FR-COV-01`: `TSqlModuleParser.cs`, `SqliteCoverageLedger.cs`, `DependencyGraphAndCoverageTests.cs`, `CSharpExtractorTests.cs` (fast, passing).
43. `FR-COV-02`: `SqliteCoverageLedger.cs`, `CoverageLedgerTests.cs`, `DependencyGraphAndCoverageTests.cs`, `SqliteFactStoreTests.cs` (fast, passing).
44. `FR-COV-03`: `SqliteCoverageLedger.cs`, `DependencyGraphAndCoverageTests.cs`, `CSharpExtractorTests.cs` (fast, passing).
45. `FR-REC-03`: `MigrationRunner` corruption detection, `PipelineCrashAndDiagnosticsTests.cs` (fast, passing).
46. `AT-20`: Dynamic SQL (M3) + reflection/late-bound (4 patterns) & missing assemblies (M4a); `CSharpExtractorTests.cs`, `Db500FixtureConsistencyTests.cs`, `DependencyGraphAndCoverageTests.cs` (fast, passing).

*Flagged Done Rows*:
- Rows relying on **Integration** tests (not run in fast run, but verified passing in Step 1 full suite): `FR-DB-12`, `FR-DB-13`, `NFR-PRF-05`, `FR-SEC-04`.
- Rows with **partial scope overclaim** in evidence text:
  - `AT-06`: States "Run completes and no external connection is attempted" with evidence `BrandLiteral_DoesNotAppearInSourceFiles, CloudGuardTests`. The test checks branding literals and `DependencyRulesTests.cs` checks for assembly references, but there is no dedicated test class named `CloudGuardTests` (it's tested via `CloudGuard` placeholder and assembly dependency rules).

### 3.3 Acceptance Tests (AT-01..AT-25 Subset in CSV)
- **AT-01**: **Done**. Evidence: `WebFormsMarkupExtractorTests.AT_01_GoldenWebForms_CompleteVerification` (100% oracle match on Golden WebForms fixture across 21 markup pages, 97 controls, 15 events, 8 bindings, 17 links).
- **AT-02**: **Partial**. Fact-level coverage verified (500 tables covered exactly once across 24 subject areas); Gap: Data dictionary document generation and diagram rendering scheduled for M5.
- **AT-03**: **Not started**. Gap: Document export (DOCX/PDF/Markdown) scheduled for M5.
- **AT-04**: **Parked**. Gap: Zero automated check failures on diagram layout parked in M1e (`LAYOUT-DEBT.md`).
- **AT-05**: **Partial**. Engine-level simulated crash points verified (`SimulatedCrashPoints_EngineRecoversAndFinalFactsEqualUninterruptedRun_AT_05`); Gap: Real OS-level process kill (`taskkill /F`) recovery not yet automated.
- **AT-06**: **Done**. Offline local-only execution; assembly scan verifies 0 external HTTP/network references in `src/`.
- **AT-07**: **Done**. Planted fake secrets in DB (`schema.sql`), C# code (`appsettings.json`, WebForms CS), and markup attributes verified masked with `***MASKED***`.
- **AT-18**: **Not started**. Gap: Cloud AI toggle and rejection testing in UI (M6).
- **AT-19**: **Partial**. Verified with SQL Server test principal granted strictly `CONNECT` + `VIEW DEFINITION` (zero read/write roles); source database unchanged; SELECT denied with Error 229. Gap: Formal acceptance sweep on complete pipeline with code + DB combined.
- **AT-20**: **Done**. Dynamic SQL (M3), encrypted procs (M3), reflection patterns (M4a: 4 patterns), and missing assemblies (M4a) tracked in coverage ledger; summary reports partial and never complete.
- **AT-24**: **Not started**. Gap: Document export format verification in M5.
- **AT-25**: **Not started**. Gap: Security and malformed input hardening in M7.

### 3.4 Audit of Partial Rows
1. `FR-INP-01`: Project metadata & workspace folder models exist; Gap: UI project creation dialog (M6).
2. `FR-INP-02`: Workspace root selection logic exists; Gap: UI folder picker and MRU list (M6).
3. `FR-INP-04`: `SqlConnectionTester` and connection options exist; Gap: SQL Server browser discovery and UI dialog (M6).
4. `FR-DB-01`: Table, column, PK/FK, index extraction exists; Gap: ERD visual generation (M5).
5. `FR-DB-02`: Views, procs, funcs, triggers extracted; Gap: Document output rendering (M5).
6. `FR-DB-06`: Subject area clustering and fact generation complete (24 areas, 500 tables); Gap: ERD layout/rendering (M5).
7. `FR-DB-07`: Extended property extraction to facts complete; Gap: Data dictionary document and AI inference labeling (M5).
8. `FR-DB-08`: Read-only catalog extraction verified; Gap: UI switch for optional row counts/sizes (M6).
9. `FR-GEN-01`: L0-L2 pipeline stages complete; Gap: L3 writing (M5) and L4 verification (M5/M7).
10. `FR-GEN-02`: Pipeline wave subset closure exists; Gap: Document catalog selection (M5).
11. `NFR-PRF-02`: DB path verified at 117 MB (<4GB); Gap: 500,000-line solution code extractor memory verification (M4c gate).
12. `NFR-PRF-03`: Progress reporter throttled snapshotting verified; Gap: UI non-blocking thread integration (M6).
13. `AT-02`: Fact-level table clustering complete; Gap: Data dictionary document output (M5).
14. `AT-05`: In-memory and simulated crash-point resume verified; Gap: Process-kill test.
15. `FR-SEC-03`: Least-privilege permissions verified in `docs/DB-PERMISSIONS.md` and integration test; Gap: Full suite verification.
16. `FR-SEC-05`: `SecretMasker` on run log verified; Gap: AI prompts, exports, crash report bundles (M5/M7).
17. `AT-19`: Read-only extraction and SELECT denial verified on DB; Gap: Final multi-source end-to-end acceptance run.

### 3.5 Cross-Check of 15 Randomly Sampled Done Rows vs SRS v2 Text
1. `FR-FAC-10` (Fact Precedence): SRS v2 requires precedence rules for extracted, user, inferred, and approved facts. Test `PrecedenceResolver_HigherLayerWins` proves layer precedence in FactStore. **Matches**.
2. `FR-COD-04` (ASP.NET WebForms): SRS v2 requires parsing aspx, ascx, master, ashx, asmx, control trees, code-behind, events, databinding, links. Test `AT_01_GoldenWebForms_CompleteVerification` tests all of these on 21 markup files. **Matches**.
3. `FR-INP-08` (Read-only Source & DB): SRS v2 specifies platform never writes to source and uses read-only queries. Tested via `FileAccess.Read` in `SourceInventoryScanner` and read-only query gateway validation tests. **Matches**.
4. `FR-FACT-05` (Coverage Ledger): SRS v2 specifies coverage ledger recording entities mentioned in documents. Implementation in `SqliteCoverageLedger` tracks extractor coverage, skipped/unsupported items; document-mention tracking will be populated in M5. **Slight overclaim**: entity analysis tracking is done, document cross-referencing is M5.
5. `FR-FACT-02` (Entity Types): SRS v2 lists entity types. `EntityIdGeneratorTests` and `FactRepositoryTests` verify the entity taxonomy. **Matches**.
6. `FR-FACT-01` (Fact Store Storage): SRS v2 specifies local Fact Store with stable ID, relationships, source location, confidence, hash. Proved by `SqliteFactStoreTests.cs`. **Matches**.
7. `FR-COD-08` (Config Files): SRS v2 specifies config sections and secret masking. Tested in `CSharpExtractorTests.cs` on `web.config` and `appsettings.json`. **Matches**.
8. `FR-COD-03` (C# AST): SRS v2 specifies namespaces, types, members, inheritance, attributes, partial/nested types with line numbers. Tested on 67 files in `CSharpExtractorTests.cs`. **Matches**.
9. `NFR-LIC-01` (Permissive Licences): SRS v2 requires permissive licences and no copyleft. Proved by `licence-report.ps1` and `Directory.Packages.props`. **Matches**.
10. `FR-COD-02` (Project & Solution): SRS v2 requires old/SDK styles, packages, project references, target frameworks. Tested in `CSharpExtractorTests.cs`. **Matches**.
11. `FR-SET-04` (Connection Tests): SRS v2 requires connection tests with clear failure reasons. Proved by `SqlConnectionTester` and `ReadOnlyGatewayAndConnectionTests.cs`. **Matches**.
12. `FR-INP-09` (Default Exclusions): SRS v2 specifies editable exclusions (bin, obj, minified) counted in coverage. Tested in `CSharpExtractorTests.cs`. **Matches**.
13. `FR-COV-03` (Truthful Coverage): SRS v2 mandates never claiming complete when inputs/patterns skipped. Tested in `DependencyGraphAndCoverageTests.cs` and `CSharpExtractorTests.cs`. **Matches**.
14. `AT-06` (No External Connection): SRS v2 mandates no network connections attempted. Architecture tests prove zero network assembly references in `src/`. **Matches**.
15. `FR-DB-13` (Query Time Limit & Cancel): SRS v2 specifies time limits and cancellation. Tested in `ReadOnlyGatewayAndConnectionTests.cs` and `SqlServerLiveIntegrationTests.cs`. **Matches**.

---

## 4 What Is Left

### 4.1 Remaining Milestones
- **M4c** (Rest of M4):
  - Phase 2: MVC/ASP.NET Core & Web Services extractors (Roslyn syntax scanning, route tables, ASMX/WCF/WebAPI interface catalogue, DI registrations, pipeline middleware).
  - Phase 3: SharePoint 2016 solution extractor (package, features, elements.xml, receivers, web parts, jobs, layouts pages) + M4 milestone-end gate (500k-line generated test vs. 4 GB target, full test suite, source hygiene scan).
- **M1e Re-entry** (Diagram Layout): Re-evaluate obstacle-aware routing and rank compaction to unblock parked diagramming requirements (`FR-DGM-01` through `FR-DGM-09`, `AT-04`).
- **M5** (Documents & Export):
  - Document catalog (`FR-GEN-02`), document generation engine (`L3 Writing`), Markdown, DOCX (using chosen library), and PDF generation (using PdfSharp/MigraDoc).
  - Data dictionary (`FR-DB-07`, `AT-02`), interface catalogue document, ERD embedding.
- **M6** (UI Shell):
  - WPF / .NET desktop shell (`src/AppBrief.App`), workspace picker, project settings, database connection dialog with server discovery, live progress bar with ETA window, fact review UI.
- **M7** (Hardening, Installer & Acceptance Sweep):
  - End-to-end installer, crash reporting bundle, security review, full AT-01..AT-25 acceptance sweep.

### 4.2 NotSupportedException Placeholders (File:Line)
- `src/AppBrief.Diagrams/Engine/DiagramLayoutPlaceholder.cs:13`
- `src/AppBrief.Documents/Exporters/DocumentExporterPlaceholder.cs:16`
- `src/AppBrief.Extractors.Code/Analyzers/CodeExtractorPlaceholder.cs:23`
- `src/AppBrief.Extractors.Code/Analyzers/CodeExtractorPlaceholder.cs:29`
- `src/AppBrief.Extractors.Database/Analyzers/DatabaseExtractorPlaceholder.cs:23`
- `src/AppBrief.Extractors.Database/Analyzers/DatabaseExtractorPlaceholder.cs:29`

### 4.3 Stubbed Projects and References
- `AppBrief.Documents`: Only contains `DocumentExporterPlaceholder.cs` throwing `NotSupportedException`. No document generator or exporter implementation yet.
- `AppBrief.App`: Windows desktop application shell project exists with entry point `App.xaml` and `MainWindow.xaml`, but no UI controls or view models connected to the pipeline.
- `AppBrief.Contracts`: Mascot contracts (`IMascotService`, `MascotState`) exist, but implementation is Not started (scheduled for M6/M7).

---

## 5 Issues to Fix

### 5.1 Source Scan Findings
- **TODO / FIXME / HACK**: **0** in `src/`, **0** in `tests/`.
- **#pragma**: **0** in `src/`, **0** in `tests/`.
- **SuppressMessage**: **0** in `src/`, **0** in `tests/`.
- **[Ignore] / [Explicit]**: **0** in `src/`, **0** in `tests/`.
- **Empty / Swallowed Catch**:
  - `src/`: **0**.
  - `tests/`: **32** (all in test teardown or temporary cleanup routines, catching specific `IOException`, `UnauthorizedAccessException`, or `SqlException`).
- **DateTime.Now / UtcNow**:
  - `src/`: **0** (all times injected via `TimeProvider` or explicit parameters).
  - `tests/`: **1** (`CentralizedBrandingTests.cs` checks copyright year).
- **Guid.NewGuid**:
  - `src/`: **1** (`src/AppBrief.Core/Workspace/WorkspaceService.cs:139` generating unique atomic swap filename: `var tempPath = Path.Combine(fullRoot, $"{ProjectFileName}.{Guid.NewGuid():N}.tmp");`).
  - `tests/`: **37** (generating unique workspace and database names for test isolation).
- **Thread.Sleep**: **0** in `src/`, **0** in `tests/`.
- **.Result / .Wait() / .GetAwaiter().GetResult()**:
  - `src/`: **0**.
  - `tests/`: **3** (synchronous test wrappers in `SqliteFactStoreTests.cs:1004` and `SqlServerLiveIntegrationTests.cs:646`).
- **Async Void**: **0** in `src/`, **0** in `tests/`.
- **Static Mutable State**: **0** in `src/`, **0** in `tests/`.
- **Public Async Methods without CancellationToken**: **0** in `src/`.
- **Absolute Paths**:
  - `src/`: **0** literal path constants. (Two regex patterns in `WebFormsMarkupScanner.cs` matched the drive-letter regex false positive due to character classes).
  - `tests/`: **0** hardcoded drive paths (all use `_repoRoot` or `Path.Combine`).
- **Leftover Debug/Temporary Tests or Names**:
  - `src/`: **0** debug tests. `ProgressModels.cs:101` defines `LogLevel.Debug` enum member. `WorkspaceService.cs` uses `tempPath` variable.
  - `tests/`: **0** scratch tests.

### 5.2 Quality-Gate Drift (Since Commit `634235f`)
- `git diff 634235f..HEAD`:
  - `.editorconfig`: Identical (0 changes).
  - `Directory.Build.props`: Identical (0 changes, analyzers intact).
  - `Directory.Packages.props`: Added 3 packages:
    - `Microsoft.Data.SqlClient` (7.1.2) - MIT licence (with SNI exception documented in `docs/licence-review-sni.md`).
    - `Microsoft.SqlServer.TransactSql.ScriptDom` (180.154.0) - MIT licence.
    - `Microsoft.CodeAnalysis.CSharp` (4.12.0) - MIT licence.
  - `tests/AppBrief.Tests.Architecture/DependencyRulesTests.cs`:
    - Updated `PipelineAssembly` reference from placeholder to real `PipelineEngine`.
    - Added `Rule10_SqlClientAndScriptDom_OnlyReferencedByExtractorsDatabase` (enforces strict isolation of database driver).
    - Added `Rule11_Roslyn_OnlyReferencedByExtractorsCode` (enforces strict isolation of Roslyn compiler).
    - **No rule or severity was loosened**.
  - Frozen Migrations: `Migration001` and `Migration002` are **100% byte-identical** to commit `deea39f`.

### 5.3 SecretMasker Patterns & Coverage
- Pattern Definitions:
  1. `JsonSecretRegex`
  2. `KeyValueSecretRegex`
  3. `ConnectionStringPasswordRegex`
  4. `PemPrivateKeyRegex`
  5. `BearerTokenRegex`
  6. `CommonKeyPrefixRegex`
  7. `LabeledSecretRegex`
- Fixture Dependency:
  - Does SecretMasker rely on `FAKE` prefix? **Partially**: `CommonKeyPrefixRegex` includes `fake_key|fake_pwd|fake_cs|fake_core|fake_admin|fake_order`, but also matches real-world patterns like `sk_live|pk_live|tok_live|sec_key|webhook_secret|hmac_signature|salt_value` and generalized patterns for JSON, KeyValue, ConnectionStrings, and PEM keys.
- Test Coverage:
  - `SecretMaskerGeneralTests.cs`: 8 must-mask cases, 8 must-not-mask cases.
  - Planted secrets in `db500` (6 secrets), `golden-webforms` (6 secrets), `golden-mvc-core` (3 secrets), `golden-services` (1 secret), `golden-sharepoint2016` (1 secret) all verified masked.

### 5.4 Fixtures Summary
- `db500`: 500 tables, 60 views, 190 procs/funcs/triggers, 6 planted secrets. Size: ~2.1 MB. Determinism test passing.
- `golden-webforms`: 4 projects, 67 C# files, 21 markup files, 97 controls, 6 planted secrets. Size: 130.4 KB. Determinism test passing.
- `golden-mvc-core`: 3 projects, 11 controllers, 23 actions, 3 planted secrets. Size: 22.5 KB. Determinism test passing.
- `golden-services`: 2 projects, 4 contracts, 14 operations, 5 endpoints, 1 planted secret. Size: 21.3 KB. Determinism test passing.
- `golden-sharepoint2016`: 1 project, 3 features, 2 receivers, 2 custom actions, 1 planted secret. Size: 14.8 KB. Determinism test passing.
- *Known Limits*: Oracles are emitted by the same generators as the fixtures (validates parser consistency and regressions, but does not substitute for testing on third-party real-world repositories).

### 5.5 Test Suite Health & Flakiness
- Slow Tests: 3 tests (`[Category("Slow")]`).
- Integration Tests: 4 tests (`[Category("Integration")]`).
- Inconclusive Tests: 0.
- Flakiness Evaluation: Fast suite run 3 times consecutively:
  - Run 1: 187 passed (0 failed).
  - Run 2: 187 passed (0 failed).
  - Run 3: 187 passed (0 failed).
  - Flakiness: **0% (rock solid)**.
- Working tree remains clean after normal test runs.

### 5.6 Pipeline Crash Recovery (AT-05)
- **Verified**: Simulated engine-level crash points (after stage completion, before commit, mid-unit) in `PipelineCrashAndDiagnosticsTests.cs`. Resuming skips completed units, yields identical facts, and produces no duplicates.
- **Not Verified**: Real out-of-process process kill (`taskkill /F /PID`) during live execution.

### 5.7 Security & Offline Architecture
- Network API References in `src/`: **0** (no `HttpClient`, `WebRequest`, `Socket`, or `System.Net` usage in any production project).
- CloudGuard: `CloudGuard.cs` strictly returns `ProcessingMode.OfflineLocal` and `IsCloudAllowed => false`.
- Database Access: Strictly uses `ReadOnlyQueryGateway` validating queries against an AST allowlist; SQL Server test user granted only `CONNECT` + `VIEW DEFINITION`; `SELECT` on user tables explicitly verified denied with SQL error 229.

### 5.8 Documentation Accuracy
- `docs/progress/PROGRESS.md`: Stops at M4b. Does not yet record M4c Phase 1 (fixtures and determinism tests).
- `docs/progress/LAYOUT-DEBT.md`: Accurately reflects parked state of diagram layout engine.
- DOCX library decision: Section 18.9 still lists DOCX library choice as an open decision, while PDF generation decision (PdfSharp/MigraDoc) was resolved.

### 5.9 Performance Numbers on Record
- Live DB extraction (500 tables): **11.39 seconds** (target: < 120s; `NFR-PRF-05` Done).
- Live DB peak memory: **117.22 MB** (target: < 4 GB; `NFR-PRF-02` Partial).
- Release build time: **36.98 seconds**.
- Full test suite execution: **~35 seconds**.
- *Not measured yet*: 500,000-line solution code extraction wall time and memory (`NFR-PRF-01/02`); diagram layout performance at scale (`NFR-PRF-06`); document generation throughput.

### 5.10 Repository Hygiene
- Total directory footprint: **1,135 MB** (driven by temporary build outputs in `bin/` and `obj/`).
- Git repository size (`.git`): **15.88 MB**.
- Tracked files in `bin/` or `obj/`: **0** (cleanly ignored).
- Untracked files: **0**.
- Tracked large files (> 1 MB):
  - `docs/AppBrief_Software_Requirements_Specification_v2.docx`: 5.32 MB.
  - `tests/fixtures/db500/expected-facts.json`: 2.07 MB.

---

## 6 Risks and Decisions

### 6.1 Open Product-Owner Decisions (SRS v2 Section 18.9)
1. **DOCX Library Selection**:
   - Status: Open.
   - Required for: **Milestone M5**.
   - Options: `DocumentFormat.OpenXml` (MIT, low-level, requires custom table/paragraph builders) vs. commercial library (requires licence review/purchase).
2. **SQL Server Version & Authentication Scope**:
   - Status: Open. Assumed baseline is SQL Server 2016–2025; 2012/2014 best effort.
   - Required for: **Milestone M3** (currently functioning) / **Milestone M7**.
3. **Reference Hardware for Benchmarks**:
   - Status: Open.
   - Required for: **Milestone M7 / NFR-VAL-01**.
4. **Scale Assumptions (500k LOC / 500 Tables)**:
   - Status: Confirmed as benchmark targets, not hard upper bounds.
   - Required for: **Milestone M4c Gate / NFR-PRF-01/02**.
5. **Legacy & Unstructured Input Format Policy (.drawio, .doc, .vsd)**:
   - Status: Open.
   - Required for: **Milestone M5 / Phase 2**.
6. **Mascot Assets & Integration**:
   - Status: Open. Mascot service contract exists in Contracts, but assets are not provided.
   - Required for: **Milestone M6**.

---

## 7 Ranked Action List

| Rank | Severity | Issue | Evidence | Suggested Fix | Size | Before M5? |
|---|---|---|---|---|---|---|
| **1** | **Blocker** | DOCX Library Unselected | SRS v2 Sec 18.9; `AppBrief.Documents` is a placeholder throwing `NotSupportedException`. | Select `DocumentFormat.OpenXml` (permissive MIT) and implement base document builder. | M | **Yes** |
| **2** | **High** | M4c Extractor Implementation (Phase 2 & 3) | M4c Phase 1 fixtures committed (`382f6b4`), but MVC/Core, Web Services, and SharePoint scanners not yet implemented. | Implement `MvcCoreExtractorScanner`, `WebServicesScanner`, and `SharePointManifestScanner`. | L | **Yes** |
| **3** | **High** | 500k-LOC Scale & Memory Benchmark (`NFR-PRF-01/02`) | Memory target < 4 GB verified for DB (117 MB), but unverified for large C# code solutions. | Create synthetic 500k-LOC benchmark test in `AppBrief.Tests.Golden` measuring streamed memory. | M | **Yes** |
| **4** | **Medium** | AT-05 Process-Kill Recovery Test | `SimulatedCrashPoints` tests engine recovery, but no test executes a real OS process termination (`taskkill`). | Add an integration test launching a subprocess pipeline run and executing process termination. | M | No |
| **5** | **Medium** | SecretMasker Dependency on Synthetic Prefix | `CommonKeyPrefixRegex` contains `fake_key|fake_pwd...`. | Retain synthetic tokens for test fixtures, but add entropy-based fallback heuristic for raw hex/base64 tokens. | S | No |
| **6** | **Medium** | Documentation Gap in `PROGRESS.md` | `PROGRESS.md` stops at M4b, missing M4c Phase 1 record. | Update `PROGRESS.md` with M4c Phase 1 fixture numbers and consistency tests. | S | **Yes** |
| **7** | **Medium** | Traceability Overclaim on `AT-06` | CSV lists `CloudGuardTests` as evidence, but test is named `Rule10/Rule11` in `DependencyRulesTests.cs`. | Update evidence in `p1-traceability.csv` to cite `DependencyRulesTests.cs` and `CentralizedBrandingTests.cs`. | S | **Yes** |
| **8** | **Medium** | Test Teardown Catch Blocks | 32 empty catch blocks in test cleanup routines. | Replace empty catch blocks with logging or ensure specific expected exceptions (`IOException`) are documented. | S | No |
| **9** | **Low** | `Guid.NewGuid` in Core Workspace Service | `src/AppBrief.Core/Workspace/WorkspaceService.cs:139` uses `Guid.NewGuid()` for temp file name. | Acceptable for atomic swap uniqueness, or inject via deterministic ID generator. | S | No |
| **10** | **Low** | Diagram Layout Engine Parked (`M1e`) | 9 diagram requirements (`FR-DGM-01..09`, `AT-04`) parked in `LAYOUT-DEBT.md`. | Revisit router and rank compaction after document export is complete. | L | No |
| **11** | **Low** | Mascot Contracts Unimplemented | `IMascotService` exists in `AppBrief.Contracts` with no implementation. | Implement desktop shell mascot service in M6. | M | No |
| **12** | **Low** | UI Shell Project Unwired | `AppBrief.App` contains empty WPF template. | Wire up ViewModel and pipeline launcher in M6. | L | No |

### Recommended Order of Work
1. **Complete M4c Phase 2**: Implement MVC/Core and Web Services extractors; verify oracle match on `golden-mvc-core` and `golden-services`.
2. **Complete M4c Phase 3**: Implement SharePoint 2016 manifest/receiver scanner; run M4 milestone-end gate (500k-LOC scale test, full test suite, source hygiene scan).
3. **Resolve DOCX Library Decision**: Select `DocumentFormat.OpenXml` to unblock Milestone M5.
4. **Execute Milestone M5**: Implement L3 Document Exporters (Markdown, DOCX, PDF) and Data Dictionary / Interface Catalogue documents.
5. **Re-enter Diagram Engine (M1e-R)**: Address layout debt to embed visual ERD and dependency diagrams into M5 documents.
6. **Execute Milestone M6**: Build UI desktop shell, connection dialogs, and progress views.
7. **Execute Milestone M7**: Final hardening, installer, and full AT-01..AT-25 acceptance sweep.

---

## 8 What I Could Not Verify
1. **Real Out-of-Process Crash Recovery (`taskkill /F`)**: Simulated in-engine crash recovery is verified, but killing an active operating system process mid-write was not tested.
2. **500,000-Line C# Solution Peak Memory (`NFR-PRF-01/02`)**: The database path was verified at 117.22 MB working set on 500 tables, but full 500k-line code extraction memory has not yet been executed.
3. **Third-Party Real-World Repository Accuracy**: Fixture oracles verify deterministic consistency against generated models, but real-world legacy codebases may present syntax/markup anomalies not captured in synthetic fixtures.
