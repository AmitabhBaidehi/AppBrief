# AppBrief Architecture Overview

> **Primary design documents:** [`architecture/HLD-SAD.md`](architecture/HLD-SAD.md) (high-level design and
> software architecture, end to end) and [`architecture/LLD.md`](architecture/LLD.md) (low-level design, page by
> page, type by type). This file is the short summary; those two are the handover documents.

## Project Structure and Layering

AppBrief is organized as a modular, 5-layer pipeline engine running on .NET 10. The core design ensures that extraction, storage, diagramming, document authoring, and UI remain decoupled through pure contracts.

### Projects & Responsibilities

| Project | Target | Description & Responsibilities |
| :--- | :--- | :--- |
| `AppBrief.Contracts` | `net10.0` | Pure contracts, records, enums, interfaces. Zero dependencies. |
| `AppBrief.Core` | `net10.0` | Product identity, shared helpers, baseline domain primitives. |
| `AppBrief.Security` | `net10.0` | Secret masking (`ISecretMasker`) and cloud restrictions (`ICloudGuard`). |
| `AppBrief.FactStore` | `net10.0` | Embedded SQLite storage for facts, entities, and relationships (M2). |
| `AppBrief.Pipeline` | `net10.0` | 5-layer pipeline runner, pause/resume, and progress reporting (M2). |
| `AppBrief.Extractors.Code` | `net10.0` | Roslyn & project parsers for C#, WebForms, MVC, WCF, SharePoint (M4). |
| `AppBrief.Extractors.Database` | `net10.0` | SQL Server schema & ScriptDom T-SQL parsers (M3). |
| `AppBrief.Diagrams` | `net10.0` | MSAGL / in-house Sugiyama layout and SVG/PNG renderer (M1). |
| `AppBrief.Documents` | `net10.0` | OpenXml DOCX, PdfSharp PDF, and Markdown exporters (M5). |
| `AppBrief.App` | `net10.0-windows` | Desktop presentation shell (WPF), composition root, DI container. |

---

## Allowed Dependency Directions

```
                     ┌──────────────────────┐
                     │     AppBrief.App     │ (WPF Desktop UI & Composition Root)
                     └──────────┬───────────┘
                                │ references all projects
   ┌──────────────┬─────────────┼──────────────┬──────────────┬──────────────┐
   │              │             │              │              │              │
   ▼              ▼             ▼              ▼              ▼              ▼
┌──────────────┐┌────────────┐┌────────────┐┌────────────┐┌────────────┐┌────────────┐
│FactStore (M2)││Pipeline(M2)││Extractors.*││Diagrams(M1)││Documents(M5││Security(M7)│
└──────┬───────┘└─────┬──────┘└─────┬──────┘└─────┬──────┘└─────┬──────┘└─────┬──────┘
       │              │             │             │             │             │
       ▼              ▼             ▼             ▼             ▼             ▼
   ┌─────────────────────────────────────────────────────────────────────────┐
   │                              AppBrief.Core                              │
   └────────────────────────────────────┬────────────────────────────────────┘
                                        │ references
                                        ▼
   ┌─────────────────────────────────────────────────────────────────────────┐
   │                           AppBrief.Contracts                            │
   │            (Zero project references, Zero package references)           │
   └─────────────────────────────────────────────────────────────────────────┘
```

---

## Pipeline Layers (L0 to L4)

| Layer | Name | Execution Model | Assigned Projects |
| :--- | :--- | :--- | :--- |
| **L0** | Inventory | Deterministic discovery of projects, files, and database objects. | `AppBrief.Extractors.*` |
| **L1** | Fact Extraction | Ingestion into SQLite Fact Store with stable Entity IDs and source hashes. | `AppBrief.Extractors.*`, `AppBrief.FactStore` |
| **L2** | Analysis | Deterministic graph building (call graphs, CRUD matrix, layers, rules). | `AppBrief.Pipeline`, `AppBrief.FactStore` |
| **L3** | Writing | Narrative generation (AI router in Phase 2; Phase 1 deterministic catalogs). | `AppBrief.Pipeline`, `AppBrief.Documents` |
| **L4** | Verification | Grounding checks, secret masking, fact verification, quality score. | `AppBrief.Security`, `AppBrief.Pipeline` |

---

## Architecture Rules Enforced by Tests

1. `AppBrief.Contracts` has 0 project references and 0 package references.
2. No project except `AppBrief.App` references WPF, PresentationFramework, WindowsBase, or WebView2.
3. `Extractors.*` never reference each other, `FactStore`, `Pipeline`, `Diagrams`, or `Documents`.
4. `Diagrams` and `Documents` never reference each other or `Extractors.*`.
5. Non-test projects never reference testing frameworks (`NUnit`).
6. Centralized branding: the literal product name is restricted to `ProductIdentity` and allowed metadata.
