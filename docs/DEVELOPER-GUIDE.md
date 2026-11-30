# AppBrief — Developer Guide

**Stack:** .NET 10 (LTS) · WPF + CommunityToolkit.Mvvm + WPF-UI · Roslyn · Microsoft ScriptDom · SQLite · MSAGL · SkiaSharp · DocumentFormat.OpenXml · PdfSharp/MigraDoc · NUnit

---

## 1. Solution Architecture & Dependency Invariants

`AppBrief.slnx` enforces strict layered boundaries verified automatically by `tests\AppBrief.Tests.Architecture`:

| Project | Responsibility | Key Dependencies / Rules |
|---|---|---|
| `AppBrief.Contracts` | Shared DTOs, interfaces, deliverable catalog (`DeliverableCatalog`, `DeliverablePlanDefaults`), `IAnalyzerExtension` | Zero project dependencies |
| `AppBrief.Security` | DPAPI secret storage (`DpapiSecureSecretStore`), `SecretMasker` | Contracts only |
| `AppBrief.Core` | `ProductIdentity` (single source of brand truth), AI router & providers (`AiProviderRouter`, `OllamaProvider`, `OpenAiCompatibleProvider`), `PromptSafetyFencing`, `AnalyzerExtensionHost`, `RunComparisonService`, `HumanCorrectionService`, `WorkspaceService` | No Roslyn / no SqlClient |
| `AppBrief.FactStore` | `SqliteFactStore`, `SqliteCoverageLedger`, `SqliteEntityCoverageLedger`, `SqliteRunStateStore` | SQLite (`Pooling=False` on persistent run-state connection) |
| `AppBrief.Pipeline` | `PipelineEngine`, `RunPlanBuilder`, parallel step execution, pause/cancel/resume | Contracts, Core |
| `AppBrief.Extractors.Code` | `SourceInventoryScanner`, `CSharpSyntaxExtractor`, `VbNetSyntaxExtractor`, `SemanticCallGraphResolver`, `L2CodePatternsExtractor`, `JsTsExtractor`, `MvcCoreExtractor`, `SharePointExtractor`, `WebFormsMarkupScanner`, `WebServicesExtractor` | Roslyn syntax + `CSharpCompilation` (`SemanticModel`) — **no `MSBuildWorkspace`** |
| `AppBrief.Extractors.Database` | `ReadOnlyQueryGateway`, `SqlServerCatalogDataSource`, `TSqlModuleParser`, `ColumnLineageExtractor`, `OfflineSqlSchemaParser` (`.sql`/`.dacpac`), `SubjectAreaClusterer` | `Microsoft.Data.SqlClient` + `Microsoft.SqlServer.TransactSql.ScriptDom` isolated here |
| `AppBrief.Diagrams` | `LayoutOrchestrator` (`MsaglLayoutEngine` + `LayeredLayoutEngine` fallback), `DiagramChecker`, `SvgRenderer`, `PngRenderer`, `DrawIoExporter` | SkiaSharp, MSAGL (MIT) |
| `AppBrief.Documents` | 16 document producers/generators, `Phase2DiagramBuilder`, `Phase3DiagramBuilder`, `RecoveryDiagramBuilder`, `SuppliedDocumentParser`, `SuppliedMediaIngestionService`, `DriftAnalyzer`, `TraceabilityMatrixBuilder`, `DocumentQualityGateEvaluator`, `DocxDocumentWriter`, `PdfDocumentWriter`, `MarkdownDocumentWriter`, `ExcelWorkbookExporter`, `ZipPackExporter` | OpenXML, PdfSharp/MigraDoc |
| `AppBrief.App` | WPF desktop shell, `CompositionRoot`, `PipelineRunHost`, ViewModels, Views, `DocumentWorkspaceTools`, `WindowsToastNotificationService` | Wires all stages & UI |

### Standing Architecture Rules (`AGENTS.md`)
- `Microsoft.Data.SqlClient` is permitted **only** in `AppBrief.Extractors.Database`.
- Roslyn (`Microsoft.CodeAnalysis`) is permitted **only** in `AppBrief.Extractors.Code` (syntax-first; no `MSBuildWorkspace`).
- `"AppBrief"` string literals in `src\` are restricted to `ProductIdentity.cs` (enforced by `CentralizedBrandingTests`).
- Strict Roslyn analyzers (`TreatWarningsAsErrors = true`, `CA1307`, `CA1308`, `CA1827`, `CA1861`, `CA2213`, nullable enabled).
- Permissive dependency licences only (MIT / BSD / Apache 2.0), checked via `tools\licence-report.ps1` and `tools\licence-allowlist.json`.

---

## 2. Five-Layer Pipeline (`L0`–`L4`)

1. **`L0` Inventory:** `CodeInventoryStage`, `SqlServerCatalogDataSource` / `OfflineSqlSchemaParser` enumerate projects, files, LOC, packages, and DB objects.
2. **`L1` Extraction:**
   - Code: parallel C# (`CSharpSyntaxExtractor` + `SemanticCallGraphResolver`) & VB.NET (`VbNetSyntaxExtractor`) + WebForms/MVC/SharePoint/WCF/JS-TS into `facts.db`.
   - Database: read-only catalog + `TSqlModuleParser` + `ColumnLineageExtractor` (ScriptDom).
   - Supplied Docs: `SuppliedDocumentParsingStage` -> `SuppliedDocumentParser` (`.md`, `.txt`, `.docx`, `.xlsx`, `.pptx`, `.pdf` text via PdfSharp `ContentReader`, `.vsdx`, `.drawio`) + `SuppliedMediaIngestionService` (`WindowsOcrEngine` + `ProviderVisionDiagramExtractor` -> `media-review-queue.jsonl`).
3. **`L2` Analysis:** Deterministic layer classification, feature grouping, business rules, CRUD matrix, `DriftAnalyzer`, `RunComparisonService` (`run-comparison.json`), and `TraceabilityMatrixBuilder`.
4. **`L3` Writing:**
   - `DocumentWritingStage`: runs `ExporterDocumentProducer` (`1..9`, `13..15`), `ProjectOverviewDocumentProducer` (`16`), and `MultiSectionAiDocumentProducer` (`10`, `11`, `12`) -> outputs `.docx`, `.pdf`, `.md`, and `DOC-XX-quality.json`.
   - `DiagramWritingStage`: builds & exports 22 diagrams (`.svg`, `.png`, `.drawio`) via `DiagramArtifactService`.
5. **`L4` Verification:** `CitationValidator`, `DocumentQualityGateEvaluator`, `PromptSafetyFencing.ContainsDisallowedText`, `SecretMasker`, and `DocxValidator`.

---

## 3. AI Router & Resilience Design

- **`AiProviderRouter`:** Health tracking, per-provider cooldowns, rate-limit `Retry-After` pacing, structured-output JSON validation + 1 repair attempt, and automatic failover across configured providers.
- **`OpenAiCompatibleProvider`:** Parses `message.content` and falls back to `message.reasoning_content` for reasoning models.
- **`OllamaProvider`:** Caps default `num_ctx` to `Math.Clamp(Math.Max(_profile.MaxInputTokens, 4096) + request.MaxOutputTokens, 8192, 12288)` so 14B models fit within 12 GB VRAM without CPU spill; `PipelineRunHost` uses a 10-minute `HttpClient.Timeout` for slow local models.
- **Fast Fallback Guard:** In `MultiSectionAiDocumentProducer`, if `consecutiveProviderFailures >= 2` or the shared router reports `SucceededRequests == 0 && FailedRequests >= 3`, remaining sections immediately use deterministic extracted facts so runs never hang.

---

## 4. Workspace Persistence Layout

Inside each `<WorkspaceFolder>`:
- `appbrief.json` — project configuration, supplied doc metadata, AI settings
- `facts.db` — SQLite Fact Store (entities, relationships, provenance, hashes)
- `coverage.db` / `entity-coverage.db` — coverage ledger & per-document entity mentions
- `run-state.db` — checkpointed pipeline state (`Pooling=False`)
- `outputs/1.0/` — generated `.docx`, `.pdf`, `.md`, `.svg`, `.png`, `.drawio`, `DOC-XX-quality.json`, `documents.index.json`
- `logs/run.log` — masked structured run logs (written asynchronously off the UI thread)
- `run-history.json`, `run-comparison.json`, `last-run-facts.json`, `audit-log.jsonl`, `review-comments.json`, `section-locks.json`, `media-review-queue.jsonl`

---

## 5. Extensibility Contracts

- **Analyzer Plug-ins (`FR-EXT-01`):** Implement `IAnalyzerExtension` (`AppBrief.Contracts.Extensions`) and register with `AnalyzerExtensionHost` (`AppBrief.Core.Extensions`). `AnalyzerExtensionHost` enforces `MinHostVersion <= HostVersion` and isolates runtime exceptions per extension.
- **OCR & Vision (`FR-DOC-05`, `FR-DOC-08`):** Implement `IOcrEngine` / `IVisionDiagramExtractor` and pass to `SuppliedMediaIngestionService`. All proposals enter `SuppliedMediaReviewGate` as `Confidence.NeedsReview` (`IsConfirmedByUser = false`).
- **Desktop Notifications (`FR-PRG-08`):** Implement `IUserNotificationService` (default: `WindowsToastNotificationService`, auto-suppressed under NUnit).
- **CLI Launch (`FR-INT-03`):** `AppBrief.App.exe --project "<workspace>" --source "<sourceRoot>"`.

---

## 6. Build, Test, Security & Publish Commands

```powershell
# 1. Release build (0 warnings enforced)
dotnet build AppBrief.slnx -c Release

# 2. Fast suites (Architecture + Golden + Unit + App)
dotnet test AppBrief.slnx -c Release --no-build --filter "Category!=Slow&Category!=Integration"

# 3. Slow suites (UI DPI snapshots, diagram compaction/25-node benchmarks, 500k LOC scale test)
dotnet test AppBrief.slnx -c Release --no-build --filter "Category=Slow"

# 4. LocalDB end-to-end combined integration test (16 docs + db500 ERDs)
dotnet test tests\AppBrief.Tests.App\AppBrief.Tests.App.csproj -c Release --no-build --filter "FullyQualifiedName~Gate1CombinedRunIntegrationTests"

# 5. Transitive NuGet vulnerability scan
dotnet list AppBrief.slnx package --vulnerable --include-transitive

# 6. Per-user self-contained win-x64 install & clean uninstall (preserves workspaces)
powershell -ExecutionPolicy Bypass -File tools\publish-per-user.ps1
powershell -ExecutionPolicy Bypass -File tools\uninstall-per-user.ps1
```
