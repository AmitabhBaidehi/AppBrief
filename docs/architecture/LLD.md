# AppBrief — Low-Level Design (LLD), page by page

| Document property | Value |
| :--- | :--- |
| Product | AppBrief |
| Document | LLD |
| Revision | 1.0 |
| Status | Ready for product owner review (describes the code as it exists today) |
| Companion | [`HLD-SAD.md`](HLD-SAD.md) |
| Evidence base | source files cited inline as `path` |

This is the working document. It answers three questions for every part of the system: **what is it**, **where
does it live**, **what does it talk to**. Section 12 covers the application **page by page**; section 13 walks a
single run from button press to files on disk.

---

## 1. How to use this document

- Looking for a file? §2 is the source map.
- Looking for a type or contract? §3.
- Changing persistence? §6.
- Changing run behaviour? §7.
- Changing a screen? §12 (one subsection per page).
- Adding a document, diagram or page? §17 has recipes.
- Wondering what a code can fail with? §15.

---

## 2. Source map

```
src/
├─ AppBrief.Contracts/            pure records, enums, interfaces (0 refs)
│   ├─ Ai/            provider + prompt contracts
│   ├─ Analysis/      analysis DTOs (drift, comparison)
│   ├─ Configuration/ project settings DTOs
│   ├─ Coverage/      CoverageEntry, CoverageSummary, CoverageItemStatus
│   ├─ Diagrams/      DiagramGraph, DiagramNode/Edge, DiagramImageArtifact
│   ├─ Documents/     DeliverableCatalog, DocumentArtifact, DocumentOutputIndex
│   ├─ Extensions/    IAnalyzerExtension
│   ├─ Facts/         EntityType, Fact, EntityId, FactLayer, EntityIdGenerator
│   ├─ Generation/    ProviderProfile, ProcessingPolicy, ProcessingMode
│   ├─ Mascot/        IMascotService, MascotState
│   ├─ Pipeline/      PlanModels, ExecutionModels, ProgressModels, IRunStateStore
│   ├─ Security/      ISecretMasker, ISecureSecretStore, ICloudGuard
│   ├─ Serialization/ shared JSON options
│   └─ Workspace/     WorkspaceLayout, project file contracts
├─ AppBrief.Core/
│   ├─ Analysis/      RunComparisonService
│   ├─ Contracts/     shared internal contracts
│   ├─ Extensions/    AnalyzerExtensionHost
│   ├─ Identity/      ProductIdentity (only place the brand literal may appear)
│   ├─ Providers/     AiProviderRouter, OllamaProvider, OpenAiCompatibleProvider,
│   │                 ProviderAccessGate, ProviderFailoverPlan, ProviderPreflightChecker,
│   │                 ModelCatalogRules, ProviderSchemaValidation, MockProvider
│   ├─ Review/        HumanCorrectionService
│   ├─ Security/      SecretMasker, PromptSafetyFencing
│   └─ Workspace/     WorkspaceService
├─ AppBrief.Security/
│   ├─ Credentials/   DpapiSecureSecretStore
│   └─ Guards/        CloudGuard
├─ AppBrief.FactStore/
│   ├─ Migrations/    SchemaMigrations (001..003), MigrationRunner
│   └─ Storage/       SqliteFactStore, SqliteCoverageLedger, SqliteEntityCoverageLedger,
│                     SqliteRunStateStore
├─ AppBrief.Pipeline/
│   ├─ Diagnostics/   PipelineDiagnosticClassifier
│   ├─ Engine/        PipelineEngine, PipelinePauseTokenSource, stage/port interfaces
│   ├─ Planning/      RunPlanBuilder
│   └─ Progress/      PipelineProgressReporter, RunLogger
├─ AppBrief.Extractors.Code/
│   ├─ Analyzers/     L2CodePatternsExtractor, SemanticCallGraphResolver, MvcCoreExtractor,
│   │                 SharePointExtractor, WebServicesExtractor, JsTsExtractor
│   ├─ Models/        CodeExtractorOptions, intermediate scan models
│   ├─ Parsing/       CSharpSyntaxExtractor, VbNetSyntaxExtractor, WebFormsMarkupScanner
│   ├─ Scanning/      SourceInventoryScanner, CodeInventoryService
│   └─ Stage/         CodeInventoryStage, CSharpExtractorStage, WebFormsMarkupStage,
│                     MvcCoreExtractorStage, SharePointExtractorStage, WebServicesExtractorStage
├─ AppBrief.Extractors.Database/
│   ├─ Analyzers/     ColumnLineageExtractor
│   ├─ Catalog/       SqlServerCatalogDataSource, catalog row models
│   ├─ Connection/    SqlConnectionOptions, SqlConnectionTester, SqlErrorClassifier
│   ├─ Parsing/       TSqlModuleParser, OfflineSqlSchemaParser
│   ├─ Queries/       ReadOnlyQueryGateway, RegisteredSqlStatements
│   ├─ Stage/         DatabaseCatalogExtractorStage, DatabaseModuleParsingStage,
│   │                 DatabaseSubjectAreaStage
│   └─ SubjectAreas/  SubjectAreaClusterer
├─ AppBrief.Diagrams/
│   ├─ Checking/      DiagramChecker
│   ├─ Engine/        LayoutOrchestrator, MsaglLayoutEngine, LayeredLayoutEngine, PagePlanner
│   ├─ Formatting/    label wrapping, edge label policy
│   ├─ Layout/        BandLayoutPhase, layering, barycenter ordering
│   ├─ Measurement/   SkiaSharp text measurement
│   ├─ Rendering/     SvgRenderer, PngRenderer, DrawIoExporter
│   ├─ Routing/       ObstacleAwareRouter, port assignment, track nudging
│   ├─ Scene/         SceneGraph/SceneNode/SceneEdge
│   └─ Styling/       themes, fonts (Inter, Source Serif 4)
├─ AppBrief.Documents/
│   ├─ Catalog/       DocumentGeneratorRegistry, RecoveryDeliverableMapping
│   ├─ Context/       ContextPackBuilder, ChunkedContextSummarizer, FactReadFilter
│   ├─ Coverage/      DocumentMentionRecorder
│   ├─ Diagrams/      RecoveryDiagramBuilder, Phase2DiagramBuilder, Phase3DiagramBuilder,
│   │                 MermaidDiagramExporter, DriftAnalyzer
│   ├─ Exporters/     StandardDocumentExporter, ExcelWorkbookExporter, ZipPackExporter
│   ├─ Generators/    13 deterministic generators (see §11.2)
│   ├─ Ingestion/     SuppliedDocumentParser, SuppliedMediaIngestionService, review gate
│   ├─ Model/         Document, DocumentSection, DocumentElement, DocumentMetadata
│   ├─ Naming/        DocumentFileNaming
│   ├─ Preview/       PreviewBlock projection for the Documents screen
│   ├─ Stages/        DocumentWritingStage, ExporterDocumentProducer,
│   │                 ProjectOverviewDocumentProducer, MultiSectionAiDocumentProducer,
│   │                 HldBlueprint(Builder), HldDeterministicSectionsBuilder,
│   │                 SectionPlan/RecoveryAiDocumentPlans, DeterministicSectionRenderer,
│   │                 DiagramWritingStage, SuppliedDocumentParsingStage, FactReadFilter
│   ├─ Traceability/  TraceabilityMatrixBuilder
│   ├─ Validation/    CitationValidator, DocumentQualityGateEvaluator, HldRiskCatalogue,
│   │                 SectionRelevanceGate, DocxValidator, DeterministicRiskSecurityRules
│   └─ Writers/       DocxDocumentWriter, PdfDocumentWriter, MarkdownDocumentWriter
├─ AppBrief.App/                  (net10.0-windows)
│   ├─ App.xaml(.cs)              startup, DI build, single instance
│   ├─ MainWindow.xaml(.cs)       shell chrome: top bar, sidebar, page host, Scout dock
│   ├─ Brand/                     mascot view + identity-driven brand strings
│   ├─ Controls/                  InputHint, LayoutConverters
│   ├─ Run/                       PipelineRunHost, RunModels (RunRequest, states, IRunHost)
│   ├─ Services/                  CompositionRoot, DocumentExportService, DiagramArtifactService,
│   │                             DocumentWorkspaceTools, ModelCatalogStore, ModelHealthStore,
│   │                             UserProviderProfilesStore, WindowsNotificationService
│   ├─ Themes/                    design tokens, brushes, control styles
│   ├─ ViewModels/                MainShell, Inputs, AnalysisPlan, LiveRun, Documents, Settings
│   └─ Views/                     InputsView, AnalysisPlanView, LiveRunView, DocumentsView,
│                                 SettingsView, MascotCharacterView (+ code-behind)
tests/
├─ AppBrief.Tests.Architecture/   12 dependency/branding rules
├─ AppBrief.Tests.Unit/           contracts, fact store, pipeline, extractors, documents, providers
├─ AppBrief.Tests.Golden/         layout spikes, SVG audit, determinism
├─ AppBrief.Tests.App/            view models, composition root, end-to-end app slices, snapshots
└─ fixtures/                      golden-webforms, golden-mvc-core, golden-services,
                                  golden-sharepoint2016, db500
tools/                            licence/publish/verification scripts, fixture generators
```

---

## 3. Contracts layer (`AppBrief.Contracts`)

### 3.1 Facts

| Type | Shape | Notes |
| :--- | :--- | :--- |
| `EntityType` | 22 values: Project, Module, Type, Member, Page, Control, Route, ServiceOperation, ConfigurationSetting, Table, Column, View, Procedure, Document, Requirement, TestCase, Feature, Rule, Role, Integration, Diagram, UnresolvedReference | The vocabulary of the whole product |
| `EntityId` | value object wrapping a string | Format `{TYPE}_{sha256Hex[..24]}` |
| `EntityIdGenerator` | `Compute(entityType, naturalKey)` | Canonicalises type to upper-invariant, trims key, hashes `TYPE:key` — stable across runs/insertion order |
| `FactLayer` | `None=0, AiInference=1, Extracted=2, UserCorrection=3, HumanApproved=4` | Precedence ordering |
| `ConfidenceLabel` | `Confirmed, Inferred, NeedsReview` | Shown as chips in the UI and in documents |
| `Fact` | entity + provenance + payload | One row per fact in the store |
| `Relationship` | source id, target id, type, optional metadata | Directed graph edge |
| `EntityRecord` / `ProvenanceRecord` | persistence projections | `FactModels.cs` |

### 3.2 Pipeline

| Type | Purpose |
| :--- | :--- |
| `RunId`, `StepId`, `StageId` | Strong value types (no bare strings in plans) |
| `PlanStep` | id, stage id, `PipelineLayer`, dependency set |
| `RunPlan` | run id + ordered steps + waves |
| `StepStatus` | `Queued, Running, Done, Warning, Failed, Skipped, Cancelled` |
| `WorkStatus` | stage-level result |
| `IPipelineStage` | `Name`, `Layer`, `ExecuteAsync(progress, ct)` |
| `IWorkUnitStage` | stage that fans out into keyed units |
| `IRunProgressReporter` | snapshots, artifact-ready events |
| `IRunStateStore` | run/step/unit persistence for resume |
| `PipelinePauseTokenSource` | cooperative pause at unit boundaries |

### 3.3 Documents, diagrams, coverage

| Type | Purpose |
| :--- | :--- |
| `DocumentCatalogEntry` | id, title, content, built-from, method, phase, dependencies |
| `DiagramCatalogEntry` | id, name, shows, built-from, phase |
| `DeliverablePack` | id, name, document ids, overview |
| `DocumentArtifact` | document number, title, file paths, ready timestamp |
| `DocumentOutputIndexEntry` | number, title, relative paths, timestamp, `Generated`/`Skipped` + reason |
| `DiagramGraph` / `DiagramImageArtifact` | graph in, SVG + PNG + optional `.drawio` out |
| `CoverageEntry` / `CoverageSummary` | analysed / skipped / failed / unsupported / unresolved |

---

## 4. Core layer

### 4.1 `WorkspaceService`

Opens, creates and validates a project folder. Constants: `appbrief.json`, `facts.db`, `inputs/`, `cache/`,
`outputs/`, `logs/`. Writes the project file atomically (temp file + flush + swap) and refuses a project file
whose format version is newer than the running build, with an actionable message.

### 4.2 `SecretMasker`

Deterministic masking of passwords, tokens, API keys and connection strings. Applied on fact write paths and on
log/HTTP diagnostic paths. Contract: `***MASKED***`. It is deliberately conservative — credential- and
authorization-named config keys are treated as likely secrets at ingestion, because a false mask is cheap and a
leak is not.

### 4.3 AI providers

| Type | Responsibility |
| :--- | :--- |
| `ProviderProfile` | id, kind (`ollama`, `openai-compatible`, `mock`), endpoint, model, `IsCloud`, `Enabled`, API-key env var name |
| `ProviderAccessGate` | Creates a provider only if policy allows (cloud needs consent + key) |
| `AiProviderRouter` | Ordered failover, health/cooldown, `Retry-After` pacing, JSON validation + one repair, truncation short-cooldown, task routes, status callback |
| `OllamaProvider` | Local model, clamped `num_ctx`, truncation detection via `done_reason` |
| `OpenAiCompatibleProvider` | Cloud/OpenAI-compatible, reads `content` then `reasoning_content` |
| `ProviderFailoverPlan` | Deterministic alternative ordering across built-in + user profiles |
| `ProviderPreflightChecker` | Cheap capability check before a long run |
| `ModelCatalogRules` | Normalises model ids per provider |

**Fallback behaviour that must not regress:** if two consecutive sections fail, or the router reports zero
successes and three failures, the producer stops calling the network and renders the remaining sections
deterministically. A run must never hang on an AI provider.

### 4.4 Review and extensions

- `HumanCorrectionService` — applies a user correction as `UserCorrection` layer (outranks extraction).
- `AnalyzerExtensionHost` — loads `IAnalyzerExtension` implementations, enforces `MinHostVersion <= HostVersion`,
  isolates failures per extension, and merges returned facts after the run.

---

## 5. Security layer

- `DpapiSecureSecretStore` — per-user DPAPI encryption, keyed `ai/{profileId}`; used by the Settings page.
- `CloudGuard` — the enforced decision point for any cloud egress; cloud is off unless the project policy says
  otherwise *and* consent was recorded.

---

## 6. Fact Store (`AppBrief.FactStore`)

### 6.1 Schema evolution

`MigrationRunner` applies forward-only, transactional migrations and verifies integrity (`PRAGMA integrity_check`)
first. Migrations are frozen once shipped and byte-compared in tests.

| Version | Content |
| :--- | :--- |
| 001 | `entities`, `relationships`, `provenances`, `schema_version` |
| 002 | provenance uniqueness per `(entity, layer, method, location)`; relationship provenance columns |
| 003 | `runs`, `run_steps`, `run_units` for checkpoint/resume |

### 6.2 Write path

`SaveFactAsync` / `SaveBatchAsync` are atomic. Every write passes through `SecretMasker`. Repeated runs are
idempotent: the same entity id upserts, and duplicates collapse instead of accumulating (dedupe key excludes the
run version so re-runs match).

### 6.3 Read path and winner selection

Reads always carry an explicit `ORDER BY` on deterministic keys — there is no free-text search in the store.
When an entity has several provenances, the winner is chosen by:

```
ORDER BY layer DESC, confidence ASC,
         IFNULL(file_path,'') ASC, IFNULL(line_number,-1) ASC,
         IFNULL(database_object,'') ASC, IFNULL(document_location,'') ASC,
         extraction_method ASC
```

This makes the winner independent of insertion order — a property that is directly tested.

### 6.4 Coverage and mentions

`SqliteCoverageLedger` records each item's status and reason; `GetSummaryAsync` produces the `CoverageSummary`
shown to the user. `SqliteEntityCoverageLedger` records which document section mentions which entity, which
powers "is this entity actually documented?" questions.

### 6.5 Run state

`SqliteRunStateStore` persists runs, steps and units; it serialises access with a `SemaphoreSlim` (a prior
`NullReferenceException` on dispose came from unguarded concurrent access) and uses `Pooling=False` on its
persistent connection. A `.run.lock` in the workspace prevents two active runs on the same workspace.

---

## 7. Pipeline (`AppBrief.Pipeline`)

### 7.1 `RunPlanBuilder`

- deterministic topological sort, ordinal `StepId` tie-break;
- cycle detection returning the exact path (`step.1 -> step.2 -> step.1`);
- validation: duplicate ids, missing dependencies;
- subset selection with transitive dependency closure, marking dependency-only steps;
- wave decomposition for parallel execution.

### 7.2 `PipelineEngine`

Public surface: `ExecuteAsync(plan, reporter, pauseToken, ct)`, `ResumeAsync(runId, …)`,
`ReRunStepAsync(stepId, …)`, `RecoverInterruptedRunsAsync()`.

Execution rules:

1. A step whose dependency failed is `Skipped` with reason `dependency X failed`; a dependency that finished as
   `Warning` does **not** block dependents.
2. `IWorkUnitStage` units run with bounded concurrency (`SemaphoreSlim`, `MaxDegreeOfParallelism`); a recoverable
   unit failure marks the unit failed and the stage `Warning`.
3. The pause token is checked **at unit boundaries only** — never mid-write.
4. Statuses and unit results are persisted before the next wave, so a crash loses at most the in-flight unit.
5. Cancellation keeps completed work; `ReRunStepAsync` invalidates downstream dependents that consumed the
   changed step's output.
6. `PipelineDiagnosticClassifier` maps disk-full, corrupt state, store-busy and cancellation to plain-language
   causes with a next action.

### 7.3 Progress and logging

`PipelineProgressReporter` coalesces snapshots to roughly 100 ms to keep the UI responsive and computes ETA from a
sliding window of throughput (not a flat average). `RunLogger` writes masked, append-only JSONL with severity and
stage, can be filtered and exported as plain text.

---

## 8. Code extractors (`AppBrief.Extractors.Code`)

| Component | Does | Key rules |
| :--- | :--- | :--- |
| `SourceInventoryScanner` | Walks the source root once: projects, files, extensions, LOC, packages, target frameworks | Excluded dirs `bin`, `obj`, `PackageTmp`, `.git`, `packages`, `node_modules`, `.vs`; deterministic ordering; never writes |
| `CodeInventoryStage` | Persists inventory facts (Project, Module, ConfigurationSetting) | L0 |
| `CSharpSyntaxExtractor` | Roslyn **syntax** extraction of types, members, attributes, rules, call sites | No `MSBuildWorkspace`; a custom `CSharpCompilation` is used where semantic info is required |
| `SemanticCallGraphResolver` | Builds `calls` relationships and entry-point reachability | Unresolvable targets become `UnresolvedReference`, never silent drops |
| `VbNetSyntaxExtractor` | VB.NET equivalent | Same fact vocabulary |
| `WebFormsMarkupScanner` + `WebFormsMarkupStage` | `.aspx/.ascx/.master/.ashx/.asax`, controls, event handlers, sitemap | Activated by file detection |
| `MvcCoreExtractor` + stage | Controllers, actions, routes, views (`.cshtml/.razor`, `Microsoft.AspNetCore`, `System.Web.Mvc`) | Route facts feed the screen-navigation diagram |
| `SharePointExtractor` + stage | `.package/.feature/.webpart`, `Feature.xml`, `Elements.xml`, `Microsoft.SharePoint` | Permission levels for document 5 |
| `WebServicesExtractor` + stage | `.asmx`, `.svc`, `[ServiceContract]`, `[WebService]`, `[ApiController]`, `<system.serviceModel>` | SOAP label only when binding evidence exists |
| `JsTsExtractor` | JavaScript/TypeScript call and route hints | Secondary evidence, marked `Inferred` |
| `L2CodePatternsExtractor` | Layer classification, features, rules, CRUD hints, presentation-SQL detection | Drops bare-variable `FileSystem` targets at scan time; `bin`/`obj` filtered |

**Extractor contract:** every extractor reads, never executes; emits facts with `file:line`; records coverage
entries for files it could not fully parse; and is safe to run twice (idempotent ids).

---

## 9. Database extractors (`AppBrief.Extractors.Database`)

### 9.1 Connection

`SqlConnectionOptions` (server, database, auth mode, optional user/password, `TrustServerCertificate`),
`SqlConnectionTester` (opens, reads version, classifies failure), `SqlErrorClassifier` (login failed, database
missing, TLS/certificate, timeout, permission denied → actionable text).

### 9.2 Read-only gateway

`ReadOnlyQueryGateway` is the only path to SQL. It validates a statement against mutation keywords and rejects
it before execution. `RegisteredSqlStatements` holds the 12 constant catalog queries, written against 2014-safe
`sys.*` views. The minimum-permission set (`CONNECT`, `VIEW DEFINITION`, `VIEW DATABASE PERFORMANCE STATE`) is
documented in `docs/DB-PERMISSIONS.md`.

### 9.3 Extraction stages

| Stage | Produces |
| :--- | :--- |
| `DatabaseCatalogExtractorStage` | Tables, columns, views, procedures/functions/triggers, roles, permissions, relationships; masks secrets in definitions/defaults/descriptions; flags `WITH ENCRYPTION` objects `NeedsReview` |
| `DatabaseModuleParsingStage` | ScriptDom parse of module bodies: reads/writes per object, dynamic SQL detection, cross-database/linked-server detection, complexity signals |
| `DatabaseSubjectAreaStage` | `SubjectAreaClusterer` groups tables into business domains for subject-area ERDs |

`OfflineSqlSchemaParser` accepts a `.sql` script or `.dacpac` so database documentation can be produced with no
live server.

---

## 10. Diagram engine (`AppBrief.Diagrams`)

1. **Build** — a builder queries the store and returns a `DiagramGraph` (nodes, edges, groups, legend).
2. **Layout** — `LayoutOrchestrator` chooses `MsaglLayoutEngine` (placement) with `LayeredLayoutEngine` as the
   in-house fallback; `BandLayoutPhase` handles containers/bands.
3. **Route** — `ObstacleAwareRouter` produces pure 90° orthogonal routes, assigns distinct ports on hub sides
   (minimum spacing, overflow to adjacent sides), nudges overlapping tracks apart (6 px, never below 4 px), and
   rejects nudging that increases crossings or bends ("crossing guard").
4. **Plan the page** — `PagePlanner` targets A4 landscape (257 mm) or WIDE (380 mm); if the effective font would
   fall below the floor, the diagram is marked `NeedsSplit` and the producer renders `(1/N)` parts instead of
   shrinking text.
5. **Check** — `DiagramChecker` validates orthogonality, node penetration, group-title penetration, label
   collisions (own label / other label / node text / group title / legend), detour ratio, self-loop bounds, and
   font size.
6. **Render** — `SvgRenderer` (deterministic XML, `data-role` attributes used by the audit tool), `PngRenderer`
   (SkiaSharp), `DrawIoExporter` (editable output).

Goldens live in `tests/AppBrief.Tests.Golden/Diagrams/reference`, with an independent SVG audit runner that
mirrors the product checker so a checker bug cannot hide a layout bug.

---

## 11. Document engine (`AppBrief.Documents`)

### 11.1 Model and writers

`Document` = metadata + ordered `DocumentSection`s; each section holds `DocumentElement`s (heading, paragraph,
table, image, caption, code block, mermaid block). Writers consume that model:

| Writer | Notable behaviour |
| :--- | :--- |
| `DocxDocumentWriter` | Fixed table layout with explicit DXA widths, 120-char cell truncation, document control page (reviewer, approver, classification, distribution, revision history, provenance legend `CONFIRMED / EvidenceBased / Unknown / INFERRED`), `w:updateFields` so Word refreshes the TOC, landscape section breaks for tables wider than 4 columns, diagram fit clamped to the printable box |
| `PdfDocumentWriter` | Portrait 6.45 in / landscape 9.40 in content widths, proportional columns, landscape routing above 4 columns, soft-wrap opportunities for long identifiers |
| `MarkdownDocumentWriter` | Tables capped at 4 columns and 300 chars per row; never emits base64 images — Mermaid fences instead |

`DocumentPageBudgets` centralises these numbers so a budget change is a one-line, test-visible change.

### 11.2 Deterministic generators

`InventoryAndTechnologyStackGenerator`, `DatabaseDocumentationGenerator`, `CodeStructureGenerator`,
`InterfacesAndIntegrationsGenerator`, `RolesAndSecurityGenerator`, `FeatureCatalogGenerator`,
`BusinessRulesCatalogGenerator`, `DataFlowAndCrudGenerator`, `BusinessProcessFlowsGenerator`,
`TestDocumentationGenerator`, `TraceabilityMatrixDocumentGenerator`, `GapsAndRisksGenerator` — resolved through
`DocumentGeneratorRegistry`, which also maps a document number to its input requirement (`SourceCode`,
`Database`, or none).

### 11.3 AI document production (`MultiSectionAiDocumentProducer`)

Document 11 is a special case: it routes to `HldBlueprintBuilder` (the curated 15 sections with 25-row table
caps, overflow CSV/JSON, and diagrams only where they help). Documents 10 and 12 use their section plans
directly, with `deterministicSections: true` for 11 and 12 so a section can be a table with no AI call at all.

Per section the producer: builds a bounded bundle → renders (AI or deterministic) → validates citations →
caches → publishes progress. Failure of one section never fails the document; the section degrades to
deterministic fact rendering and the fallback is recorded.

Atomicity: files are written to `.tmp` and moved into place, so a cancelled run never leaves a half-written
document. Each document also writes `DOC-XX-quality.json` (`DocumentQualityGateEvaluator`: unsupported claims,
missing information, completeness score, cross-document consistency).

### 11.4 Supplied inputs

`SuppliedDocumentParser` reads `.md`, `.txt`, `.docx`, `.xlsx`, `.pptx`, `.pdf` (text via PdfSharp
`ContentReader`), `.vsdx` and `.drawio` into `Document` facts. `SuppliedMediaIngestionService` handles images via
`IOcrEngine` (Windows OCR) and `IVisionDiagramExtractor`; everything lands in `media-review-queue.jsonl` as
`NeedsReview` until a human confirms it.

### 11.5 Exporters

`StandardDocumentExporter` (single document, DOCX/PDF/MD), `ExcelWorkbookExporter` (traceability matrix and
catalog), `ZipPackExporter` (the 6 packs: Overview, Foundation, Data, Requirements, Architecture and Design,
Quality and Traceability).

---

## 12. Desktop application — page by page

### 12.0 Shell (all pages)

**Files:** `MainWindow.xaml`, `MainWindow.xaml.cs`, `MainShellViewModel.cs`, `Services/CompositionRoot.cs`.

```
+---------------------------------------------------------------------------------------------+
| top bar:  [App name]  [Projects / <project>]   [Processing] [Model] [Run mode]   (Status v) |
+---------------+-----------------------------------------------------------------------------+
| 1 Inputs      |  Page title            [Read-only safe]        [Export All (.zip / .md)]     |
| 2 Analysis    |  Subtitle                                                                   |
| 3 Live run    |  Breadcrumb                                                                 |
| 4 Documents   |  +-----------------------------------------------------------------------+  |
| 5 Settings    |  |  CurrentContent (the active page's UserControl)                       |  |
|               |  +-----------------------------------------------------------------------+  |
|               |  Bottom bar (Inputs only): [Readiness text]  [Continue to analysis plan →]|
+---------------+-----------------------------------------------------------------------------+
|  Scout dock (bottom-right, expandable popover with tip + one primary action)                 |
+---------------------------------------------------------------------------------------------+
```

| Element | Behaviour | Source |
| :--- | :--- | :--- |
| Sidebar items | Five numbered entries. `Live run` starts locked with the reason `Available after a run starts` and is unlocked when a run starts. Disabled items expose their reason through the accessible name, not colour alone | `NavigationItem`, `AppScreen` |
| Step completion | Inputs is complete when a scan produced results or a database input is valid; Analysis plan is complete when a run is possible and a scan exists | `UpdateStepStates()` |
| Top-bar chips | `Processing` (mode badge), `Model` (provider · model), `Run mode` (`Live` / `Replay (cached)`), collapsed into a Status popover below 1280 px | `InputsViewModel.ProcessingModeBadge/ProviderBadge/ReplayBadge`, `MainWindow.xaml` |
| Responsive chrome | `LayoutWidth < 960` = compact, `>= 1280` = wide chrome | `MainShellViewModel.UpdateLayoutWidth` |
| Scout | States: Idle / Scanning / Generating / Success / Warning; short status text plus a contextual tip per screen; one primary action (`Review analysis plan` or `Fix missing input`); can be hidden and remembers it | `IMascotService`, `MascotService` |
| Toasts | Single transient message, dismissible; used for "Settings saved." and similar confirmations | `ToastMessage` |
| Navigation events | `AnalysisPlan.RunRequested` → start run; `Documents.ProjectOverviewRequested` → run D11+D12 with extraction skipped; back-to-inputs and documents-requested events wire the flow | `MainShellViewModel` constructor |

**Composition root.** `CompositionRoot.AddAppServices` registers: identity, workspace service, mascot, DPAPI
secret store, SQL connection tester, folder/file pickers, supplied-document store, export and diagram services,
preferences store, code inventory service, `TimeProvider.System`, UI dispatcher, confirmation service,
notification service, analyzer extension host, model catalog/health stores, `PipelineRunHost` (also as `IRunHost`),
the five page view models (singletons), `MainWindow`. `BuildServiceProvider` validates the graph on build and
attaches `LiveRunViewModel` as the document artifact sink so documents appear while the run is still going.

---

### 12.1 Page 1 — Inputs

**Files:** `Views/InputsView.xaml(.cs)`, `ViewModels/InputsViewModel.cs` (largest view model in the app; it also
owns provider/preferences state surfaced by Settings).

**Purpose.** Declare what to analyse and where results go. Nothing is read from the analysed system until the
page is valid.

**Layout (top to bottom, inside a scroll viewer, max width 1200):**

| Card | Controls | Bindings / commands |
| :--- | :--- | :--- |
| **1. Project** | Project name; optional client/application label; "Where to save the results" path + browse; `Create project`; status chip (`Project active`) when a project is open; auto-save text | `ProjectName`, `ClientLabel`, `WorkspaceFolder`, `BrowseWorkspaceFolderCommand`, `CreateProjectCommand`, `ProjectStatusText`, `AutoSaveText`; also `SwitchProjectCommand`, `OpenProjectCommand` |
| **2. Source code** | Source folder path + browse; helper "Read only. Picking a folder starts the scan."; recent folders; cancel scan; scan again; progress; summary of files/LOC/projects; `Ready` chip | `SourceFolder`, `BrowseSourceFolderCommand`, `RecentSourceFolders`, `SelectRecentSourceFolderCommand`, `CancelScanCommand`, scan state, `SourceScanSummary` |
| **3. Database** | Server; `Test connection`; recent servers; authentication radio group (`Windows authentication` / `SQL Server authentication`); user name; password (`Kept in memory for this session only.`); `Trust the server certificate` + helper; connection status text; `Database to analyse` combo populated after a successful test | `SqlServer`, `TestDatabaseConnectionCommand`, `RecentServers`, `UseWindowsAuthentication` / `UseSqlAuthentication`, `SqlUserName`, `SqlPassword` (PasswordBox, never bound to a string property), `TrustServerCertificate`, `ConnectionStatusText`, `Databases`, `SelectedDatabase`, `ConnectionSucceeded` / `ConnectionFailed` |
| **4. Existing documents (optional)** — collapsible | `Add files`; document count chip; accepted types; drop zone ("Drag files here, or use Add files", `md, txt, docx, xlsx, pptx, pdf, vsdx, png, jpg`); per-file chip with type combo, size, remove; status text | `AddSuppliedDocumentsCommand`, `SuppliedTypeOptions`, `SuppliedDocuments`, `RemoveSuppliedDocumentCommand`, `SuppliedStatusText`, `HasProject` gate ("Create or open a project before adding files.") |
| **5. Findings** (only when there are issues) | Validation summary + list of issues | `ShowFindings`, `ValidationSummary`, `Issues` (`ValidationIssue.Display`) |

**Footer bar (shell).** `Inputs.ReadinessText` on the left, `Continue to analysis plan →` on the right, bound to
`ContinueRequested`, which `MainShellViewModel` handles by selecting step 2.

**State machine of the page:**

```
        (no project)                            (project + valid input)
Empty ──────────────► Project created ──────────────► Ready ──► Continue
   ▲                        │   scan / test in flight
   │                        ▼
   └──────────────── Scanning / Testing ──► ConnectionFailed ──► Issues listed
```

**Validation rules that gate the Continue action:** a project folder must exist and be writable; either a
scannable source folder or a successfully tested database must be present; the scan must not be running; a cloud
provider requires a model id and either a saved key or the environment variable (`IsModelRequired`,
`CanTestProvider`).

**Important behaviour.** Choosing a source folder starts the scan immediately (design decision: fewer clicks).
The SQL password lives only in the view model for the session. `CanRun` is the single signal the shell, the
Scout dock and the Analysis plan page all observe.

---

### 12.2 Page 2 — Analysis plan

**Files:** `Views/AnalysisPlanView.xaml(.cs)`, `ViewModels/AnalysisPlanViewModel.cs`.

**Purpose.** Show exactly what will run, let the user choose which documents to produce, then start the run.

| Region | Content | Notes |
| :--- | :--- | :--- |
| Readiness card | `ReadinessTitle` + `ReadinessMessage` + status chip; e.g. "Ready to generate selected documents." | Reflects `HasUsableInput` |
| What was found | Stat tiles: projects, files, lines of code, tables, procedures, roles (only what the run actually has) | `Icon`, `Value`, `Label` |
| Documents panel | Search box; table with `#`, `Document name`, `Pack`, `Built from`, `Status`; row checkboxes; compact card layout at narrow widths | Rows come from the plan, not from a hard-coded list |
| Status values | `Ready`, `Needs source code`, `Needs database`, `Later release` | `StatusLabel`; `Later release` is used when the catalogue lists the document but the build cannot produce it |
| Filters | All / Ready filters, plus text search across name, pack and status | `IsReadyFilter`, `DocumentFilter` |
| Footer | `n documents selected`, estimated run time chip, primary run button | `SelectedDocumentCount`, `EstimatedRunTimeText` |
| Stage list | `PlanStageItem`: name, layer, detail, `Will run` / `Not available` + reason | `PlanStageItem.StatusLabel` |

**Events out.** `RunRequested` carries a `RunRequest` (workspace, project name, source root, database options and
name, selected document ids). `BackToInputsRequested` / `OpenInputs` return to page 1. `SelectAllReady` selects
every row that can actually run.

**Diagram rows.** The same page lists planned diagrams; readiness depends on input type (for example subject-area
ERDs need a database, application-flow diagrams need source or database).

**Why this page exists.** It is the contract with the user: it is the only place that shows the difference
between "planned", "not available in this build" and "will run now", before anything expensive happens.

---

### 12.3 Page 3 — Live run

**Files:** `Views/LiveRunView.xaml(.cs)`, `ViewModels/LiveRunViewModel.cs`, `Run/RunModels.cs`.

**Purpose.** Live progress, per-stage truth, the document queue, and the log — with pause, resume and cancel.

| Region | Content |
| :--- | :--- |
| Header | `HeaderLabel` (state: Preparing / Running / Paused / Cancelling / CancelledResumable / Completed / CompletedWithWarnings / Failed), active AI model text, diagram status text, ETA |
| Current item | Large current step text; elapsed timer |
| Progress | Overall bar + `ProgressText` + completion message |
| Stage list | Numbered rows with `Queued / Running / Done / Warning / Failed / Skipped / Cancelled / Not verified`; each row can show the current unit and elapsed time |
| Run complete panel | Visible on completion: total time, documents written count |
| Document generation queue | `n of total`, per-document number, title, live status label |
| Live activity log | Time, severity (`· Info`, `▲ Warning`, `✖ Error`), message; sequence-numbered and masked |
| Actions | Pause/resume, cancel (with confirmation), back to inputs, open documents |

**Data flow.** `LiveRun.StartAsync(request)` → `IRunHost.CreatePlan` → `ExecuteAsync` with
`PipelineProgressReporter`; the view model implements `IDocumentArtifactSink`, so every completed document is
pushed into the queue as it becomes ready (FR-PRG-05). All collection updates go through `IUiDispatcher` to avoid
cross-thread exceptions.

**State machine:**

```
Preparing ─► Running ─┬─► Completed
                      ├─► CompletedWithWarnings
                      ├─► Paused ─► Running  (resume)
                      ├─► Cancelling ─► CancelledResumable
                      └─► Failed
```

**Rules.** A document failure shows as a warning, not as a failed run. Cancelling never leaves a partial
document (atomic writes) and never discards completed ones.

---

### 12.4 Page 4 — Documents

**Files:** `Views/DocumentsView.xaml(.cs)`, `ViewModels/DocumentsViewModel.cs`, `Documents/Preview/*`.

**Purpose.** Read, verify and export the produced pack; see what is planned but missing.

**Three panes** (responsive: packs and deliverables collapse into slide-over drawers on narrow windows, with a
scrim and an explicit close button).

| Pane | Content |
| :--- | :--- |
| **Left — Document Packs** | Search box; pack summary; collapsible pack groups; one row per document with a status dot (green = file exists), `New` chip when produced by the latest run, active highlight. Empty state: "No documents yet. Run the analysis to produce them." + `Go to Analysis Plan` |
| **Centre — Viewer** | Tabs `Preview` / `Sources` / `Revision history`; document title and metadata line; `Open file` / `Open folder`; zoom slider for diagram previews; actions `Lock edit`, `Copy Markdown`, `Download`, `Export Excel`, `Expand`; Scout strip at the bottom with `Summarize` and `Top risks` |
| **Right — Deliverables** | `Planned: n` chip; primary `Generate AI documents`; legend `D = Document · G = Diagram`; result text; one card per planned deliverable with id badge, name, status and a tooltip explaining the reason |

**Tab contents.**

- **Preview** — `PreviewBlock`s rendered by `PreviewBlockTemplateSelector`: cover, heading, paragraph (with
  confidence chip), caption (with confidence chip), table (striped rows). A diagram image can appear above the
  blocks when the document includes one.
- **Sources** — fact search box + button; search results (name, entity type, confidence, source location); the
  document's own source rows (`Section`, `FactId`) each with `Copy citation`. This is how a reviewer audits a
  paragraph.
- **Revision history** — add reviewer comment; refresh history; comments list; run history entries; revision
  blocks (the previous text, rendered with the same templates).

**Commands.** `OpenCommand` (per row), `OpenDeliverableCommand`, `GenerateAiDocumentsCommand` (runs D11+D12 with
`SkipExtractionIfFactsExist = true` via `ProjectOverviewRequested`), `LockSelectedDocumentCommand`,
`CopyMarkdown`, `ExportMarkdownCommand`, `ExportRtmExcelCommand`, `ExportRtmCsvCommand`,
`ExportCatalogExcelCommand`, `SearchWorkspaceCommand`, `AddReviewCommentCommand`,
`LoadWorkspaceHistoryCommand`, `SummarizeDocumentCommand`, `HighlightDocumentRisksCommand`,
`ApproveSelectedCommand`, `GoToAnalysisPlanCommand`.

**Shell integration.** The shell shows `Export All (.zip / .md)` in the page header on this page only. When a run
that produced AI documents completes, the shell calls `Documents.CompleteProjectOverview(success)` so the
deterministic DOCX/PDF/MD files stay listed even when narrative sections fell back.

**Rules.** Status dots reflect the file system; a "New" chip means produced in the last run; locking a document
protects edited text during regeneration (`section-locks.json`).

---

### 12.5 Page 5 — Settings

**Files:** `Views/SettingsView.xaml(.cs)`, `ViewModels/SettingsPageViewModel.cs` (a facade over
`InputsViewModel` so there is one source of truth for preferences).

| Section | Controls |
| :--- | :--- |
| **PROCESSING & PRIVACY** | `Cloud mode` toggle; `Data mode` (Redacted / Full) with explanation "Redacted sends only synthetic, masked facts. Full project facts stay on this computer."; `PrivacyPosture` text |
| **LANGUAGE MODEL** | Provider combo (built-in + user profiles) with per-profile add / remove / enable; `Server URL` (helper: default local address `http://localhost:11434`); `API key` with save/remove and `KeyStatus` (`Key saved` / `Key found (environment)` / `Key not found`); `Test connection` + result text; `Model` field; models-updated text; `FailoverChainText`; per-model health list (`ModelId`, `Detail`, `Status`); `ModelStatusSummary` |
| **PROJECT FILES & CLEANUP** | Project folder path; `Clear cache`; `Clear outputs` — both confirmed and naming what will be lost; `CleanupStatus` |
| Footer | `Unsaved changes` / `All changes saved`; `Save` (writes preferences); `Reset to defaults`; toast on success; profile `Export` / `Import` |

**Rules.** Cloud is off by default. A cloud provider without consent never becomes reachable
(`ProviderAccessGate`). Destructive cleanups require confirmation that names the loss (`IConfirmationService`).
Saving preferences raises `AiSettingsMessage = "Settings saved"`, which the shell turns into a toast.

---

### 12.6 Page-to-service map (what a click actually calls)

| Page action | View model member | Service / host | Pipeline effect |
| :--- | :--- | :--- | :--- |
| Browse source folder | `BrowseSourceFolder` | `IFolderPicker`, `ICodeInventoryService` | scan (L0 preview) |
| Scan / rescan | scan command | `CodeInventoryService` | populates counts for the plan |
| Test database | `TestDatabaseConnectionAsync` | `SqlConnectionTester`, `SqlConnectionOptions` | lists databases, validates credentials |
| Create project | `CreateProject` | `IWorkspaceService` | writes `appbrief.json` |
| Continue | `ContinueRequested` | shell | navigates to Analysis plan |
| Start run | `RunRequested` → `MainShellViewModel.StartRunAsync` | `PipelineRunHost.CreatePlan` + `ExecuteAsync` | full L0–L4 |
| Generate AI documents | `ProjectOverviewRequested` | `PipelineRunHost` with `SelectedDocumentIds={11,12}`, `SkipExtractionIfFactsExist=true` | L3 only |
| Pause / cancel | live run commands | `PipelinePauseTokenSource`, `CancellationTokenSource` | stop at unit boundary |
| Open document | `OpenCommand` | `IDocumentExportService`, preview projection | reads `outputs/1.0` |
| Export Markdown / Excel / ZIP | export commands | `DocumentExportService`, `ExcelWorkbookExporter`, `ZipPackExporter` | reads `outputs/1.0` |
| Save settings | `SaveSettings` / `SettingsPageViewModel.Save` | `IUserPreferencesStore`, `ISecureSecretStore` | affects next run only |

---

## 13. End-to-end sequence of one full run

```
1  Inputs page        user creates the project, picks the source folder, tests the database
2  Analysis plan      user selects documents; RunRequested raises
3  MainShellViewModel StartRunAsync: unlock step 3, select it, mascot -> Scanning
4  PipelineRunHost    CreatePlan -> RunPlan (only applicable steps) via RunPlanBuilder
5  PipelineRunHost    ExecuteAsync: EnsureStoresAsync (facts, coverage, entity-coverage, run-state)
6  PipelineEngine     L0 code.inventory      -> Project/Module/ConfigurationSetting facts
7  PipelineEngine     L1 code.csharp         -> Type/Member/Rule/Page facts + call relationships
                      ... framework stages   -> WebForms / MVC / SharePoint / Web services facts
8  PipelineEngine     L1 db.catalog          -> Table/Column/View/Procedure/Role/Permission facts
                      L1 db.modules          -> read/write edges, dynamic SQL, cross-db markers
                      L2 db.subjectareas     -> subject-area groups
9  PipelineEngine     L1 documents.supplied  -> Document facts (+ media review queue)
10 PipelineEngine     L3 documents.write     -> per-document producers run bounded-parallel
                                                each: build model -> DOCX/PDF/MD (+quality json)
                                                AI docs: bundle -> provider -> citation check -> cache
11 PipelineEngine     L3 diagrams.write      -> 22 diagrams as SVG/PNG (+drawio)
12 PipelineRunHost    extensions, run comparison (run-comparison.json), DB watermark,
                      run-history.json + audit-log.jsonl, average quality score
13 Documents page     viewer reads outputs/1.0, sources from facts.db, exports on demand
```

**Files written by a full run:** `outputs/1.0/*.docx`, `*.pdf`, `*.md`, `G01..G05/D06..D22.svg|png|drawio`,
`DOC-XX-quality.json`, `documents.index.json`; plus `logs/run.log`, `run-history.json`, `run-comparison.json`,
`last-run-facts.json`, `last-db-watermark.txt`, `audit-log.jsonl`.

---

## 14. File and data formats

| File | Format | Reader | Notes |
| :--- | :--- | :--- | :--- |
| `appbrief.json` | Versioned JSON | `WorkspaceService` | Atomic replace; refuses newer format versions |
| `facts.db`, `coverage.db`, `entity-coverage.db`, `run-state.db` | SQLite | respective stores | One file each; migrations versioned |
| `outputs/1.0/*.docx` | OOXML | Word / `DocxValidator` | Fixed table layout, TOC field updates on open |
| `outputs/1.0/*.pdf` | PDF | viewer | PdfSharp/MigraDoc |
| `outputs/1.0/*.md` | Markdown | editor / repo | Mermaid fences, ≤4 columns, ≤300 chars per row |
| `*.svg`, `*.png` | SVG 1.1 / PNG | viewers | Deterministic; `data-role` attributes for auditing |
| `*.drawio` | draw.io XML | diagrams.net | Editable export |
| `documents.index.json` | JSON array | Documents page | `Generated` / `Skipped` + reason per document |
| `DOC-XX-quality.json` | JSON | quality reporting | unsupported claims, missing info, completeness |
| `logs/run.log` | JSONL | log export | Masked, append-only |
| `media-review-queue.jsonl` | JSONL | review UI | OCR/vision proposals awaiting confirmation |

---

## 15. Error handling matrix

| Situation | Detected by | User sees | System does |
| :--- | :--- | :--- | :--- |
| Nothing to analyse | `CreatePlan` | "There is nothing to analyse. What to do: add a source folder or a database on the Inputs screen." | Throws before any stage runs |
| Database login fails | `SqlErrorClassifier` + `SqlConnectionTester` | Specific cause + next action on the Inputs card | No run started |
| A file cannot be parsed | Extractor | Coverage entry with reason | Stage `Warning`, continues |
| Encrypted DB object | Catalog extractor | Object listed `NeedsReview` | Recorded, not silently omitted |
| AI provider down / truncated | `AiProviderRouter`, providers | Live log line, ETA continues | Retry → section fallback → deterministic render |
| AI returns uncited text | `CitationValidator` | Statement shown as `Unknown` | Downgraded, counted in quality report |
| Document generator throws | `DocumentWritingStage` | Failure recorded with cause and fix | Other documents continue; run `Warning` |
| Disk full / store busy | `PipelineDiagnosticClassifier` | Plain-language cause | Run stops with resumable state |
| Crash mid-run | `RecoverInterruptedRunsAsync` | Interrupted run offered for resume | Skips `Done` units, never re-does completed work |
| User cancels | pause token + `CancellationToken` | `Cancelled (resumable)` | Stops at unit boundary, keeps finished output |

Rule: **no empty catch**. Every catch either rethrows, classifies, or records a coverage/quality entry with a
reason.

---

## 16. Verification map

| Area | Test project | Typical check |
| :--- | :--- | :--- |
| Dependencies, branding | `Tests.Architecture` | 12 rules: Contracts pure, no WPF outside App, SqlClient only in Database extractor, Roslyn only in Code extractor, FactStore isolation, brand literal centralised |
| Facts and ids | `Tests.Unit/FactStore` | id vectors, insertion-order independence, precedence, idempotent re-runs, corruption diagnostics, 1k/10k scaling |
| Pipeline | `Tests.Unit/Pipeline` | plan cycles, waves, concurrency (barrier, no sleeps), pause/resume, crash at 5 points, cancellation latency |
| Extractors | `Tests.Unit/Extractors` | catalog counts on db500 fixture, secret masking, dynamic SQL, offline parser; live SQL tests are `Category=Integration` |
| Documents | `Tests.Unit/Documents` | section plans, table caps, citation validation, quality gate, HLD blueprint + R1–R8, Markdown has no base64 |
| Diagrams | `Tests.Golden` | reference layouts, SVG audit (A1a–A1e, A3, A4, A7, A7s, A8), determinism hashes, compaction measurements (`Slow`) |
| UI behaviour | `Tests.App` | view models, composition root, run flow, snapshot PNGs (`Category=Snapshot`, written to `artifacts/ui-snapshots/`) |

Commands: `docs/progress/HOW-TO-TEST.md`. Fast loop is
`dotnet test AppBrief.slnx -c Release --filter "Category!=Slow&Category!=Integration"`.

---

## 17. Change recipes

**Add a deterministic document.** 1) Add a catalogue entry in `DeliverableCatalog`. 2) Add a generator. 3) Register
it in `DocumentGeneratorRegistry` (id → generator, input requirement, file-name stem). 4) Allow it in
`ExporterDocumentProducer`'s id guard. 5) Instantiate it in `PipelineRunHost`. 6) Add the id to
`AvailableDocumentIds`. 7) Add a generator test and update `DeliverableCatalogTests`.

**Add an AI section.** 1) Add a `SectionPlan` in `RecoveryAiDocumentPlans` (`Narrative` or `Table`, with a
`SelectFact` predicate and guidance). 2) If narrative, add the prompt template id/version. 3) Add a test that the
hallucinated-citation case is downgraded. Do not add a section without a fact predicate — an unbounded bundle is
the main cause of slow, expensive, low-quality sections.

**Add a diagram.** 1) Add a builder in the appropriate `*DiagramBuilder`. 2) Add it to `DiagramWritingStage` with a
stable base name. 3) Add a catalogue entry if it is a product-visible type. 4) Add a layout golden and, for dense
graphs, confirm it either fits the page or splits.

**Add a page.** 1) Add an `AppScreen` value and a `NavigationItem`. 2) Add a view model. 3) Add a `UserControl`.
4) Register both in `CompositionRoot`. 5) Handle it in `MainShellViewModel.OnSelectedItemChanged` (title,
subtitle, content). 6) Add a view-model test; keep all state in the view model, not the code-behind.

**Change a page budget or table cap.** Only `DocumentPageBudgets`; then re-run the document tests that assert the
budget and the diagram render test on the ITM_Tracker-scale sample.

**Touch the Fact Store.** Add a new migration (never edit a shipped one), update
`docs/architecture/fact-precedence-design-note.md` if the schema changes, and re-run the frozen-migration hash
tests.

---

## 18. Things a new developer gets wrong first

1. **Assuming the catalogue equals the producers.** It does not (HLD §10.1). The UI trusts the catalogue.
2. **Calling SQL directly.** Only `ReadOnlyQueryGateway` may execute; a direct `SqlCommand` fails review and
   architecture tests.
3. **Adding a package.** Licence check first; a new package also needs a `Directory.Packages.props` entry and a
   deterministic pass on the licence report.
4. **Editing `Contracts` to make a feature easy.** Contracts are consumed by every project; adding a dependency
   there breaks rule 1 immediately.
5. **Using `DateTime.Now`, `Guid.NewGuid()` in output names, or an unordered collection in a document.** All three
   break determinism tests.
6. **Catching an exception to keep a run going.** Use the stage/unit failure model; an empty catch is forbidden.
7. **Assuming a resume works after restarting the app.** The engine supports it; the UI path depends on in-process
   state today (HLD §17.2).
8. **Testing with a live database by default.** Most tests use fixtures; live SQL tests are `Category=Integration`
   and must be run deliberately.
