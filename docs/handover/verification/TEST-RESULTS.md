# AppBrief Verification — Per-Project Test Results (TRX)

**Build:** `dotnet build AppBrief.slnx -c Release --no-restore` — 0 Warning(s), 0 Error(s) (7.40 s)  
**Test Command:** `dotnet test <csproj> -c Release --no-build --no-restore --logger "trx;LogFileName=<Name>.trx"`  
**HEAD:** `73f8fbcbe38254d66c4bed35e5824f11080ecbb7` (`master`)

## Per-Project Summary

| Project | Total | Executed | Passed | Failed | Skipped (notExecuted) | Claimed Total |
|---|---:|---:|---:|---:|---:|---:|
| `AppBrief.Tests.Architecture` | 12 | 12 | 12 | 0 | 0 | 12 |
| `AppBrief.Tests.Golden` | 29 | 29 | 28 | 1 | 0 | 29 |
| `AppBrief.Tests.App` | 93 | 93 | 92 | 1 | 0 | 93 |
| `AppBrief.Tests.Unit` | 298 | 298 | 298 | 0 | 0 | 298 |
| **Aggregate** | **432** | **432** | **430** | **2** | **0** | **432** |

## Failures

1. **`AppBrief.Tests.App` — `RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters`**  
   - File: `tests/AppBrief.Tests.App/RealEngineLiveRunTests.cs:46`  
   - Result: `Entities=8`, Expected `7`, Actual `8`.  
   - Root cause (read-only diagnosis): `LiveRunViewModel.StartAsync` (`line 257`) calls `FlushPending()`, which sets `Entities = 2` (`1` from `code.inventory` + `1` from `documents.write`). `ApplyResultAsync` (`line 458`) then executes `Entities += units.Count` (`1` + `4` projects in `golden-webforms` + `1` = `6`), double-counting to `8`.

2. **`AppBrief.Tests.Golden` — `Benchmark_NfrPrf06_True25NodeDiagrams`**  
   - Result: `ref-05-object-dependency` In-House median layout exceeded 2000 ms SLA (`2233.7723 ms` vs `< 2000.0 ms`).

## Skipped / Ignored Tests

- **Static `[Ignore]` / `Skip=` attributes:** 0 found across `tests/`.
- **Dynamic `Assert.Ignore` guards in code:**
  - `tests/AppBrief.Tests.App/Gate1CombinedRunIntegrationTests.cs:121` (skips if SQL Server is unavailable; did not skip in this run).
  - `tests/AppBrief.Tests.Unit/Extractors/SqlServerLiveIntegrationTests.cs:75,79` (skips if SQL Server instance is unreachable; did not skip in this run).
- **TRX `notExecuted` count:** `0` across all 4 projects.
