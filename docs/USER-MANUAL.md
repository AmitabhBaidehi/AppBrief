# AppBrief — User Manual

**Tagline:** *Discover. Understand. Document.*  
**Platform:** Windows 10 / 11 (64-bit Desktop Application)

---

## 1. What Is AppBrief?

AppBrief is a standalone, offline-first desktop application that analyses an existing software application's **source code**, **SQL Server database**, and **supplied project documents**, and produces a complete, evidence-backed technical documentation pack with visual architecture and database diagrams.

### Key Guarantees
- **Read-only on your assets:** AppBrief never modifies your source code folder and never alters your database.
- **No fabricated facts:** Every technical statement is grounded in extracted code or database evidence. Missing or uncertain items are clearly marked **Inferred** or **Needs review**.
- **Works offline or with AI:** Core inventory, database documentation, code structure, security catalog, rules, data flows, traceability, and all 22 diagrams are generated **without any AI**. Local AI (Ollama) or optional cloud AI enriches narrative sections in Project Overview, SRS, HLD, and LLD.

---

## 2. System Requirements

- **OS:** Windows 10 or Windows 11 (64-bit)
- **Database (optional):** SQL Server (Windows Authentication or SQL Authentication with read-only metadata permissions), or offline `.sql` / `.dacpac` schema files
- **Local AI (optional, offline):** [Ollama](https://ollama.com) running locally (default `http://localhost:11434`)
  - *Recommended for 12 GB VRAM GPUs:* `qwen2.5-coder:14b` or `qwen2.5:14b` (non-reasoning Q4 models)
- **Cloud AI (optional):** Gemini (`gemini-2.5-flash` recommended), Groq, NVIDIA, OpenRouter, or any OpenAI-compatible HTTPS endpoint

---

## 3. Quick Start (First Run in 5 Steps)

1. **Launch AppBrief** (`AppBrief.App.exe`, or install per-user via `tools\publish-per-user.ps1` without admin rights).
2. **Inputs Screen:**
   - Enter a **Project Name** and choose a **Workspace Folder** (all extracted data, logs, and generated outputs live here).
   - Pick your **Source Code Root Folder** (AppBrief immediately scans project, file, and line counts).
   - *(Optional)* Enter your **SQL Server** and **Database** details and click **Test connection**.
   - *(Optional)* Drag & drop up to **15 supplied files** (requirements, test sheets, flow diagrams, notes, or images).
3. **Analysis Plan Screen:**
   - Review which documents and diagrams are ready (`D = Document`, `G = Diagram`), uncheck any you do not need, and click **Run**.
4. **Live Run Screen:**
   - Watch real-time progress across stages, filter logs by stage/severity, **Pause / Resume / Cancel** safely, or watch documents appear as soon as they finish.
5. **Documents Screen:**
   - Browse generated documents and diagrams, zoom diagrams, search extracted facts, add reviewer comments, lock manual edits, and export as **DOCX**, **PDF**, **Markdown**, **Excel** (Traceability Matrix), or **ZIP Packs**.

---

## 4. Screen-by-Screen Guide

### 4.1 Inputs Screen
- **Source Code:** Supports C# (`.cs` / `.csproj`), VB.NET (`.vb` / `.vbproj`), ASP.NET WebForms (`.aspx`, `.ascx`, `.master`, `.ashx`, `.asmx`), ASP.NET MVC & Core, WCF/Web API, SharePoint 2016 manifests/code, and JavaScript/TypeScript. Default exclusions (`bin`, `obj`, `.git`, `packages`, `node_modules`) are editable.
- **Database:** Connects read-only (`ReadOnlyQueryGateway`). Row data is never read—only schema metadata (tables, columns, keys, indexes, views, procedures, functions, triggers).
- **Supplied Documents (0–15 files):**
  - **Accepted formats:** `.md`, `.txt`, `.docx`, `.xlsx`, `.pptx`, `.pdf`, `.vsdx`, `.drawio`, `.png`, `.jpg`
  - **Legacy `.doc` / `.vsd`:** Convert to `.docx` / `.vsdx` before importing.
  - **Images / Scanned PDFs:** Flagged as `Needs review` (`Low confidence`) and queued for explicit user confirmation before entering requirements.

### 4.2 Analysis Plan Screen
- Shows input readiness, checklist status, AI provider summary, and selectable **Documents** and **Diagrams**.
- Clicking **Run** starts the multi-stage analysis.

### 4.3 Live Run Screen
- **Progress & Counters:** Shows overall percentage, elapsed time, estimated remaining time, and active stage.
- **Pause / Resume / Cancel:** Runs are checkpointed in the workspace; cancelling keeps completed outputs intact.
- **Activity Log:** Filterable by stage and severity. Every masked log entry is automatically saved to `<Workspace>\logs\run.log`.
- **Scout Companion:** Click the floating Scout mascot for status tips or hide it; when hidden, restore it anytime using the **Scout icon button** next to the **Settings** gear icon in the top-right header.

### 4.4 Documents Screen
- **Left Tree:** Groups generated **Documents (`D01`–`D10`, `DOC-06..14`)** and **Diagrams (`G01`–`G05`)**.
- **Center Viewer (`Preview` / `Sources` / `Revision history`):**
  - **Preview:** View rendered documents and zoomable diagrams.
  - **Sources:** Inspect fact citations and run **Search facts** across extracted symbols, tables, rules, and requirements.
  - **Revision history:** Add **Reviewer comments** and refresh **Run history**.
- **Top Actions:**
  - **Lock edit:** Locks manual edits so future re-runs do not overwrite your changes.
  - **Copy Markdown / Download / Export Excel:** Export individual documents or the Traceability Matrix (`.xlsx` / `.csv`).
- **Right Deliverables Panel:** Shows planned deliverables (`D = Document · G = Diagram`), status chips, and **Generate AI documents** trigger.

### 4.5 Settings Screen
- **Processing & Privacy:**
  - Switch between **Offline / Local only** and **Cloud allowed** (requires explicit consent).
  - **Use saved results only (Replay):** Reuses cached AI results with zero network calls.
  - **Dark mode:** Dark UI theme (exported DOCX/PDF always use the clean light paper theme).
  - **Export / Import Profile:** Save or load `branding-profile.json` settings across machines.
- **Language Model:**
  - Select **Ollama (Local)** or a cloud provider (`Gemini`, `Groq`, `NVIDIA`, `OpenRouter`, etc.).
  - **Server URL (Ollama / Local):** Edit URL directly (default `http://localhost:11434`) and click the sync icon to test connection and load all installed models.
  - **API Keys:** Stored encrypted per-user with Windows DPAPI—never written in plain text to logs or exports.

---

## 5. Complete Deliverable Catalog (16 Documents & 22 Diagrams)

### 16 Generated Documents
| # | Document | Generation Method |
|---|---|---|
| 1 | Inventory and Technology Stack | Deterministic |
| 2 | Database Documentation (with ERDs) | Deterministic (+ optional AI descriptions) |
| 3 | Code Structure and Architecture | Deterministic |
| 4 | Interfaces, APIs and Integrations | Deterministic (+ AI narrative) |
| 5 | Roles and Security | Deterministic |
| 6 | Feature Catalog and Navigation | Deterministic |
| 7 | Business Rules and Validation Catalog | Deterministic |
| 8 | Data Flow (CRUD Matrix & DFDs) | Deterministic |
| 9 | Business Process Flows (with Drift) | Deterministic |
| 10 | Reverse-engineered SRS | AI-assisted + Deterministic fallback + Embedded Diagrams |
| 11 | High-Level Design (HLD / SAD) | AI-assisted + Deterministic fallback + Embedded Diagrams |
| 12 | Low-Level Design (LLD) | AI-assisted + Deterministic fallback + Embedded Diagrams |
| 13 | Test Documentation | Deterministic (derived test cases) |
| 14 | Traceability Matrix and Drift Report | Deterministic |
| 15 | Gaps, Risks and Open Questions | Deterministic |
| 16 | Project Overview (Executive Summary) | AI-assisted + Deterministic fallback + Embedded Diagrams |

### 22 Generated Diagrams (SVG, High-DPI PNG, and Editable `.drawio`)
Project Dependency, Technology Stack Map, ERD Overview, ERD by Subject Area, Database Object Dependency, Layer Architecture, Module Map, System Context, Container View, Deployment View, Feature Tree, Screen Navigation, Use Case Diagram, State Diagram, Data Flow Diagram (DFD), Business Process Flow (As-Implemented), Class Diagram, Sequence Diagram, Logic Flowchart, As-Designed Flow, Drift Comparison, and Traceability View.

---

## 6. Confidence Labels & Troubleshooting

- **Confirmed:** Directly observed in code, configuration, database metadata, or confirmed by matching supplied tests/docs.
- **Inferred:** Derived by static analysis or AI narrative grounded in extracted evidence; recommended for lead review.
- **Needs review:** Low-confidence OCR/image proposals, unresolved references, or conflicts between supplied docs and code.

### Common Tips
- **Slow local GPU (12 GB VRAM):** Use `qwen2.5-coder:14b` or `qwen2.5:14b`. Avoid `-reasoning` models on slow GPUs. AppBrief automatically caps Ollama context (`8192–12288`) and uses a 10-minute timeout so runs do not loop.
- **Cloud provider 503 / rate limits:** Use stable GA models such as `gemini-2.5-flash` instead of `-preview` models. If all providers fail repeatedly, AppBrief automatically falls back to deterministic fact-backed sections so your documents still finish cleanly.
