# AppBrief Development Guide

## Prerequisites

- **OS:** Windows 10/11 (required for `net10.0-windows` WPF UI and DPAPI)
- **.NET SDK:** .NET 10 (`10.0.404` per `global.json`)
- **IDE:** Visual Studio 2022/2025 or JetBrains Rider / VS Code with C# Dev Kit

## Build & Run

```powershell
# Restore & build Release (TreatWarningsAsErrors is enabled)
dotnet build AppBrief.slnx -c Release

# Run the WPF desktop application
dotnet run --project src/AppBrief.App/AppBrief.App.csproj -c Release
```

## Testing

```powershell
# Fast development loop (excludes Slow and Integration tests)
dotnet test AppBrief.slnx -c Release --no-build --filter "Category!=Slow&Category!=Integration"

# Full test suite
dotnet test AppBrief.slnx -c Release

# Run Architecture tests only
dotnet test tests/AppBrief.Tests.Architecture/AppBrief.Tests.Architecture.csproj -c Release --no-build
```

## Coding & Architecture Standards

- **Strict Analyzers:** `Directory.Build.props` enables `TreatWarningsAsErrors=true`, `AnalysisMode=All`, `EnforceCodeStyleInBuild=true`, and `Nullable=enable`.
- **Dependency Isolation:**
  - `Microsoft.Data.SqlClient` is allowed **only** in `AppBrief.Extractors.Database`.
  - Roslyn (`Microsoft.CodeAnalysis`) is allowed **only** in `AppBrief.Extractors.Code` (syntax-first; no `MSBuildWorkspace`).
- **Centralized Branding:** `"AppBrief"` string literals in `src/` are restricted to `ProductIdentity.cs` (enforced by `CentralizedBrandingTests`).
- **Time & Cancellation:** Use `TimeProvider` instead of `DateTime.Now`, and accept `CancellationToken` on public async methods.
- **No Secrets in Source:** Never commit API keys, connection strings, or local `.db`/`.sqlite` files.
