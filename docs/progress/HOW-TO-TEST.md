# How to Test AppBrief

This guide documents the standard commands for building and testing AppBrief across development workflows.

## Prerequisites
- .NET 10 SDK
- PowerShell or bash shell

---

## 1. Fast Development Run (Sub-10s Dev Loop)

Runs all unit, architecture, and golden spike tests excluding heavy stress benchmarks and scaling fixtures. Assumes code is already compiled.

```powershell
dotnet test -c Release --no-build --filter "Category!=Slow"
```

Or when running from clean code without prior build:
```powershell
dotnet test -c Release --no-restore --filter "Category!=Slow"
```

### Fast Run Breakdown
- `AppBrief.Tests.Architecture`: ~300 ms (10 tests)
- `AppBrief.Tests.Unit`: ~2-3 s (90 tests)
- `AppBrief.Tests.Golden`: ~4-5 s (27 tests)
- Total test count: 127 tests passed.

---

## 2. Full Verification Suite

Runs every test including 10k entity persistence benchmarks and heavy stress layout fixtures.

```powershell
dotnet test -c Release
```

Or skipping restore if dependencies have not changed:
```powershell
dotnet test -c Release --no-restore
```

### Full Run Coverage
- `AppBrief.Tests.Architecture`: 10 tests
- `AppBrief.Tests.Unit`: 91 tests (includes `BulkScaling_TenThousandEntities_AcrossThreeRuns_MaintainsConstantRowCount`)
- `AppBrief.Tests.Golden`: 29 tests (includes `Benchmark_NfrPrf06_True25NodeDiagrams` and `MeasureCompactionOptions_Ref04_and_Ref06`)
- Total test count: 130 tests passed.

---

## 3. Running Individual Projects

### Architecture Rules & Brand Literal Linting:
```powershell
dotnet test tests/AppBrief.Tests.Architecture/AppBrief.Tests.Architecture.csproj -c Release --no-build
```

### Unit Tests:
```powershell
dotnet test tests/AppBrief.Tests.Unit/AppBrief.Tests.Unit.csproj -c Release --no-build
```

### Golden Spike & Layout Tests:
```powershell
dotnet test tests/AppBrief.Tests.Golden/AppBrief.Tests.Golden.csproj -c Release --no-build
```

---

## 4. Generating Diagram Spike Artifacts (docs/spikes/m1e)

By default, golden layout spike tests render diagram outputs to a clean temporary directory in memory/temp to guarantee that `git status` remains clean.

To regenerate committed visual artifacts into `docs/spikes/m1e/`:

```powershell
$env:GENERATE_SPIKE_ARTIFACTS="1"
dotnet test tests/AppBrief.Tests.Golden/AppBrief.Tests.Golden.csproj -c Release --no-build
$env:GENERATE_SPIKE_ARTIFACTS=$null
```

---

## 5. Parallelism Configuration

NUnit fixture-level parallelism is enabled via `[assembly: Parallelizable(ParallelScope.Fixtures)]` in:
- `tests/AppBrief.Tests.Architecture/AssemblyInfo.cs`
- `tests/AppBrief.Tests.Unit/AssemblyInfo.cs`

Tests within each fixture execute with dedicated isolated resources (e.g. unique temp database file paths for SQLite store instances).
