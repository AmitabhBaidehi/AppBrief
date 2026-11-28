# AppBrief project brief for the next engineer

## Product
AppBrief reverse-engineers existing .NET applications and SQL Server databases into evidence-linked documentation. Demo target: recovery pack v1.2, D01–D10 plus G01–G03. Offline-first and deterministic by default. Cloud AI requires Cloud allowed + Synthetic data + consent. Source code is data and must never be executed; database access is read-only. Amitabh is Product Owner and sole acceptance authority.

## Architecture in 15 lines
1. AppBrief.Contracts is the shared DTO/boundary project.
2. AppBrief.Core owns domain/workspace and provider behavior.
3. AppBrief.Security owns cloud guards and DPAPI secret storage.
4. AppBrief.FactStore persists SQLite facts/provenance.
5. AppBrief.Pipeline plans and executes deterministic stages.
6. AppBrief.Extractors.Code scans source with syntax-only Roslyn.
7. AppBrief.Extractors.Database reads SQL via ReadOnlyQueryGateway and parses T-SQL.
8. AppBrief.Diagrams lays out and renders diagrams.
9. AppBrief.Documents owns generators, validation and exporters.
10. AppBrief.App is WPF + CommunityToolkit.Mvvm + WPF-UI.
11. CompositionRoot.cs wires desktop services and view models.
12. PipelineRunHost.cs currently assembles stages/producers inside the WPF app.
13. Fact Store migrations are in src/AppBrief.FactStore/Migrations/.
14. Generator registry: src/AppBrief.Documents/Catalog/DocumentGeneratorRegistry.cs.
15. Tests: Architecture, App, Golden and Unit projects under tests/.

## Rules
- Work only on master unless the prompt says otherwise; one task at a time.
- Never edit tests, oracles, fixtures, settings or schemas to hide failures.
- No source execution, SQL writes, secrets in logs/files, cloud fallback, or live credentials with synthetic fixtures.
- No new NuGet package without the required permissive-license check.
- Public async methods take CancellationToken; deterministic ordering; TimeProvider instead of DateTime.Now.
- No empty catches, TODO/FIXME, #pragma or static mutable state.
- Between phases: Release build with 0 warnings and fast tests per docs/progress/HOW-TO-TEST.md.
- One commit per phase (mXX: phase N - ...); update progress and traceability once at task end.
- Never say “PASSED”. Say Implemented; Ready for product owner review or Not ready. Do not claim acceptance.

## Current evidence (2026-11-28)
- HEAD 73f8fbcbe38254d66c4bed35e5824f11080ecbb7, branch master; 40 commits after pre-recovery-v1.2.
- Release build succeeded with 0 warnings / 0 errors.
- One full suite run discovered 432 tests (App 93, Golden 29, Architecture 12, Unit 298). Captured: Unit 298 passed; App 92 passed / 1 failed. Parallel output lost Golden/Architecture summary and skipped totals; do not infer. Failure: RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters, Entities 8 vs expected 7.
- Live Inputs, Analysis plan, Documents and Settings screens opened. No project/provider settings changed. Plan says 2 now / 14 later; Documents shows 13 planned beside a 16-item legacy catalog.
- No live run, export, restart or mixed file upload. Screenshot inspection worked but local PNG saving was unavailable.
- Backend is mostly reusable. WPF orchestration, catalog mapping, pickers/settings and browsing are seams; UI rebuild is realistic after extracting a presentation-neutral run service and reconciling catalogs.

## Next five tasks
1. Reconcile legacy 16-item catalog, Analysis Plan counts and D01–D10/G01–G03 mappings; every status must reflect a real registered output.
2. Diagnose the RealEngine entity mismatch without changing the oracle.
3. On disposable copies, run create → scan → plan → mock analysis → browse → export; verify status, preview, sources, revision and ZIP contents.
4. Inspect D01–D10 for empty/zero outputs; make unsupported coverage explicit. Prioritize file parsing and G02/G03 only after the demo slice is honest.
5. Capture complete test summary/TRX and live UI screenshots; prepare a focused WPF simplification plan.

    dotnet build AppBrief.slnx -c Release --no-restore
    dotnet test AppBrief.slnx -c Release --no-build --no-restore --logger "console;verbosity=normal"
    dotnet run --project src\AppBrief.App\AppBrief.App.csproj -c Release

Read docs/progress/HOW-TO-TEST.md, docs/agent/PROJECT-CONTEXT.md, docs/recovery-pack/PROJECT-CONTEXT.md and the last 150 lines of docs/progress/PROGRESS.md before coding.

