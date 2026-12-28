# AppBrief

**Discover. Understand. Document.**

AppBrief is an offline-first .NET 10 desktop application (WPF) that reverse-engineers existing .NET applications and SQL Server databases into an evidence-backed documentation pack (DOCX, PDF, Markdown, Excel, and diagrams).

---

## Overview & Problem Statement

Legacy and enterprise .NET systems often outlive their original documentation—or never had any. Onboarding new engineers, planning migrations, or conducting architecture and security reviews requires manually reading hundreds of files, stored procedures, and configuration files.

AppBrief solves this by running a deterministic, multi-layer static analysis pipeline over your source code and SQL Server schema, storing every discovered entity, relationship, and provenance record in a local SQLite Fact Store, and generating structured deliverables with optional local (Ollama) or cloud AI narrative enrichment.

---

## Key Features (Verified Implementations)

- **Multi-Layer Static Analysis Pipeline (`L0`–`L4`):**
  - **L0 Inventory:** Discovers `.NET` projects, source files, lines of code, NuGet packages, and SQL Server database objects.
  - **L1 Extraction:** Syntax-first C# and VB.NET extraction via Roslyn (`CSharpSyntaxExtractor`, `VbNetSyntaxExtractor`, `SemanticCallGraphResolver`), WebForms/MVC/SharePoint/WCF/JS-TS scanners, and read-only SQL Server catalog + ScriptDom T-SQL parsing (`TSqlModuleParser`, `ColumnLineageExtractor`, `OfflineSqlSchemaParser` for `.sql`/`.dacpac`).
  - **L2 Analysis:** Deterministic layer classification, feature grouping, business rule extraction, CRUD matrix, drift analysis (`DriftAnalyzer`), run comparison (`RunComparisonService`), and traceability matrix (`TraceabilityMatrixBuilder`).
  - **L3 Writing:** Generates deliverables in `.docx` (DocumentFormat.OpenXml), `.pdf` (PdfSharp/MigraDoc), `.md`, `.xlsx`, and `.svg`/`.png`/`.drawio` diagrams (MSAGL + SkiaSharp).
  - **L4 Verification:** Citation validation, document quality gates (`DocumentQualityGateEvaluator`), prompt safety fencing, and secret masking (`SecretMasker`).
- **Evidence-Backed Fact Store:** Embedded SQLite (`facts.db`) stores all extracted facts, entities, relationships, and coverage ledgers with source provenance.
- **Security & Privacy First:**
  - Read-only SQL access via `ReadOnlyQueryGateway`.
  - DPAPI-encrypted local secret storage (`DpapiSecureSecretStore`) and `SecretMasker` to prevent secrets from entering logs, prompts, or generated documents.
  - Works completely offline in deterministic mode without any AI provider.
- **Flexible AI Provider Routing & Local Ollama Support:**
  - `AiProviderRouter` supports health tracking, per-provider cooldowns, rate-limit `Retry-After` pacing, structured-output JSON validation with repair, and automatic failover.
  - Fast fallback guard: if configured AI providers fail repeatedly, narrative sections automatically fall back to deterministic extracted facts so runs never hang.

---

## Technology Stack & Architecture

- **Runtime & SDK:** .NET 10 (`net10.0` / `net10.0-windows`), `global.json` pinned to SDK `10.0.404`
- **Desktop UI:** WPF + `CommunityToolkit.Mvvm` + `WPF-UI`
- **Code Analysis:** Roslyn (`Microsoft.CodeAnalysis.CSharp`, syntax-first, no `MSBuildWorkspace`)
- **Database Analysis:** `Microsoft.Data.SqlClient` (read-only) + `Microsoft.SqlServer.TransactSql.ScriptDom`
- **Storage:** Embedded SQLite (`Microsoft.Data.Sqlite`)
- **Diagrams:** `Microsoft.Msagl` + `SkiaSharp` (SVG/PNG/Draw.io)
- **Document Export:** `DocumentFormat.OpenXml` (DOCX), `PDFsharp-MigraDoc` (PDF), Markdown
- **Testing:** `NUnit`, `NetArchTest.Rules` (enforces project dependency boundaries)

### Architecture Diagram

```mermaid
flowchart TB
    UI["AppBrief.App (WPF Shell & Composition Root)"]
    UI --> Pipe["AppBrief.Pipeline (L0-L4 Engine)"]
    UI --> Docs["AppBrief.Documents (DOCX / PDF / MD)"]
    UI --> Diag["AppBrief.Diagrams (MSAGL / SkiaSharp)"]
    UI --> FS["AppBrief.FactStore (SQLite)"]
    UI --> ExtCode["AppBrief.Extractors.Code (Roslyn)"]
    UI --> ExtDb["AppBrief.Extractors.Database (SqlClient / ScriptDom)"]
    UI --> Sec["AppBrief.Security (DPAPI / SecretMasker)"]

    Pipe --> Core["AppBrief.Core (AI Router, Providers, Workspace)"]
    Docs --> Core
    Diag --> Core
    FS --> Core
    ExtCode --> Core
    ExtDb --> Core
    Sec --> Core

    Core --> Contracts["AppBrief.Contracts (Zero Dependencies)"]
```

---

## Solution & Project Structure

```text
AppBrief.slnx
├── src/
│   ├── AppBrief.App/                  # WPF desktop application & DI composition root
│   ├── AppBrief.Contracts/            # Pure DTOs, interfaces, deliverable catalog (zero dependencies)
│   ├── AppBrief.Core/                 # AI provider router, Ollama/OpenAI-compatible clients, workspace services
│   ├── AppBrief.Diagrams/             # MSAGL / layered layout engine, SVG/PNG/Draw.io renderers
│   ├── AppBrief.Documents/            # DOCX, PDF, Markdown, Excel, and ZIP pack exporters
│   ├── AppBrief.Extractors.Code/      # Roslyn C#/VB.NET, WebForms, MVC, SharePoint, WCF, JS/TS extractors
│   ├── AppBrief.Extractors.Database/  # ReadOnlyQueryGateway, SQL Server catalog & ScriptDom T-SQL parsers
│   ├── AppBrief.FactStore/            # Embedded SQLite fact store, coverage ledgers, run state
│   ├── AppBrief.Pipeline/             # 5-layer pipeline engine, pause/cancel/resume, progress reporting
│   └── AppBrief.Security/             # DPAPI secret store and SecretMasker
├── tests/
│   ├── AppBrief.Tests.App/            # End-to-end & UI ViewModel tests
│   ├── AppBrief.Tests.Architecture/   # NetArchTest dependency & branding invariant tests
│   ├── AppBrief.Tests.Golden/         # Golden layout & diagram regression tests
│   └── AppBrief.Tests.Unit/           # Unit tests for extractors, providers, documents, fact store
└── tools/
    └── AppBrief.ProviderCheck/        # CLI utility for checking AI provider connectivity
```

---

## Installation & Setup

### Prerequisites
- **Windows** (required for `net10.0-windows` WPF UI and DPAPI)
- **.NET 10 SDK** (`10.0.404` or compatible `latestPatch` per `global.json`)
- *(Optional)* **Ollama** running locally on `http://localhost:11434` for local AI narrative generation
- *(Optional)* **SQL Server** (read-only access) or `.sql`/`.dacpac` files for database analysis

### Clone & Restore

```powershell
git clone https://github.com/AmitabhBaidehi/AppBrief.git
cd AppBrief
dotnet restore AppBrief.slnx
```

---

## Build & Run Instructions

### Build (Release)

```powershell
dotnet build AppBrief.slnx -c Release
```

### Run the Desktop Application

```powershell
dotnet run --project src/AppBrief.App/AppBrief.App.csproj -c Release
```

### Run Automated Tests

```powershell
# Fast development loop (excludes Slow and Integration tests)
dotnet test AppBrief.slnx -c Release --no-build --filter "Category!=Slow&Category!=Integration"

# Full test suite
dotnet test AppBrief.slnx -c Release
```

---

## Configuration & AI Provider Setup

AppBrief uses `appbrief.providers.json` as the provider configuration template. Cloud providers use environment variables for API keys—never commit keys to source control.

Supported provider entries in `appbrief.providers.json`:
- `ollama` (`http://localhost:11434`, local, no API key required)
- `gemini` (`GEMINI_API_KEY`)
- `groq` (`GROQ_API_KEY`)
- `openrouter` (`OPENROUTER_API_KEY`)
- `nvidia` (`NVIDIA_API_KEY`)
- `mock` (`http://mock.local`, deterministic scripted mock for offline testing)

---

## Local AI / Ollama Integration

AppBrief includes first-class local AI support via `OllamaProvider`:
- Connects to `http://localhost:11434` by default (configurable in `appbrief.providers.json`).
- Caps `num_ctx` (`Math.Clamp(Math.Max(MaxInputTokens, 4096) + MaxOutputTokens, 8192, 12288)`) so 14B-class models fit within 12 GB VRAM without CPU spill.
- Uses a 10-minute `HttpClient.Timeout` in `PipelineRunHost` to accommodate slower local inference.
- Automatically falls back to deterministic fact-based output if Ollama is unavailable or fails consecutively.

---

## Supported Project Types & Analysis Capabilities

- **.NET / C# & VB.NET:** Solutions, `.csproj`/`.vbproj`, class hierarchies, call graphs, layers, and code patterns.
- **Web & Enterprise Frameworks:** ASP.NET WebForms (`.aspx`/`.ascx` markup + code-behind), ASP.NET MVC/Core, WCF/ASMX web services, SharePoint solutions, and JS/TS frontends.
- **SQL Server:** Live read-only catalog inspection (`ReadOnlyQueryGateway`) and offline `.sql` / `.dacpac` schema parsing via `Microsoft.SqlServer.TransactSql.ScriptDom`, including stored procedures, views, triggers, and column lineage.
- **Supplied Documentation:** Ingests existing `.md`, `.txt`, `.docx`, `.xlsx`, `.pptx`, `.pdf`, `.vsdx`, and `.drawio` files as supplementary context.

---

## Screenshots

> *Screenshots are not yet included in this repository. Placeholder slots are reserved below for upcoming UI captures.*

- `[Placeholder: Inputs & Workspace Configuration View]`
- `[Placeholder: Live Pipeline Run View]`
- `[Placeholder: Generated Documents & Preview View]`

---

## Roadmap & Known Limitations

See [docs/ROADMAP.md](docs/ROADMAP.md) for full details. Key current limitations:
- **Windows-only UI:** `AppBrief.App` targets `net10.0-windows` (WPF).
- **Deliverable catalog vs. producer coverage:** Some cataloged deliverables are deterministic exporters while others are AI-assisted; see `docs/ROADMAP.md` for current status.
- **Resume-after-restart:** Pipeline pause/cancel/resume is implemented in `PipelineEngine`, though full end-to-end resume-after-process-restart is not yet proven across all stages.

---

## Contributing

1. Follow the strict dependency rules enforced by `AppBrief.Tests.Architecture` (e.g., `Microsoft.Data.SqlClient` only in `AppBrief.Extractors.Database`; Roslyn only in `AppBrief.Extractors.Code`).
2. Ensure `dotnet build AppBrief.slnx -c Release` passes with **0 warnings** (`TreatWarningsAsErrors` is enabled).
3. Run the fast test suite (`Category!=Slow&Category!=Integration`) before opening a pull request.
4. Never commit API keys, local `.db`/`.sqlite` files, or client-specific source/output data.

---

## Suggested GitHub Topics

`dotnet`, `csharp`, `wpf`, `roslyn`, `sql-server`, `sqlite`, `ollama`, `static-analysis`, `documentation-generator`, `architecture-diagrams`, `offline-first`, `legacy-modernization`

## License

> **License Pending:** No `LICENSE` file is currently present in this repository. Please contact the repository owner or check back for the selected open-source or commercial license.
