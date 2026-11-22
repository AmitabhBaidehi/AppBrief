# Product Decisions for AppBrief (Phase 1 / M0)

## D1: UI Architecture
- UI Framework: WPF on .NET 10 + CommunityToolkit.Mvvm (WPF-UI added in M6).
- Document Viewer: Microsoft.Web.WebView2 will be used strictly for the Documents viewer behind the `IDocumentViewer` interface.
- Isolation: Exporters, extractors, and diagram code must never depend on WebView2 or any WPF/System.Windows types (FR-EXP-07).
- Mascot: Pure native XAML paths and Storyboards (Section 17.3); no WebView2 or external raster/animation assets.

## D2: Deterministic Phase 1 & Cloud Restrictions
- Phase 1 is strictly deterministic. No AI provider code or models are loaded or invoked.
- `ICloudGuard` contract and a per-project cloud-restriction flag are enforced (FR-SEC-01/02, AT-18).
- Cloud is disabled by default.

## D3: Diagram Layout Engine
- Abstraction: `ILayoutEngine` interface.
- Primary: MSAGL (MIT License).
- Fallback: In-house layered (Sugiyama) engine (layering, barycenter crossing reduction, orthogonal routing).
- Rejected: Graphviz (EPL license, native binaries conflict with NFR-LIC-01 and self-contained deployment).

## D4: Document & PDF Export Engine
- PDF: PdfSharp + MigraDoc 6.2.x (MIT) behind `IPdfExporter`.
- Word: DocumentFormat.OpenXml (MIT/Apache) for DOCX.
- Rejected: QuestPDF (revenue-gated Community License v3.0 conflicts with NFR-LIC-01).
- Rejected: Chromium/headless HTML-to-PDF (violates FR-EXP-07 browser dependency rule and self-contained deployment).

## D5: Database Support (SQL Server)
- Target: SQL Server 2014 through 2022 + Azure SQL DB.
- Authentication: Windows and SQL authentication.
- Metadata: Catalog queries restricted to 2014-safe `sys.*` views only (no 2016+ specific metadata functions).
- T-SQL Parsing: Microsoft.SqlServer.DacFx ScriptDom.

## D6: SRS Conflict Resolutions
- Cloud restriction: FR-SEC-01/02 and AT-18 (Must, P1) override FR-SET-09 (Could, P3). Cloud default is off.
- `.drawio` support: Reading is Should P3 (FR-DOC-07), export is P2, and `.drawio` is explicitly recognized in accepted format policies.

## D7: Diagram Layout Architecture & Hybrid Strategy (M1c Sign-off)
- **Primary Layout Strategy:** Hybrid `MsaglPlacementEngine` (MSAGL for node position hierarchy; all edge routes computed by in-house `ObstacleAwareRouter`).
- **Container / Band Strategy:** In-house `BandLayoutPhase` + `ObstacleAwareRouter` with side-boundary entry ports to avoid crossing group title bars.
- **Pure 90° Manhattan Orthogonal Guarantee:** Pure horizontal/vertical segments only (`CHK-05`), zero connectors cutting through node interiors (`CHK-08`), zero connectors crossing group title bars (`CHK-10`).
- **Page Planning & Large Diagrams:** `PagePlanner` targets A4 Landscape (257mm) or WIDE (380mm). If effective text size drops below 9.0 pt on WIDE (e.g. dense ERD or stress graphs), the diagram is marked `NeedsSplit = true` (FR-DGM-05) without triggering false geometry failures.
- **Font Assets:** Segoe UI completely purged from repository and history. Open-source SIL OFL 1.1 fonts (Inter and Source Serif 4) used exclusively. Verified by automated gate script `tools/check-no-proprietary-fonts.ps1`.

## D8: Matrix & Benchmark Reporting Tooling
- The matrix and baseline report generator is implemented as a Python script (`tools/generate-m1e-matrix.py`), functioning as a developer-time verification tool only. It will be ported to C# during Milestone M5 / tooling consolidation.

## Phase 1 Milestone Roadmap
- M0: Solution scaffold, contracts, architecture tests, license report, central identity (current).
- M1: Layout spike (FR-DGM-12) with six reference diagrams decision memo.
- M2: Fact Store (SQLite) + pipeline engine (pause/cancel/resume, atomic writes, AT-05).
- M3: DB extractor + ScriptDom + ERD + data dictionary + golden DB (AT-02, AT-19).
- M4: Code extractor (Projects, C# Roslyn, WebForms, MVC/Core, ASMX/WCF, SharePoint) (AT-01).
- M5: Document engine (DOCX, PDF, Markdown) + ZIP packs (AT-03, AT-24).
- M6: UI shell (4 screens), live progress, MascotService (UI tests).
- M7: Hardening: secrets masking, offline verification, coverage report, Gaps document (AT-06, AT-07, AT-20, AT-25).

## Approved Packages and Justifications
- `CommunityToolkit.Mvvm` (8.4.0) - MIT: Standard modern MVVM pattern for WPF.
- `Microsoft.Extensions.DependencyInjection` (10.0.0) - MIT: Composition root IoC container for WPF desktop app.
- `NetArchTest.Rules` (1.3.2) - MIT: Architecture test runner enforcing layer isolation.
- `NUnit` (4.3.2) & `NUnit3TestAdapter` (5.0.0) - MIT: Standard unit testing framework.
- `Microsoft.NET.Test.Sdk` (17.13.0) - Microsoft Software License (Standard test harness dependency).
- `Microsoft.Msagl` (1.1.6) - MIT: Core MSAGL graph layout and Sugiyama layered geometry engine.
- `Microsoft.Msagl.Drawing` (1.1.6) - MIT: MSAGL drawing data structures (no UI/GDI dependencies).
- `SkiaSharp` (2.88.9) - MIT: High-performance 2D vector drawing, text measurement, and PNG rasterizer.
- `SkiaSharp.NativeAssets.Win32` (2.88.9) - MIT: Native Windows x64 binary for Skia engine.
