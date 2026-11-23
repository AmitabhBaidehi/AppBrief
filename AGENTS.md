# AppBrief - Agent Rules

AppBrief reverse-engineers existing .NET applications (code + SQL Server database) into an
evidence-backed documentation pack (DOCX, PDF, Markdown, diagrams). Offline-first; Phase 1 is
deterministic only (no AI). Requirements: `docs/AppBrief_Software_Requirements_Specification_v2.docx`.
Layers: L0 inventory, L1 extraction, L2 analysis. Fact Store (SQLite) is the single source of truth
with provenance. Test commands: see `docs/progress/HOW-TO-TEST.md`.

## Standing rules

1. **Anti-loop.** If a command or search fails or returns nothing twice, stop repeating it. Change
   approach or state what blocked. Do not re-read the same file range twice.
2. **Tool-call cap.** Respect the cap stated in the task. At 80% of the cap, stop and report what remains.
3. **No "PASSED".** Use "Ready for product owner review" or "Not ready". A requirement moves to `Done`
   in `docs/progress/p1-traceability.csv` only with a passing asserting test; otherwise `Partial`.
   "Not verified" is acceptable; overclaiming is not.
4. **Never edit a test, oracle, fixture or generator to make a test pass.** If an oracle looks wrong,
   stop and report the evidence. Do not relax analyzers, architecture tests or `.editorconfig`.
   `SecretMasker`: do not edit unless a general-pattern defect is proven, and then add must-mask /
   must-not-mask tests for the general case.
5. **Dependencies and boundaries.** No new NuGet package without a licence check (MIT/BSD/Apache only);
   documented exceptions: SQLite native, SqlClient SNI runtime. No network APIs except the SQL
   connection. Never write to source folders or databases under analysis. Test data is synthetic only.
6. **Code rules.** No empty catch, no TODO/FIXME, no `#pragma`. `TimeProvider` instead of
   `DateTime.Now`. No static mutable state. `CancellationToken` on public async methods. Deterministic
   ordering. Secrets never in logs or files.
7. **Verification.** Between phases: Release build 0 warnings + fast tests
   (`Category!=Slow & Category!=Integration`, `--no-restore` after the first build). Heavy checks
   (licence report, vulnerable-package scan including transitive, source scan, full suite, 500k-line
   test) only at milestone end or when the task says so.
8. **Commits.** One commit per phase: `mXX: phase N - ...`. Update `docs/progress/PROGRESS.md` and
   `docs/progress/p1-traceability.csv` once per task, at the end.
9. **Report back.** Max 12-15 lines: exact test numbers with arithmetic (before + new = total), any edit
   to shared/security/architecture code, tool calls used, what is not verified, verdict.
10. **Workspace.** Work only on `master` in `e:\Projects\AppBrief` unless the task says otherwise; one
    task at a time.

## Architecture invariants

- Architecture tests enforce project dependencies: `Microsoft.Data.SqlClient` only in
  `AppBrief.Extractors.Database`; Roslyn only in `AppBrief.Extractors.Code`.
- Roslyn is syntax-only (no `MSBuildWorkspace`); T-SQL parsing uses ScriptDom.
- `ReadOnlyQueryGateway` is the only path to SQL; the coverage ledger never claims "complete" when
  anything is skipped, unsupported or unresolved.
- Fixed stack decisions: WPF + CommunityToolkit.Mvvm + WPF-UI; PDF via PdfSharp/MigraDoc; DOCX via
  DocumentFormat.OpenXml.
