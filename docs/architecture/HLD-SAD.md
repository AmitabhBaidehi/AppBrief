# AppBrief — High-Level Design and Software Architecture Document (HLD / SAD)

| Document property | Value |
| :--- | :--- |
| Product | AppBrief (desktop application, Windows) |
| Document | HLD / SAD |
| Revision | 1.0 |
| Status | Ready for product owner review (describes the code as it exists today) |
| Author | Engineering (reverse-engineered from source) |
| Evidence base | `src/`, `tests/`, `docs/architecture.md`, `docs/decisions.md`, `docs/DEVELOPER-GUIDE.md` |
| Companion document | [`LLD.md`](LLD.md) — low-level, page by page and type by type |

This document describes **what the product is and how the whole system fits together**. It is written so a
new developer or an agent can be productive without reading the entire repository first. Every claim here is
traceable to a file; where the code does not answer a question, the document says so instead of guessing.

---

## 1. Purpose, audience and scope

**What AppBrief does.** AppBrief reads an existing .NET application (C#/VB source, project files, configuration,
web markup, and a SQL Server database) and produces an evidence-backed documentation pack: 16 catalogue
documents and 22 diagram types, exported as DOCX, PDF, Markdown, SVG, PNG and `.drawio`, optionally zipped into
6 packs.

**Design centre.** The Fact Store (SQLite) is the single source of truth. Every statement in a generated
document either cites a fact, or the document says `Not found in analysed inputs (Unknown)`. Phase 1 is
deterministic; AI is used only to write narrative over facts that already exist, never to invent facts.

**Audience.**
- A developer joining the project: read sections 3–9, then the LLD.
- An architect or reviewer: read sections 4–6, 11–13 and 16.
- An agent working on a task: read section 3 (boundaries), section 14 (do-not-touch invariants), then the LLD
  chapter that owns the files you are about to change.

**In scope.** The whole desktop application, its pipeline, its persistence, its document and diagram engines, and
the generated deliverables.

**Out of scope.** The SRS itself (`docs/AppBrief_Software_Requirements_Specification_v2.docx`), customer-specific
deployment, and anything the code does not implement today.

---

## 2. How to read this document

```
If you want to know ...                                  Read
------------------------------------------------------------------------------------------------
What the product does for a user                         §4, §8, LLD §12 (pages)
Where a given file lives and who owns it                 §6, LLD §2 (source map)
How one analysis run actually flows end to end           §8, LLD §13 (end-to-end sequence)
How facts are stored, merged and trusted                 §9, LLD §6
How a document or a diagram gets produced                §10, §11, LLD §11
How AI is used safely and what happens when it fails     §12
What the security and privacy story is                   §13
What I must not break                                    §14
What is not finished yet                                 §17
```

---

## 3. Architectural principles (the rules that shape every other decision)

1. **Offline-first, no network except the SQL connection.** The only permitted outbound network calls are to
   AI providers the user explicitly configures, and (by rule) nothing else. `AGENTS.md` rule 5 and
   `docs/decisions.md` D2 fix this.
2. **Deterministic by default.** Same inputs produce byte-identical outputs. No `DateTime.Now` (`TimeProvider`
   is injected everywhere), no unordered dictionaries in output paths, no static mutable state.
3. **Evidence over eloquence.** Facts carry provenance (layer, extraction method, source location, hash). Any
   statement without supporting evidence is downgraded to `Unknown`, never softened.
4. **Strict layer boundaries, enforced by executable tests.** Projects may only reference downward; the
   architecture test project fails the build if someone breaks a rule.
5. **Read-only against the system under analysis.** SQL access goes through one gateway that rejects
   mutation keywords; the code extractor never builds or runs the analysed project (`Roslyn` syntax + a
   custom `CSharpCompilation`, no `MSBuildWorkspace`).
6. **Errors are actionable, not decorative.** Messages say what happened *and* what to do next
   (e.g. "There is nothing to analyse. What to do: add a source folder or a database on the Inputs screen.").
7. **No silent gaps.** The coverage ledger records every analysed, skipped, failed, unsupported and
   unresolved item, and coverage never claims "complete" while anything is unresolved.

---

## 4. System context

AppBrief is a **single-user Windows desktop application**. There is no server component, no account system, no
multi-user collaboration and no hosted database. All state lives in a project folder the user chooses.

```
                        +--------------------------------------+
                        |              THE USER                 |
                        |  (architect / developer / reviewer)   |
                        +------------------+-------------------+
                                           | WPF desktop UI
                                           v
+-------------------------+      +-----------------------------+      +--------------------------+
|  SOURCE CODE ON DISK    | ---> |                             | ---> |  SQL SERVER (read-only)  |
|  .sln/.csproj .cs/.vb   |      |          APPBRIEF           |      |  catalog + sys.* views   |
|  .aspx/.cshtml/.config  |      |  .NET 10 / WPF desktop app  |      |  (user-supplied login)   |
+-------------------------+      |                             |      +--------------------------+
                                 |                             |
+-------------------------+      |                             |      +--------------------------+
|  SUPPLIED DOCUMENTS     | ---> |                             | ---> |  AI PROVIDER (optional)  |
|  .md .txt .docx .xlsx   |      |                             |      |  local Ollama or a       |
|  .pptx .pdf .vsdx       |      |                             |      |  cloud key the user adds |
|  .drawio                |      +--------------+--------------+      +--------------------------+
+-------------------------+                     |
                                                | writes only
                                                v
                                  +----------------------------------+
                                  |        PROJECT WORKSPACE         |
                                  | appbrief.json  facts.db          |
                                  | coverage.db  entity-coverage.db  |
                                  | run-state.db  outputs/1.0/       |
                                  | logs/run.log  run-history.json   |
                                  +----------------------------------+
```

**Actors.**
| Actor | Interaction | Evidence |
| :--- | :--- | :--- |
| User | Configures inputs, reviews the plan, starts/pauses/cancels runs, reads and exports documents | `MainShellViewModel`, `InputsViewModel`, `LiveRunViewModel`, `DocumentsViewModel` |
| Source code folder | Read-only scan | `SourceInventoryScanner`, `PipelineRunHost.CreatePlan` |
| SQL Server | Read-only catalog extraction | `ReadOnlyQueryGateway`, `SqlServerCatalogDataSource` |
| Supplied documents | Parsed into Document facts, review queue for media | `SuppliedDocumentParsingStage`, `SuppliedMediaReviewGate` |
| AI provider | Optional narrative generation, per-section, cited | `AiProviderRouter`, `MultiSectionAiDocumentProducer` |

**Important boundary.** AppBrief is not a runtime monitor and never touches the analysed application's
processes, binaries at runtime, or data rows. It reads files and metadata.

---

## 5. Solution architecture

### 5.1 Style

Three styles are combined:

- **Layered (ports and adapters flavour).** `Contracts` is a pure contract layer, `Core` holds shared domain
  services, feature projects (extractors, diagrams, documents, fact store, pipeline) sit below the app shell,
  and `App` is the only composition root.
- **Pipeline / workflow.** A run is a `RunPlan` of `PlanStep`s executed by `PipelineEngine` in waves, with
  persistence, pause, resume, re-run of a single step and crash recovery.
- **Deterministic producer ensemble.** Each document is produced by a named producer (deterministic exporter,
  AI multi-section producer, or project overview producer) and each is isolated: one failing document never
  stops the rest.

### 5.2 Project map

| Project | Target | Role | Must not reference |
| :--- | :--- | :--- | :--- |
| `AppBrief.Contracts` | net10.0 | Records, enums, interfaces, deliverable catalogue. Zero project and zero package references. | anything |
| `AppBrief.Core` | net10.0 | Product identity, workspace, AI providers/router, secret masking, prompt fencing, run comparison, human corrections, analyzer extension host | Roslyn, SqlClient |
| `AppBrief.Security` | net10.0 | DPAPI credential store, cloud guard | Contracts only |
| `AppBrief.FactStore` | net10.0 | SQLite fact store, coverage ledgers, run-state store, migrations | App, Pipeline, Extractors, Diagrams, Documents |
| `AppBrief.Pipeline` | net10.0 | Plan builder, engine, progress, logging, diagnostics | — |
| `AppBrief.Extractors.Code` | net10.0 | Roslyn syntax/semantic extraction, WebForms, MVC/Core, SharePoint, WCF/ASMX, JS/TS | other extractors, FactStore, Pipeline, Diagrams, Documents |
| `AppBrief.Extractors.Database` | net10.0 | SqlClient connection, read-only gateway, catalog extraction, ScriptDom parsing, offline `.sql`/`.dacpac` | same as above |
| `AppBrief.Diagrams` | net10.0 | Scene model, layout (MSAGL + in-house), orthogonal routing, checkers, SVG/PNG/`.drawio` renderers | Documents, Extractors |
| `AppBrief.Documents` | net10.0 | Generators, producers, DOCX/PDF/Markdown writers, Excel/ZIP exporters, HLD blueprint, quality gates | Diagrams? no — it consumes diagram artifacts through `IDiagramArtifactService`; never Extractors |
| `AppBrief.App` | net10.0-windows | WPF shell, composition root, run host, view models, views | nothing (top of the graph) |

Enforced by `tests/AppBrief.Tests.Architecture/DependencyRulesTests.cs` (12 rules) and by
`CompositionRootTests` (the App must anchor every domain assembly exactly once).

### 5.3 Dependency direction

```
                             AppBrief.App  (WPF, DI, run host)
                                   |
     +---------+---------+---------+---------+---------+---------+
     v         v         v         v         v         v         v
 FactStore  Pipeline  Extractors Extractors Diagrams  Documents  Security
                         .Code      .Database
     |         |         |         |         |         |         |
     +---------+---------+---------+---------+---------+---------+
                                   v
                              AppBrief.Core
                                   v
                            AppBrief.Contracts
```

There are exactly two "special" edges, both intentional and test-enforced:
`Extractors.Database` is the only project allowed to reference `Microsoft.Data.SqlClient`;
`Extractors.Code` is the only project allowed to reference `Microsoft.CodeAnalysis.*`.

### 5.4 Technology stack (pinned in `Directory.Packages.props`)

| Area | Choice | Version |
| :--- | :--- | :--- |
| Runtime | .NET 10, nullable on, warnings as errors, `AnalysisMode=All`, deterministic build | — |
| UI | WPF + CommunityToolkit.Mvvm + WPF-UI | 8.4.0 / 4.0.3 |
| DI | Microsoft.Extensions.DependencyInjection | 10.0.0 |
| Facts | Microsoft.Data.Sqlite (SQLite) | 11.0.0 |
| SQL analysis | Microsoft.Data.SqlClient / ScriptDom | 7.1.2 / 180.154.0 |
| Code analysis | Microsoft.CodeAnalysis.CSharp | 4.12.0 |
| Layout / render | Microsoft.Msagl / SkiaSharp | 1.1.6 / 2.88.9 |
| DOCX / PDF | DocumentFormat.OpenXml / PDFsharp-MigraDoc | 3.2.0 / 6.1.1 |
| Tests | NUnit, NUnit3TestAdapter, NetArchTest.Rules | 4.3.2 / 5.0.0 / 1.3.2 |

Licence policy: MIT / BSD / Apache-2.0 only, with two documented exceptions (SQLite native binary, SqlClient SNI
runtime). See `docs/licence-report.md` and `tools/licence-allowlist.json`.

---

## 6. Component responsibilities

| Component | Owns | Key types |
| :--- | :--- | :--- |
| Desktop shell | Screens, navigation, mascot, toasts, composition | `MainShellViewModel`, `InputsViewModel`, `AnalysisPlanViewModel`, `LiveRunViewModel`, `DocumentsViewModel`, `SettingsPageViewModel`, `CompositionRoot`, `PipelineRunHost` |
| Fact store | Persistence, precedence, provenance, coverage, run state | `SqliteFactStore`, `SqliteCoverageLedger`, `SqliteEntityCoverageLedger`, `SqliteRunStateStore`, `MigrationRunner` |
| Pipeline | Plan, execution, pause/resume, diagnostics, logging | `RunPlanBuilder`, `PipelineEngine`, `PipelinePauseTokenSource`, `PipelineProgressReporter`, `RunLogger`, `PipelineDiagnosticClassifier` |
| Code extractors | L0 inventory + L1 code facts | `SourceInventoryScanner`, `CSharpSyntaxExtractor`, `VbNetSyntaxExtractor`, `SemanticCallGraphResolver`, `L2CodePatternsExtractor`, `MvcCoreExtractor`, `WebFormsMarkupScanner`, `SharePointExtractor`, `WebServicesExtractor`, `JsTsExtractor` |
| Database extractors | L1 database facts + L2 subject areas | `SqlConnectionTester`, `ReadOnlyQueryGateway`, `RegisteredSqlStatements`, `SqlServerCatalogDataSource`, `TSqlModuleParser`, `ColumnLineageExtractor`, `OfflineSqlSchemaParser`, `SubjectAreaClusterer` |
| Diagram engine | Graph → validated image | `LayoutOrchestrator`, `MsaglLayoutEngine`, `LayeredLayoutEngine`, `ObstacleAwareRouter`, `PagePlanner`, `DiagramChecker`, `SvgRenderer`, `PngRenderer`, `DrawIoExporter` |
| Document engine | Facts → files | `DocumentGeneratorRegistry`, 13 deterministic generators, `ExporterDocumentProducer`, `ProjectOverviewDocumentProducer`, `MultiSectionAiDocumentProducer`, `HldBlueprintBuilder`, `DocxDocumentWriter`, `PdfDocumentWriter`, `MarkdownDocumentWriter`, `ExcelWorkbookExporter`, `ZipPackExporter`, `DocumentQualityGateEvaluator` |
| AI layer | Provider selection, resilience, grounding | `AiProviderRouter`, `ProviderAccessGate`, `OllamaProvider`, `OpenAiCompatibleProvider`, `ProviderFailoverPlan`, `ProviderPreflightChecker`, `CitationValidator`, `PromptSafetyFencing`, `ChunkedContextSummarizer` |

---

## 7. Cross-cutting concerns

| Concern | Implementation | Where |
| :--- | :--- | :--- |
| Provenance | Every fact stores layer, confidence, extraction method, run version, source hash, source location | `ProvenanceRecord`, `provenances` table |
| Precedence | `HumanApproved(4) > UserCorrection(3) > Extracted(2) > AiInference(1)` with a deterministic content tie-break | `SqliteFactStore` winner selection |
| Identity | `{TYPE}_{sha256(TYPE:naturalKey)[..24]}` — stable across runs, machines and insertion order | `EntityIdGenerator` |
| Secrets | Central masker on write and on log/HTTP paths; DPAPI store for API keys; SQL passwords session-only | `SecretMasker`, `DpapiSecureSecretStore`, `InputsViewModel` password box |
| Time | `TimeProvider` injected, never `DateTime.Now` | everywhere |
| Cancellation | `CancellationToken` on every public async API; cancellation rechecked at unit boundaries | `PipelineEngine` |
| Determinism | Ordered dictionaries, ordinal comparisons, fixed sort keys, page budgets | Fact store queries, writers, layout |
| Localisation | Invariant culture in persisted/formatted values (`CA1307`/`CA1308` enforced) | global |
| Accessibility | Status is always text plus colour, automation names on controls, responsive breakpoints | XAML + view models |

---

## 8. Runtime architecture: one run, end to end

### 8.1 The five pipeline layers

| Layer | Purpose | Executed by |
| :--- | :--- | :--- |
| **L0 Inventory** | Discover projects, files, LOC, packages, DB objects | `CodeInventoryStage` |
| **L1 Extraction** | Turn discovery into facts with provenance | `CSharpExtractorStage`, `WebFormsMarkupStage`, `MvcCoreExtractorStage`, `SharePointExtractorStage`, `WebServicesExtractorStage`, `DatabaseCatalogExtractorStage`, `DatabaseModuleParsingStage`, `SuppliedDocumentParsingStage` |
| **L2 Analysis** | Derive structure: subject areas, layers, rules, flows, drift | `DatabaseSubjectAreaStage`, `L2CodePatternsExtractor`, `DriftAnalyzer`, `RunComparisonService` |
| **L3 Writing** | Produce documents and diagrams | `DocumentWritingStage`, `DiagramWritingStage` |
| **L4 Verification** | Ground, validate, mask, score | `CitationValidator`, `DocumentQualityGateEvaluator`, `PromptSafetyFencing`, `SecretMasker`, `DocxValidator` |

### 8.2 Plan construction

`PipelineRunHost.CreatePlan` inspects the request and adds only the steps that apply:

```
code.inventory ──► code.csharp ──┬─► code.webforms      (if .aspx/.ascx/.master/...)
                                 ├─► code.mvccore       (if .cshtml/.razor/AspNetCore)
                                 ├─► code.sharepoint    (if .package/.feature/Feature.xml)
                                 └─► code.webservices   (if .asmx/.svc/[ServiceContract])

db.catalog ──► db.modules ──► db.subjectareas           (if a database was connected)

documents.supplied.parse                                (if supplied documents exist)

[all previous steps] ──► documents.write
[all except documents.write] ──► diagrams.write         (unless only D11/D12 were selected)
```

`RunPlanBuilder` performs a deterministic topological sort (ordinal step-id tie-break), detects cycles with the
exact cycle path, rejects duplicate ids and missing dependencies, computes transitive closure for subset runs,
and exposes parallel waves.

### 8.3 Execution

```
ExecuteAsync
  └─ EnsureStoresAsync            (facts.db, coverage.db, entity-coverage.db, run-state.db)
  └─ build stage objects          (one per planned step, in plan order)
  └─ PipelineEngine.ExecuteAsync
        ├─ per step: skip if a dependency failed; respect pause token at unit boundaries
        ├─ IWorkUnitStage  → fan out units with bounded SemaphoreSlim concurrency
        ├─ retry policy / recoverable vs fatal classification
        ├─ persist units, step status and run status to run-state.db
        └─ progress snapshots (coalesced ~100 ms) to the UI + JSONL run log
  └─ post-run: analyzer extensions, run comparison, DB watermark, run history, audit log
```

### 8.4 Failure semantics

- **Unit failure** (e.g. one unreadable file) → unit marked failed, stage continues in `Warning`.
- **Step failure** → dependents are skipped with reason `dependency X failed`; dependents of a warning step run.
- **Document failure** → recorded as `DocumentFailure` with cause *and* fix; the run continues; document 15 lists
  it later.
- **Missing input** → document skipped with a reason instead of being written empty.
- **Crash** → on next start `RecoverInterruptedRunsAsync` identifies interrupted runs; resume skips units already
  `Done`; failed units are not retried unless `RetryFailedUnits` is explicitly true.
- **Cancellation** → completed units survive; no partial document (atomic `.tmp` + move writes).

### 8.5 Concurrency

Bounded everywhere: pipeline units by `MaxDegreeOfParallelism`, AI document producers by
`maxConcurrentAiProducers` (1 for local Ollama, 2 for cloud), provider router by `maxParallelism: 4`, and
SQLite writes by a `SemaphoreSlim` gate in `SqliteRunStateStore`. There are no unbounded thread pools and no
`Task.Run` fan-out without a gate.

---

## 9. Data architecture

### 9.1 Workspace layout (a project folder is the unit of portability)

```
<workspace>/
  appbrief.json            project settings, supplied-document metadata, AI settings, processing policy
  facts.db                 Fact Store: entities, relationships, provenances, conflicts, schema_version
  coverage.db              coverage ledger: analysed / skipped / failed / unsupported / unresolved
  entity-coverage.db       which document section mentions which entity
  run-state.db             runs, run_steps, run_units (checkpoint + resume)
  inputs/                  copies/pointers for supplied inputs
  cache/                   AI section cache, map-reduce summaries
  outputs/1.0/             all generated files for revision 1.0
  logs/run.log             masked structured JSONL run log
  run-history.json         per-run summary (id, start, duration, outcome, average quality)
  run-comparison.json      added/modified/removed/unchanged fact counts vs the previous run
  last-run-facts.json      snapshot used for the comparison and for skip-extraction decisions
  last-db-watermark.txt    schema watermark of the analysed database
  audit-log.jsonl          who did what (run started, document approved, review comment)
  review-comments.json     reviewer comments per document
  section-locks.json       sections whose edited text must survive regeneration
  media-review-queue.jsonl OCR/vision proposals awaiting human confirmation
```

### 9.2 Fact model

- **Entity types (22):** Project, Module, Type, Member, Page, Control, Route, ServiceOperation,
  ConfigurationSetting, Table, Column, View, Procedure, Document, Requirement, TestCase, Feature, Rule, Role,
  Integration, Diagram, UnresolvedReference.
- **Relationships** connect entity ids with a type and optional metadata (e.g. `calls`, `references`, `uses`,
  `implements`, `reads`, `writes`).
- **Provenance** is a first-class row, not a column: one entity can have several provenances (code, database,
  AI, human), and the winner is derived deterministically.
- **Confidence:** `Confirmed` (seen directly), `Inferred` (derived), `NeedsReview` (conflict, low-confidence
  source, or unresolved).

### 9.3 Why SQLite

Self-contained (one file per workspace), crash-safe (`synchronous=FULL`, rollback journal), transactional
migrations (`MigrationRunner`, `PRAGMA integrity_check` before upgrade), no service to install, no credentials,
and trivially shareable as project output. The trade-off is a single-writer model, handled by a semaphore gate.

---

## 10. Document generation architecture

### 10.1 The catalogue is the contract with the user

`DeliverableCatalog` lists **16 documents**, **22 diagram types** and **6 packs**. The UI always shows the whole
catalogue; documents the current build cannot produce are labelled as later release, not hidden.

| # | Document | Method | Available today |
| ---: | :--- | :--- | :--- |
| 1 | Inventory and Technology Stack | Deterministic | yes |
| 2 | Database Documentation | Deterministic (+ ERD artifacts) | yes |
| 3 | Code Structure Catalog | Deterministic | yes |
| 4 | Interfaces and Integrations | Deterministic | yes |
| 5 | Roles and Security | Deterministic | yes |
| 6 | Feature Catalog and Navigation | Derived + AI naming | no (producer exists, catalogue marks later) |
| 7 | Business Rules and Validation Catalog | Deterministic list, AI wording | no |
| 8 | Data Flow (CRUD + DFD) | Deterministic | no |
| 9 | Business Process Flows | Deterministic + AI labels | no |
| 10 | Requirement Specification | Derived + AI wording | yes |
| 11 | Architecture, HLD and SAD | AI narrative over facts + deterministic sections | yes |
| 12 | Low-Level Design by Module | Deterministic diagrams + AI labels | yes |
| 13 | Test Documentation | Derived + AI wording | no |
| 14 | Traceability Matrix and Drift Report | Deterministic | no |
| 15 | Gaps, Risks and Open Questions | Deterministic + AI wording | yes |
| 16 | Executive Summary and Index | AI narrative over scores | yes |

> **Known inconsistency to be aware of (do not "fix" silently):** `PipelineRunHost` can instantiate
> `ExporterDocumentProducer` for ids 6, 7, 8, 9, 13 and 14 when they are selected, while
> `DeliverableCatalog.AvailableDocumentIds` does not list them. The catalogue is what the UI trusts. Treat the
> catalogue as the product answer and confirm intent with the product owner before changing either side.

### 10.2 Producers

| Producer | Documents | Deterministic? | Notes |
| :--- | :--- | :--- | :--- |
| `ExporterDocumentProducer` | 1–9, 13, 14, 15 | yes | Generator → document model → DOCX + PDF + MD; writes `DOC-XX-quality.json`; records mentions |
| `ProjectOverviewDocumentProducer` | 16 | hybrid | AI narrative over counts/scores; writes `documents.index.json` neighbours |
| `MultiSectionAiDocumentProducer` | 10, 11, 12 | hybrid | Ordered section plans, bounded evidence bundles, per-section provider call, citation validation, cache/replay, per-section fallback |

### 10.3 Section plans (the AI contract)

`RecoveryAiDocumentPlans.ForDocument(n)` returns ordered `SectionPlan`s:

- **D16** — 1 narrative section (ProjectSummary).
- **D10** — 6 narrative sections: system context & actors, UI requirements, service requirements, data
  requirements, roles & access (+ NFRs), assumptions & open questions.
- **D11** — 5 sections: 1 narrative architecture, 3 deterministic tables (components, data & integrations,
  deployment & configuration), 1 narrative risks/decisions.
- **D12** — 5 sections: 3 tables (modules, classes/services, data access) and 2 narratives (flows,
  error/security).

Each plan carries `SectionId`, `Title`, `TaskType`, a `SelectFact` predicate (which bounds the evidence bundle),
a prompt template id and version, optional `SectionGuidance`, and a `SectionRenderMode`
(`Narrative` = AI writes from cited facts, `Table` = generated deterministically, no AI call).

### 10.4 Curated 15-section HLD (document 11)

`HldBlueprintBuilder` produces a fixed, review-friendly skeleton rather than an open-ended narrative:

1. Executive Summary · 2. Scope and Evidence · 3. Business Capabilities · 4. System Context ·
5. Architecture Style and Project Responsibilities · 6. Technology Stack · 7. Logical Component Architecture ·
8. Key Runtime Flows · 9. Data Architecture · 10. Integration and Scheduled Processing ·
11. Security Architecture — Observed Controls · 12. Deployment View · 13. Architecture Risks ·
14. Assumptions and Open Validation Items · 15. Source References.

Rules that make it usable: 25-row body tables with appendix overflow (CSV/JSON), Mermaid diagrams
(`flowchart`, `sequenceDiagram`, `pie`) in Markdown and rendered images only for System Context and Layered
Architecture, risk rules R1–R8 with *why it matters* and *recommended action*, and hard page budgets
(D04 = 12 PDF pages, 300 KB Markdown) enforced by `DocumentPageBudgets`.

### 10.5 Writers and budgets

`DocxDocumentWriter` (OpenXML, fixed table layout, DXA widths, `updateFields` so Word refreshes the TOC,
document control page, provenance legend, landscape sections for wide tables), `PdfDocumentWriter` (PdfSharp/
MigraDoc, proportional column widths, landscape routing above 4 columns, soft-wrap for long identifiers), and
`MarkdownDocumentWriter` (tables capped at 4 columns / 300 chars per row, Mermaid instead of base64 images).

---

## 11. Diagram architecture

```
facts ──► builder (RecoveryDiagramBuilder / Phase2DiagramBuilder / Phase3DiagramBuilder)
            └─► DiagramGraph (nodes, edges, groups, legend)
                  └─► LayoutOrchestrator
                        ├─ MsaglLayoutEngine      (placement)
                        ├─ LayeredLayoutEngine    (in-house Sugiyama fallback)
                        ├─ BandLayoutPhase        (containers/bands)
                        ├─ ObstacleAwareRouter    (pure 90° orthogonal routing, track nudging)
                        └─ PagePlanner            (A4 landscape 257 mm or WIDE 380 mm, NeedsSplit)
                  └─► DiagramChecker ──► SvgRenderer / PngRenderer / DrawIoExporter
```

Guarantees that are tested (not aspirational): pure horizontal/vertical segments, no connector through a node
interior, no connector through a group title bar, deterministic output across processes, minimum effective font
size (split the diagram into `(1/N)` parts rather than shrinking below the floor). Two independent checkers
exist — `DiagramChecker` (product) and an SVG audit tool in tests — deliberately mirrored so a bug in one is
caught by the other.

`DiagramWritingStage` writes 22 files per full run: `G01-Database_ERD`, `G02-System_Context`,
`G03-Component_Dependency`, `G04-Application_Flow`, `G05-Data_Flow`, `D06-Technology_Stack_Map`,
`D07-ERD_Subject_Area`, `D08-Database_Object_Dependency`, `D09-Layer_Architecture`, `D10-Module_Map`,
`D11-Container_View`, `D12-Deployment_View`, `D13-Feature_Tree`, `D14-Screen_Navigation`, `D15-Use_Case`,
`D16-State_Diagram`, `D17-Class_Diagram`, `D18-Sequence_Diagram`, `D19-Logic_Flowchart`, `D20-As_Designed_Flow`,
`D21-Drift_Comparison`, `D22-Traceability_View` — each as `.svg` and `.png`, plus `.drawio` when the exporter
can express it. The file names are stable identifiers; they are *not* a 1:1 rename of the catalogue ids.

---

## 12. AI architecture (optional, bounded, grounded)

**Position in the system.** AI never creates facts. It writes narrative for a section from a bounded bundle of
already-stored facts, and every sentence must cite a fact id from that bundle.

```
SectionPlan ──► ContextPackBuilder (bounded evidence bundle, file:line tags)
                 └─► ChunkedContextSummarizer (4-level map-reduce over overflow, disk-cached)
                       └─► AiProviderRouter
                             ├─ provider order: user profile, then failover plan
                             ├─ health tracking, per-provider cooldown, Retry-After pacing
                             ├─ structured-output JSON validation + 1 repair attempt
                             ├─ truncation detection → RESPONSE_TRUNCATED (short cooldown)
                             └─ task-aware routing (ChunkMap prefers local Ollama)
                       └─► CitationValidator  (unknown/out-of-bundle citations downgraded to Unknown)
                       └─► cache key = section + bundle claim fingerprint + MaxInputTokens  → replay
```

**Failure ladder (never hangs):** per-section retry → bundle reduction on truncation → deterministic fact
renderer for that section → after 2 consecutive provider failures (or 3 provider-wide failures) all remaining
sections use the deterministic path.

**Local-first.** `OllamaProvider` clamps `num_ctx` to keep a 14B model inside ~12 GB VRAM; the HTTP client uses a
10-minute timeout for slow local models. Cloud providers are only reachable when the user records consent in
the processing policy (`ProcessingMode.CloudAllowed` + `CloudConsentRecordedAtUtc`), otherwise
`ProviderAccessGate` refuses.

**Prompt safety.** `PromptSafetyFencing.ContainsDisallowedText` screens content that would instruct a model;
`PromptSafetyFencing` wraps untrusted analysed content as data.

---

## 13. Security and privacy architecture

| Concern | Design | Evidence |
| :--- | :--- | :--- |
| Secrets in facts | Masked at ingestion and again on write: `***MASKED***` across definitions, defaults, descriptions, config values | `SecretMasker`, `ConfigFileParser`, `DatabaseCatalogExtractorStage` |
| Secrets in logs | Masked before the log line is written; HTTP error bodies masked | `RunLogger`, providers |
| Credentials at rest | Cloud API keys in DPAPI via `ISecureSecretStore` → `DpapiSecureSecretStore`; SQL passwords are session-only and never persisted | `InputsViewModel`, `DpapiSecureSecretStore` |
| Database access | Single read-only gateway with keyword rejection; minimum permissions documented (`CONNECT`, `VIEW DEFINITION`, `VIEW DATABASE PERFORMANCE STATE`) | `ReadOnlyQueryGateway`, `docs/DB-PERMISSIONS.md` |
| Source access | Never builds or runs the analysed project; no `MSBuildWorkspace`; no writes into source folders | `AGENTS.md` rule 5, `CSharpSyntaxExtractor` |
| Cloud egress | Off by default; per-project consent; redacted mode sends only synthetic/masked facts | `CloudGuard`, `ProviderAccessGate`, `SettingsPageViewModel.PrivacyPosture` |
| Untrusted content | Parsed documents and OCR/vision output enter as `NeedsReview`, `IsConfirmedByUser = false` | `SuppliedMediaReviewGate` |
| Audit | Append-only `audit-log.jsonl` with user, action, project, outcome | `DocumentWorkspaceTools.RecordAuditEntryAsync` |
| Prompt injection from analysed content | Treated as data, fenced, never executed | `PromptSafetyFencing` |

**Threat boundaries it does *not* handle:** protecting the workspace folder from other local users, or
preventing a user from pasting secrets into a source file. Both are documented gaps, not silent assumptions.

---

## 14. Deployment and operations

- **Distribution:** per-user self-contained `win-x64` install (`tools/publish-per-user.ps1`) with clean
  uninstall that preserves workspaces (`tools/uninstall-per-user.ps1`).
- **No service, no daemon, no elevation.** Everything runs in the user's session.
- **Entry points:** `AppBrief.App.exe`; optional CLI launch
  `AppBrief.App.exe --project "<workspace>" --source "<sourceRoot>"`.
- **Build:** `dotnet build AppBrief.slnx -c Release` must produce **0 warnings** (`TreatWarningsAsErrors`).
- **Tests:** see `docs/progress/HOW-TO-TEST.md`. Fast loop is
  `dotnet test AppBrief.slnx -c Release --filter "Category!=Slow&Category!=Integration"`; heavy licence,
  vulnerability, source-scan, full suite and 500k-line tests are milestone-end only.
- **Diagnostics:** `logs/run.log` (masked JSONL, plain-text export available), `run-history.json`, and the
  actionable classifier for disk-full / corrupt-state / store-busy / cancellation.

---

## 15. Non-functional characteristics

| Attribute | How it is designed for | How it is checked |
| :--- | :--- | :--- |
| Determinism | stable ids, ordered queries, ordinal sorts, injected time, fixed budgets | repeat-run and cross-process comparisons; byte-identical generator tests |
| Crash safety | atomic file replace, WAL-free synchronous SQLite, run-state checkpointing | simulated crash at 5 points (AT-05) |
| Performance | bounded parallelism, per-type read cache (`CachedReadOnlyFactStore`), document-level isolation, page budgets | 8,500-fact and 500-table scale runs; layout benchmark harness |
| Responsiveness | UI updates coalesced ~100 ms on the dispatcher; documents produced off the UI thread | `PipelineProgressReporter`, `IUiDispatcher` |
| Recoverability | resume from persisted state; re-run a single step and invalidate dependents | recovery tests |
| Accessibility | text + icon + colour, automation names, keyboard focus order, responsive chrome at 960/1280 px | app tests incl. UI snapshots |
| Licence compliance | allow-listed packages only, generated report | `tools/licence-report.ps1`, architecture tests |
| Maintainability | one responsibility per project, contracts-only DTOs, no static mutable state | architecture rules, analyzers |

Explicitly **not claimed**: a measured end-to-end performance SLA on arbitrary customer code, and coverage of
languages beyond C#, VB.NET, T-SQL, Razor/C# markup and JavaScript/TypeScript.

---

## 16. Key decisions and why (condensed ADR log)

| ID | Decision | Rationale | Alternative rejected |
| :--- | :--- | :--- | :--- |
| D1 | WPF + CommunityToolkit.Mvvm + WPF-UI | Windows-only desktop tool, MVVM, no browser dependency | Electron/WebView shell (dependency weight, FR-EXP-07) |
| D2 | Phase 1 deterministic; AI opt-in | Trust: documents must be defensible | AI-first generation |
| D3 | MSAGL placement + in-house router, with in-house Sugiyama fallback | Orthogonal guarantees MSAGL alone cannot give | Graphviz (EPL, native binaries) |
| D4 | PdfSharp/MigraDoc + OpenXML | MIT licence, no browser, full control | QuestPDF (revenue-gated), headless Chromium |
| D5 | SQL Server 2014–2022 + Azure SQL, 2014-safe `sys.*` only | Broad legacy coverage | 2016+ metadata functions |
| D6 | SQLite Fact Store | Portable single file, transactional, no server | SQL Server/embedded document store |
| D7 | One read-only gateway | Provable "no writes to the analysed DB" | Scattered queries with review |
| D8 | Roslyn syntax + custom compilation, no MSBuild workspace | Works on machines without the analysed SDK; no code execution | `MSBuildWorkspace` (executes resolvers, loads SDKs) |
| D9 | Section-level AI with citation validation | A bad section degrades alone; grounding is enforced per section | Whole-document generation |
| D10 | Fabricated-by-AI facts are never stored as `Extracted` | Precedence model stays meaningful | Storing AI output as facts |

---

## 17. Known gaps, risks and open items (honest list)

1. **Catalogue vs producer mismatch** for documents 6–9, 13, 14 (see §10.1).
2. **Resume wiring is partial.** `PipelineRunHost` comment states resume needs the engine run-state store; the
   engine and `SqliteRunStateStore` exist and are tested, but the UI path (`CanResume`) depends on in-process
   state, so a resume after an application restart is not proven end to end.
3. **Live AI verification is environment-dependent.** Local `ollama` availability and cloud keys are the user's
   responsibility; benchmark reports record "blocked by environment" rather than guessing.
4. **Layout debt is parked, not solved** for very dense graphs (`docs/progress/LAYOUT-DEBT.md`): connector
   penetration in narrow channels and shared tracks can still occur; the fallback is diagram splitting.
5. **Supplied media (OCR/vision) is review-gated**, so it never silently changes documents; this also means it
   adds no automatic content until a human confirms.
6. **Playwright-free UI testing.** UI behaviour is covered by view-model tests and snapshot PNGs, not by an
   automated click-through harness.
7. **Coverage wording is conservative by design.** A run can legitimately report `Incomplete`; treat that as
   information, not as a defect.

---

## 18. Traceability to the requirement families

| Requirement family | Implemented by | Where it is verified |
| :--- | :--- | :--- |
| FR-FACT / FR-FAC (facts, precedence, provenance) | Fact store, `EntityIdGenerator`, precedence resolver | `tests/AppBrief.Tests.Unit/FactStore` |
| FR-COV (coverage ledger, never overclaim) | `SqliteCoverageLedger`, `CoverageSummary` | coverage unit tests |
| FR-DB (catalog extraction, read-only, encrypted objects) | Database extractors, gateway | `DatabaseCatalogExtractorUnitTests`, live integration tests (Integration category) |
| FR-DGM (diagram quality, orthogonality, splitting) | Diagram engine, checkers, page planner | Golden + App diagram tests |
| FR-DOC / FR-EXP (document content and export) | Producers, writers, exporters | Document + App tests |
| FR-GEN (deliverable catalogue, per-document control) | `DeliverableCatalog`, producers | `DeliverableCatalogTests` |
| FR-PRG (progress, pause/cancel/resume, notifications) | Engine, reporter, live run screen | Pipeline + App tests |
| FR-REC (recovery, actionable diagnostics) | Run state store, classifier | Recovery/crash tests |
| FR-SEC / AT-18 (secret masking, cloud restriction) | `SecretMasker`, `CloudGuard`, DPAPI store | Security + architecture tests |
| FR-UI / UI-02..06 (four steps, accessible states, confirmations) | Shell, view models, XAML | `AppBrief.Tests.App` |
| FR-EXT (analyzer extensions) | `IAnalyzerExtension`, `AnalyzerExtensionHost` | extension host tests |
| NFR-LIC (licence policy) | allow-list, report script | `tools/licence-report.ps1` |

If a requirement is not listed here, the code does not currently prove it. Check
`docs/progress/p1-traceability.csv` before making a claim.

---

## 19. Glossary

| Term | Meaning |
| :--- | :--- |
| Fact | A single evidence-backed statement about the analysed system, stored with provenance |
| Entity | The subject of a fact (a Type, Table, Procedure, Role, …) with a stable id |
| Provenance | Where a fact came from: layer, extraction method, run version, source hash, location |
| Bundle / evidence bundle | The bounded set of facts handed to one AI section |
| Section plan | The ordered, per-section specification of how a document is produced |
| Coverage ledger | The record of everything analysed, skipped, failed, unsupported or unresolved |
| Producer | The component that turns facts into one document's files |
| Blueprint | The fixed 15-section HLD skeleton with table caps and overflow appendices |
| Pack | A named bundle of documents offered as one download (Overview, Foundation, Data, …) |
| NeedsSplit | A diagram that cannot fit legibly on one page and must be partitioned |
| Replay | Rebuilding documents from cached AI section output without calling a provider |

---

## 20. Recommended reading order for a new developer

1. This document, §3 and §5 (rules and boundaries).
2. `LLD.md` §2 (source map) and §12 (page by page).
3. `LLD.md` §13 (one run, end to end) — then set a breakpoint and follow it.
4. `docs/DEVELOPER-GUIDE.md` for commands, and `docs/progress/HOW-TO-TEST.md` for the test loop.
5. `docs/decisions.md` before proposing any technology change.
6. `AGENTS.md` before making any change at all — it contains the non-negotiable rules and the reporting format.
