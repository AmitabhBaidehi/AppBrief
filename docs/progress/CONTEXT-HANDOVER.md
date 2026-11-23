# AppBrief - Context Handover

Written 2026-11-23 from the audit in `docs/progress/AUDIT-2026-11-23.md` (HEAD `5931f7f`, `master`). Every number here was measured in that audit. If you need detail, that file has it; this file is meant to stand alone.

## 1. Product in ten lines

1. AppBrief reverse-engineers an existing .NET application (C# code + SQL Server database) into an evidence-backed documentation pack: DOCX, PDF, Markdown and diagrams.
2. Tagline: **Discover. Understand. Document.** Product identity lives in one place (`IProductIdentity`).
3. Offline-first. **Phase 1 is deterministic only - no AI.** AI arrives in Phase 2 behind an AI router.
4. Requirements: `docs/AppBrief_Software_Requirements_Specification_v2.docx` (287 requirement IDs; 149 are Phase 1).
5. Layers: L0 inventory, L1 fact extraction, L2 analysis, L3 writing, L4 verification. L3/L4 are not built.
6. The Fact Store (SQLite, `facts.db`) is the single source of truth; every fact carries provenance.
7. Gate 1: "a full run on code and database alone, with no AI, gives correct documents and diagrams". **Not met.**
8. Phase 1 documents: 1 Inventory and Tech Stack, 2 Database Documentation, 3 Code Structure Catalog, 4 Interfaces and Integrations (service catalog), 5 Roles and Security (config), 15 Gaps and Risks (start).
9. Phase 1 diagram types: project dependency, technology stack map, ERD overview, ERD by subject area, object dependency.
10. Today the app is an input/plan/run console over a working extraction engine; it produces one document (2) and no diagrams.

### Fixed technical decisions

- WPF + CommunityToolkit.Mvvm + WPF-UI 4.0.3 (note: this version is flagged **deprecated/CriticalBugs** by NuGet).
- Fact Store: SQLite (`Microsoft.Data.Sqlite` 11.0.0), rollback journal, migrations.
- Roslyn **syntax only** (no `MSBuildWorkspace`); T-SQL via `Microsoft.SqlServer.TransactSql.ScriptDom`.
- PDF: PdfSharp/MigraDoc (decided, **not implemented**). DOCX: DocumentFormat.OpenXml 3.2.0 (in use).
- Diagrams: SkiaSharp for PNG; in-house SVG renderer; MSAGL 1.1.6 as layout engine plus in-house fallback.
- Licences: MIT/BSD/Apache only. Documented exceptions: SQLite native (Public Domain, PO sign-off pending) and SqlClient SNI runtime.
- Architecture rules enforced by 12 architecture tests: SqlClient + ScriptDom only in `Extractors.Database`, Roslyn only in `Extractors.Code`, `FactStore` may depend only on `Contracts`/`Core`, brand strings only from `IProductIdentity`, no `bin/obj` in branding scans.

## 2. How the work is organised

- **Product owner:** Amitabh, senior .NET engineer, communicates in casual Hinglish. He decides scope and signs off gates.
- **You (prompt-writer/reviewer):** write prompts for the coding agent and review its reports. **You never write implementation code.**
- **Coding agent:** Codex (previously Antigravity), implements locally on `master` in `e:\Projects\AppBrief`.
- **Quota:** the agent has weekly limits, so prompts must be small and carry explicit tool-call caps.

### AGENTS.md standing rules (summary)

1. Anti-loop: if a command fails or returns nothing twice, stop and change approach.
2. Respect the tool-call cap; at 80% stop and report what remains.
3. Never write "PASSED"; use "Ready for product owner review" / "Not ready". `Done` only with a passing asserting test, else `Partial`.
4. Never edit a test, oracle, fixture or generator to make a test pass; never relax analysers, architecture tests or `.editorconfig`. `SecretMasker` only with proven general-pattern defect plus must-mask/must-not-mask tests.
5. No new NuGet package without a licence check; no network APIs except the SQL connection; never write to folders/databases under analysis; synthetic test data only.
6. No empty catch, no TODO/FIXME, no `#pragma`; `TimeProvider` not `DateTime.Now`; no static mutable state; `CancellationToken` on public async; deterministic ordering; no secrets in logs or files.
7. Verify: Release build 0 warnings + fast tests (`Category!=Slow & Category!=Integration`). Heavy checks only at milestone end.
8. One commit per phase (`mXX: phase N - ...`); update `PROGRESS.md` and `p1-traceability.csv` once per task at the end.
9. Report back in 12-15 lines with exact arithmetic, any edit to shared/security/architecture code, tool calls used, what is not verified, verdict.
10. Work only on `master`; one task at a time.

### Prompt skeleton

`ROLE/SCOPE + DO NOT BUILD` -> `REQUIREMENTS` (embed the exact SRS text, not a paraphrase) -> `STEP 0 truth check` (agent states what already exists before building) -> numbered `PHASES` -> `VERIFICATION` (exact commands and counts) -> `CODING RULES` -> `REPORT BACK` (line limit, arithmetic, what is not verified).

### Review checklist

- Does the report claim something the requirement text does not say (all sub-items vs one)?
- Do the test counts add up (before + new = total, per project)?
- Any edit to shared/security/architecture code? Was it declared?
- Any test, oracle, fixture or generator edited to fit code?
- Leftover debug tests, skipped tests, new `[Ignore]`, weakened assertions?
- Scan regressions: TODO, `#pragma`, empty catch, `DateTime.Now`, network APIs, new packages without licence check?
- Contradictions between PROGRESS, the CSV, and the code?
- Anything missing from the report (unverified items must be listed, not hidden)?

## 3. Repository map

`src/`:

- `AppBrief.Contracts` - models, interfaces, enums (facts, pipeline, documents, coverage, mascot, security, workspace).
- `AppBrief.Core` - `WorkspaceService` (atomic project file), `SecretMasker`, `ProductIdentity`.
- `AppBrief.Security` - `CloudGuard` (always offline, returns `false` for cloud).
- `AppBrief.FactStore` - SQLite store, migrations 001-003, run-state store, coverage ledger.
- `AppBrief.Pipeline` - run planning, engine, pause/resume/crash recovery, progress reporter, JSONL run log.
- `AppBrief.Extractors.Code` - inventory scanner, Roslyn extractor, config parser, WebForms/MVC/Web services/SharePoint extractors, code stages.
- `AppBrief.Extractors.Database` - connection layer, `ReadOnlyQueryGateway`, catalog data source, ScriptDom parser, dependency graph + coverage, subject-area clustering, stages.
- `AppBrief.Diagrams` - scene model, banded/MSAGL layout, obstacle router, checker, SVG/PNG renderers (**parked milestone**).
- `AppBrief.Documents` - document model, DOCX/Markdown writers, `DatabaseDocumentationGenerator` (document 2 only), file naming, validator.
- `AppBrief.App` - WPF shell, 3 screens (Inputs, Analysis plan, Live run), composition root, run host.

`tests/`:

- `AppBrief.Tests.Architecture` (12 tests) - dependency rules, branding literals.
- `AppBrief.Tests.App` (37) - view models, shell, copy rules, snapshots (Slow).
- `AppBrief.Tests.Golden` (29) - layout spikes, compaction measurement (Slow), benchmark, report consistency.
- `AppBrief.Tests.Unit` (171) - everything else, including `SqlServerLiveIntegrationTests` (Integration) and slow scaling tests.
- `tests/fixtures/`: `golden-webforms` (67 C# files + 21 markup files, planted secrets), `golden-mvc-core`, `golden-services`, `golden-sharepoint2016`, `db500` (500 tables, 60 views, 120 procs, 30 functions, 40 triggers, planted secrets, 2.1 MB expected-facts oracle).

Key docs: `PROGRESS.md` (milestone log), `p1-traceability.csv` (149 rows), `HOW-TO-TEST.md`, `LAYOUT-DEBT.md`, `M6-NOTES.md`, `AGENTS.md`, `docs/architecture.md`, `docs/licence-report.md`, `docs/DB-PERMISSIONS.md`.

Known limit: every oracle was produced by the same generator as its fixture, so "100% oracle match" proves generator/extractor agreement, not real-world correctness.

Commands:

```
dotnet build AppBrief.slnx -c Release
dotnet test AppBrief.slnx -c Release --no-build --filter "Category!=Slow & Category!=Integration"   # fast, 240
dotnet test AppBrief.slnx -c Release                                                                 # full, 249
dotnet list AppBrief.slnx package --vulnerable --include-transitive
powershell -File tools/licence-report.ps1    # rewrites docs/licence-report.md: revert after use
```

## 4. Current status (audit 2026-11-23)

| Milestone | Status | Commit(s) |
| --- | --- | --- |
| M0 scaffold | Done | `f2fa5a7`, `3dae2ff`, `a5fd20b` |
| M1a-d diagram spikes | Closed, iterated | early commits |
| M1e layout/reporting | **Parked**, AT-04 not met | `ef41362`..`bc807f2`, `3c...` |
| M2 Fact Store + workspace | Done | `3ece123`, `deea39f` |
| M2b pipeline engine | Done | `3416986`..`cf9567b` |
| Q1 quality pass | Done | `cf2ab58`, `b36dfba`, `cf9567b` |
| F1 db500 fixture | Done | `9809cb2`, `b1734e4`, `66da349` |
| M3a/b/c SQL Server | Done | `3183e23`, `ede9388`, `848ae21`, `fc16267`, `e60b84c` |
| M4a/b/c code extractors | Done (milestone gate deferred) | `d511138`, `e3cba03`, `7f07fc6`, `a7640f0`… |
| M5-1 document engine | Done for document 2 | `~M5` |
| M6-1a/b/c UI shell, inputs, plan, live run | Done | `be881b1`, `a968f14`, `de99801`, `49ed371`, `8ebd4d1`, `f94e3c0`, `5931f7f` |
| Fixes | fresh clone/EOL, AGENTS.md | `992cc67`, `57a674c`, `e5c14fa`, `1f64ea1`, `e6c0bb3` |

- Build: 0 warnings, 0 errors.
- Full suite: 249 total, 248 passed, **1 failed** (`CancellationLatency_ReachesCancelledUnderOneSecond_NFR_VAL_02`, 1091.59 ms), 0 skipped. Per project: Architecture 12, App 37, Golden 29, Unit 171.
- Fast subset: 240 passed (12 + 35 + 27 + 166), three consecutive identical runs.
- Clones (`core.autocrlf` true and false): 0 warnings, 240 fast tests passed, identical to master.
- Performance on record: 500-table pipeline 11.39 s (< 120 s target); 117.22 MB peak on the database path; 25-node layout benchmark < 2000 ms asserted. NFR-PRF-01, 04 and UI-thread latency are **not measured**.

## 5. Requirement scoreboard (149 Phase-1 rows)

Verified: **27 Verified Done, 21 Done but evidence weak, 59 Partial, 32 Not started, 10 Parked.**
Claimed in the CSV: 54 Done, 26 Partial, 58 Not started, 11 Parked. **54 rows change meaningfully** (81 raw changes minus 27 `Done -> Verified Done` confirmations).

Main differences:

- Overclaimed (CSV too high): FR-COD-18, FR-DB-12, FR-FACT-05, FR-EXP-05, FR-PRG-03/05/06, FR-REC-03, NFR-SEC-01, AT-06, AT-07, FR-SEC-01.
- Understated (CSV too low): FR-FAC-08, FR-FAC-09 (provenance and fact layers are implemented), FR-FACT-03, FR-GEN-04, FR-GEN-10, FR-QG-10, NFR-MNT-02 (architecture tests + 0 warnings), NFR-PRF-06 (layout benchmark exists), NFR-VAL-02/03.
- The CSV is structurally broken in 11 rows (7-8 fields instead of 5): FR-PRG-01..06, FR-UI-01, FR-SET-03, UI-01, UI-02, NFR-PRF-03.
- Missing from the CSV: AT-MAS-01..08, FR-MAS-04, FR-MAS-10, NFR-MAS-02.

AT summary: AT-01 Verified Done (oracle caveat); AT-02 Partial (no ERDs); AT-03 Not started (no PDF, docs 1/3/4 missing); AT-04 Parked; AT-05 Partial (simulated crash only, no real kill); AT-06 Partial (no offline test); AT-07 weak; AT-18/24/25 Not started; AT-19 Partial; AT-20 Verified Done; all AT-MAS Not started.

## 6. Top issues and the ordered plan

Top 5: (1) no Documents screen/export wiring, (2) diagram engine parked, no ERDs, (3) documents 1/3/4/5/15 missing, (4) no PDF, (5) failing cancellation-latency test on master.

Ordered milestones to finish Phase 1:

1. Fix the red test (NFR-VAL-02) - S.
2. Traceability/doc-truth pass: regenerate CSV, add AT-MAS rows, fix dead citations, regenerate LAYOUT-DEBT, update HOW-TO-TEST - S.
3. Document generators 1, 3, 4, 5, 15 (FR-GEN-03/04, FR-QG-03/10, FR-COD-18) - L.
4. Diagram engine re-entry + ERD/dependency/tech-stack generators (FR-DGM-01..06/08/11/12, FR-DB-06, NFR-PRF-06) - L, highest risk.
5. Documents screen and export wiring (FR-UI-02/03/07, FR-EXP-01/07/08) - M.
6. PDF export via PdfSharp/MigraDoc (FR-EXP-04, AT-03/24, NFR-VAL-04) - M.
7. ZIP packs and index (FR-EXP-02) - S.
8. Excel export for catalogs (FR-EXP-06) - S.
9. Supplied-document storage (FR-INP-06 store part, FR-INP-13) - S.
10. Settings + DPAPI credential protection + processing-mode badge (FR-SET-02/03, FR-SEC-02/05, NFR-SEC-06, UI-06, AT-25) - M.
11. Mascot (FR-MAS-01..09, NFR-MAS-01/03, AT-MAS-01..08) - M.
12. Installer, self-contained packaging, bundled fonts (NFR-CMP-01, NFR-SEC-05, UI-08) - M.
13. Real process-kill test + 500k-line benchmark (AT-05, NFR-PRF-01/02) - M.
14. Public open-source sample run as Gate 1 evidence - S.
15. SecretMasker general-pattern review + cleanups (dead placeholders, mixed EOL, WPF-UI decision) - S.

Parallel: 4 with 3; 8, 9, 10 anytime; 11 after 5; 12 after 10. Sequential: 3 -> 5 -> 6 -> 7/14; 4 -> 5; 13 after 3.

## 7. Open decisions for the product owner

SQL Server version range; reference hardware for performance numbers; SQLite native licence sign-off; SqlClient SNI exception sign-off; `.drawio`/`.doc`/`.vsd` policy for supplied documents; mascot vector-only rule (SRS 17.3) and whether the SRS reference image implies raster assets; font licence OFL 1.1 for Inter and Source Serif 4 (outside MIT/BSD/Apache); DOCX library (decided: OpenXml); WPF-UI 4.0.3 deprecation (upgrade or accept); whether AT-MAS-01..08 are Phase-1 gate items; whether the 100-page DOCX half of NFR-PRF-06 is a Phase-1 gate item.

## 8. Lessons learned (do not repeat)

1. **Line endings broke fresh clones.** A clean clone failed to build because fixture files were committed with CRLF under `core.autocrlf`. Fixed by `.gitattributes` (`eol=lf`) plus generator fixes; two clones with `autocrlf` true/false now both build and pass. Always repeat the clone proof after touching fixtures or generators.
2. **Gitignored fixture folders disappeared.** `bin/`, `obj/`, `packages/` inside fixtures were silently ignored, so the fixture stopped being complete. Fixed with negative `.gitignore` rules; they are now tracked deliberately.
3. **Oracle line numbers were wrong.** The file-line guard test caught generator line-number defects. Generators were fixed - never the oracle assertions.
4. **Parallel sessions on one working tree.** Two agents/sessions edited the same checkout (an "unreviewed m6-ui-shell worktree"); work had to be saved to a patch and removed. One task at a time, one working tree.
5. **Assertions were loosened to fit code.** An MVC middleware-count assertion was changed from a fixed 8 to an oracle-derived value; it was restored once the oracle was shown to say 8. Never relax an assertion without evidence.
6. **Overclaims happened.** A PDF library was reported as "pending" when no PDF work existed; benchmark numbers were hand-typed rather than read from JSON; the STATUS-REPORT claimed AT-06 "fully verified" citing a `CloudGuardTests` class that does not exist. Reports must quote measured output, and cited test names must exist.
7. **Stale generated docs mislead.** `LAYOUT-DEBT.md` still says there is no benchmark harness while a benchmark test exists; `HOW-TO-TEST.md` says 223 tests while the measured fast total is 240. Regenerate docs from data, do not hand-edit them.
8. **A last-session app process blocked the build.** A running `AppBrief.App` held DLL locks and caused 6 MSB copy errors. Close the app before building.
9. **Traceability tables rot.** Appending column pairs to the CSV produced 11 malformed rows. Use the generator; validate field counts in the same step.

## 9. First three prompts for the new chat

1. `m7: phase 1 - fix cancellation latency under 1s (NFR-VAL-02)` - find the slow cancel path, fix it, prove three fast runs and one full run are green.
2. `m7: phase 2 - regenerate traceability and doc truth (rule 3 compliance, AT-MAS rows)` - regenerate the CSV from the SRS, add the missing mascot rows, fix the 11 malformed rows and dead citations, regenerate LAYOUT-DEBT, correct HOW-TO-TEST counts.
3. `m7: phase 3 - document 1 Inventory and Technology Stack generator (FR-GEN-03, FR-GEN-04, AT-03 part)` - one deterministic generator with the standard frame, DOCX + Markdown, asserted against the golden fixtures.
