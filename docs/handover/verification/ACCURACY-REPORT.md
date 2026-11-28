# AppBrief Independent Verification — Accuracy Report

**Verifier:** Independent Verifier (read-only on source, tests, schemas, fixtures, settings)  
**Date:** 2026-11-28  
**Verified HEAD:** `73f8fbcbe38254d66c4bed35e5824f11080ecbb7` (`master`, 40 commits after `pre-recovery-v1.2`)  
**Reports Audited:** `docs/handover/HANDOVER-REPORT.md`, `docs/handover/BLOAT-AUDIT.md`, `docs/handover/PROJECT-BRIEF.md`

---

## 1. Claim-by-Claim Verification

| Claim ID | Claim | Verdict | Evidence |
|---|---|---|---|
| C-001 | `HANDOVER-REPORT.md` §1/§2: Release build succeeded with 0 warnings, 0 errors. | Confirmed | `dotnet build AppBrief.slnx -c Release --no-restore` -> 0 Warning(s), 0 Error(s) (7.40 s). |
| C-002 | `HANDOVER-REPORT.md` §2: Branch `master`, HEAD `73f8fbcbe38254d66c4bed35e5824f11080ecbb7`, 40 commits after `pre-recovery-v1.2`. | Confirmed | `git rev-parse HEAD` -> `73f8fbcbe38254d66c4bed35e5824f11080ecbb7`; `git rev-list --count pre-recovery-v1.2..HEAD` -> `40`. |
| C-003 | `HANDOVER-REPORT.md` §2: Worktree had 2 changed/untracked entries (`docs/AppBrief_Software_Requirements_Specification_v2.docx`, `docs/recovery-pack/00_AppBrief_SRS_v2.1_Baseline.docx`). | Partly | Both present in `git status --short`, plus `docs/handover.zip` and `docs/handover/` (added after/during handover). |
| C-004 | `HANDOVER-REPORT.md` §2: 432 tests discovered (App 93 + Golden 29 + Architecture 12 + Unit 298). | Confirmed | Per-project TRX runs: App=93, Golden=29, Architecture=12, Unit=298 (total 432). |
| C-005 | `HANDOVER-REPORT.md` §2: Unit 298/298 passed; App 92/93 passed, 1 failed (`RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters`: Entities 8 vs 7); Golden/Architecture lost. | Partly | TRX confirms Unit 298/298, Architecture 12/12, App 92/93 (`RealEngine` 8 vs 7), **and** Golden 28/29 with 1 failure (`Benchmark_NfrPrf06_True25NodeDiagrams`, 2233.77 ms > 2000 ms SLA) missed by handover report. |
| C-006 | `HANDOVER-REPORT.md` §3: `DocumentGeneratorRegistry` registers legacy IDs `1,2,3,4,5,10,11,12,15,16`; `PipelineRunHost` constructs producers for all 10. | Confirmed | `src/AppBrief.Documents/Catalog/DocumentGeneratorRegistry.cs:19-32` and `src/AppBrief.App/Run/PipelineRunHost.cs:144-199`. |
| C-007 | `HANDOVER-REPORT.md` §3: `PipelineRunHost` lives in `src/AppBrief.App/Run/PipelineRunHost.cs` and is coupled to WPF app composition/settings. | Confirmed | Lives in `src/AppBrief.App/Run/PipelineRunHost.cs` and directly instantiates `AppBrief.App.Services.UserProviderProfilesStore` (`line 163`). |
| C-008 | `HANDOVER-REPORT.md` §4/§6 (F-01): Analysis plan says "Documents - 2 now, 14 in later releases"; Documents shows 13 planned beside 16-item legacy catalog. | Confirmed | `AnalysisPlanViewModel.cs:155-161` computes `now=2` (only IDs 15 & 16 require `None` when inputs are empty), `later=14`; `DocumentsViewModel.cs:348-409` renders both the 13-row D/G plan and 16-item `DeliverableCatalog`. |
| C-009 | `HANDOVER-REPORT.md` §5: D01–D10 all "Implemented". | Partly | All 10 producers are registered, **but** D08 (`InterfacesAndIntegrationsGenerator`) and D09 (`RolesAndSecurityGenerator`) receive 0 web-service / MVC-role facts in `PipelineRunHost` runs because `WebServicesExtractorStage`, `WebFormsMarkupStage`, `MvcCoreExtractorStage`, and `SharePointExtractorStage` are NEVER wired into `PipelineRunHost.cs:85-128`. |
| C-010 | `HANDOVER-REPORT.md` §5: G01 Partly (embedded in D06); G02 Not started; G03 Partly. | Confirmed | `G01` uses `IDiagramArtifactService` in `DatabaseDocumentationGenerator.cs:21`; `G02` & `G03` have `ExistingOutputReference = null` in `RecoveryDeliverableMapping.Diagrams` (`RecoveryDeliverablePlanBuilder.cs:45-46`) and no standalone generator. |
| C-011 | `HANDOVER-REPORT.md` §5: Supplied MD/TXT/DOCX/PDF/XLSX/VSDX/image parsing Not started; files saved for reference only. | Confirmed | `InputsViewModel.cs:1135-1152` only marks `.CS/.VB/.ASPX/.ASCX/.CONFIG/.CSPROJ/.SLN/.SQL` as `Pending`; all other extensions get `ParseStatus = "NotSupportedYet"`. |
| C-012 | `HANDOVER-REPORT.md` §5: Claims/COR-01..06 and human correction persistence Not started (Tier B). | Confirmed | Schemas exist in `docs/recovery-pack/contracts/`, no correlation or correction persistence implementation in `src/`. |
| C-013 | `HANDOVER-REPORT.md` §5: Multi-provider task routing Not started (single selected provider). | Confirmed | `InputsViewModel.cs:103,161` uses a single `ProviderProfileId` per project. |
| C-014 | `HANDOVER-REPORT.md` §6 (U-03): Settings has shell title plus inner Settings title. | Confirmed | `MainWindow.xaml:258` (`ScreenTitle`) + `SettingsView.xaml:11` (`Text="Settings"`). |
| C-015 | `HANDOVER-REPORT.md` §8: "Current working tree was already dirty" / screenshots not saved locally. | Confirmed | `docs/handover/screens/` is empty; `git status` dirty as noted. |
| C-016 | `BLOAT-AUDIT.md` §1/§2a: Working tree ~2.86 GB (`2,856,034,620 B`), `.git` ~52.9 MB (`52,881,801 B`). | Confirmed | Re-measured: working tree `2,853,632,411 B` (2,853.63 MB), `.git` `52,908,058 B` (52.91 MB). |
| C-017 | `BLOAT-AUDIT.md` §2c: All `bin` ~2.21 GB (`2,208,213,313 B`), `obj` ~47.3 MB (`47,348,843 B`), `artifacts` ~797.6 MB (`797,646,620 B`). | Confirmed | Re-measured: `bin` `2,208,213,313 B`, `obj` `47,348,843 B`, `artifacts` `797,624,093 B`. |
| C-018 | `BLOAT-AUDIT.md` §2c/§3: `bin`/`obj`/`artifacts` ignored; `docs.zip` and `docs/recovery-pack.zip` untracked ("not reported by `git ls-files`"). | Confirmed | `git check-ignore -v` confirms `.gitignore:8,9,45,48,49` ignores `bin/`, `obj/`, `artifacts/`, `/docs.zip`, `/docs/recovery-pack.zip`; `git ls-files` returns empty for both zips. |
| C-019 | `BLOAT-AUDIT.md` §2d: App csproj has `net10.0-windows`, `UseWPF=true`, no `RuntimeIdentifier`/`RuntimeIdentifiers`; framework-dependent publish ~150.2 MB; `win-x64` self-contained fails with `NETSDK1047`. | Confirmed | `AppBrief.App.csproj:2-6` has no `RuntimeIdentifier`; `src/AppBrief.App/obj/project.assets.json` has only `net10.0-windows` target (no `net10.0-windows/win-x64`), causing `NETSDK1047`. |
| C-020 | `BLOAT-AUDIT.md` §2d: Publish includes macOS `libSkiaSharp.dylib` (`15,116,016 B`) and non-Windows native payloads. | Confirmed | `project.assets.json` shows `SkiaSharp/2.88.9` depends on `SkiaSharp.NativeAssets.macOS/2.88.9` (`runtimes/osx/native/libSkiaSharp.dylib`), copied because no `RuntimeIdentifier` is set. |
| C-021 | `BLOAT-AUDIT.md` §3: No production project is orphaned; `ProviderCheck` is a standalone tool. | Confirmed | `AppBrief.App` references all 9 production libraries; `ProviderCheck` is referenced in `AppBrief.slnx:21` as a standalone CLI. |
| C-022 | `PROJECT-BRIEF.md`: `RealEngine_GoldenWebForms` fails 8 vs 7 entities; `PipelineRunHost` in `src/AppBrief.App/Run/`; `DocumentGeneratorRegistry` in `src/AppBrief.Documents/Catalog/`. | Confirmed | Verified in `RealEngineLiveRunTests.cs:46`, `PipelineRunHost.cs:27`, `DocumentGeneratorRegistry.cs:17`. |

---

## 2. Accuracy Score

- **Confirmed:** 19 / 22 (**86.4%**)
- **Partly:** 3 / 22 (**13.6%**) — `C-003`, `C-005`, `C-009`
- **Wrong:** 0 / 22 (**0%**)

*(Note: 100% of claims in `BLOAT-AUDIT.md` and `PROJECT-BRIEF.md` were Confirmed; `HANDOVER-REPORT.md` had 3 Partly claims due to truncated test output hiding a Golden failure and overstating D08/D09 runtime readiness.)*

---

## 3. Wrong or Missing Items & What the Reports Missed

1. **Golden benchmark failure missed (`Benchmark_NfrPrf06_True25NodeDiagrams`):** `HANDOVER-REPORT.md` stated Golden/Architecture outcomes were lost due to truncated console output. Our per-project TRX run caught a real failure in `Golden`: `Benchmark_NfrPrf06_True25NodeDiagrams` failed (`2233.77 ms` vs `< 2000.0 ms` SLA).
2. **Root cause of D08/D09 returning 0 services/roles in UI runs:** The reports noted "0 rows on a WebForms project" as an open question, missing that **`WebServicesExtractorStage`, `WebFormsMarkupStage`, `MvcCoreExtractorStage`, and `SharePointExtractorStage` are completely dead/unwired in production** (`PipelineRunHost.cs:85-128` only wires `CodeInventoryStage` and `CSharpExtractorStage`).
3. **Root cause of `RealEngine` 8-vs-7 Entities bug:** `LiveRunViewModel.cs:257` calls `FlushPending()` (setting `Entities = 2` from `code.inventory` + `documents.write`), and then `ApplyResultAsync` (`line 458`) executes `Entities += units.Count` (`1 + 4 + 1 = 6`), double-counting to `8` against an outdated test expectation of `7`.
4. **Stale `DeliverableCatalog.AvailableDocumentIds`:** `DeliverableCatalog.cs:147` still hardcodes `{ 1, 2 }`, contradicting `DocumentGeneratorRegistry` (10 IDs).
5. **Settings XAML `StringFormat` bug (`SettingsView.xaml:79`):** `Text="{Binding Inputs.IsModelRequired, StringFormat=Enter a model name}"` lacks `{0}` and binds a `bool` to `Text`.
6. **Model `"gemini-4-neon"`:** Not present anywhere in the repository (`git grep` + `docs/` search = 0 hits).
7. **22-step/unit stage dead code:** Four extractor stages in `src/AppBrief.Extractors.Code/Stage/` are only referenced by unit tests and never executed by the app.
