# M2B Design Note: Pipeline Engine Core (Run Plan, Executor, Progress, Log)

**Date:** 2026-11-22  
**Baseline Test Count:** 103 passed (64 Unit, 10 Architecture, 29 Golden), 0 warnings, 0 errors.

1. **Additive Contract Extensions (`AppBrief.Contracts/Pipeline`):**
   - Retain existing `PipelineLayer`, `WorkStatus`, `RunProgressSnapshot`, `IRunProgressReporter`, and `IPipelineStage`.
   - Add new types: `RunId` (strongly-typed record/struct), `StepId` (record/struct), `StageId` (record/struct), `PlanStep` (`StepId`, `StageId`, `PipelineLayer`, `IReadOnlyList<StepId> DependsOn`, optional `bool IsDependencyOnly`), `RunPlan` (`RunId`, `IReadOnlyList<PlanStep> Steps`, `IReadOnlyList<IReadOnlyList<StepId>> Waves`), `StepStatus` enum (`Queued`, `Running`, `Done`, `Warning`, `Failed`, `Skipped`, `Cancelled`), `RunStatus` enum (`Queued`, `Running`, `Completed`, `CompletedWithFailures`, `Failed`, `Cancelled`, `Paused`, `Interrupted`).
   - Add stage work-unit contract: `IWorkUnitStage` (or additive methods on `IPipelineStage`) providing distinct, ordered work unit keys and unit execution.

2. **Project Reference & Architecture Test Compliance (`DependencyRulesTests.cs`):**
   - `AppBrief.Pipeline` references `AppBrief.Contracts` and `AppBrief.Core`.
   - Architecture Rule 8 (`FactStore` depends only on `Contracts` and `Core`) and Rule 5 (`App` is composition root) remain strictly satisfied. `AppBrief.Pipeline` does NOT reference `FactStore`, `Extractors`, `Diagrams`, or `Documents`.
   - `SecretMasker` is located in `AppBrief.Core.Security`. Since `AppBrief.Pipeline` references `AppBrief.Core`, `SecretMasker.Mask(...)` is directly and cleanly accessible without relaxing any architecture rule.

3. **Secret Masking & Run Log Design:**
   - Run log entries (`RunLogEntry`: sequence, timestamp via `TimeProvider`, stage, severity, masked message) are written to `workspace.LogsDirectory` as append-only `.jsonl`.
   - Every log message passes through `SecretMasker.Mask` prior to disk serialization (FR-SEC-05).

4. **Deterministic Execution, Progress & Time Isolation:**
   - Topological sorting in `RunPlanBuilder` uses deterministic ordinal `StepId` tie-breaking.
   - `PipelineEngine` uses bounded concurrency (`SemaphoreSlim` with `MaxDegreeOfParallelism`), isolated per-unit exception handling (NFR-REL-02), and injected `TimeProvider` (no `DateTime.Now`/`UtcNow` or `Thread.Sleep`).
   - Progress snapshots compute fraction purely from discrete completed/total work units (FR-PRG-01).

No existing contracts are broken and no architecture rules require relaxation.
