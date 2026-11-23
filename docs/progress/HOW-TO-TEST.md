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
- `AppBrief.Tests.Architecture`: ~1 s (12 tests)
- `AppBrief.Tests.App`: ~5 s (35 fast tests; 2 Slow snapshot tests excluded)
- `AppBrief.Tests.Unit`: ~25 s (180 fast tests)
- `AppBrief.Tests.Golden`: ~7 s (27 fast tests)
- Total test count: 254 tests passed (measured 2026-11-23, m7 phase 4, filter `Category!=Slow & Category!=Integration`).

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
- `AppBrief.Tests.Architecture`: 12 tests
- `AppBrief.Tests.App`: 35 fast tests (37 total; 2 Slow snapshot tests)
- `AppBrief.Tests.Unit`: 180 fast tests (185 total: Slow scaling benchmarks plus the Integration SQL Server tests)
- `AppBrief.Tests.Golden`: 27 fast tests (29 total; 2 Slow layout benchmarks)
- Fast total measured on 2026-11-23: 254 tests passed (12 + 35 + 180 + 27). Full suite the same day: 263 passed (12 architecture + 37 app + 29 golden + 185 unit), 0 failed, 0 skipped.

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

### UI Snapshots (excluded from the fast filter):

```powershell
dotnet test tests/AppBrief.Tests.App/AppBrief.Tests.App.csproj -c Release --no-build --filter "Category=Snapshot"
```

Writes PNGs to `artifacts/ui-snapshots/` (git-ignored).

### Desktop View Model Tests:
```powershell
dotnet test tests/AppBrief.Tests.App/AppBrief.Tests.App.csproj -c Release --no-build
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
