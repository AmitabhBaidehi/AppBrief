AppBrief recovery pack v1.2. Treat the complete v2.1 SRS baseline and v3.1 addendum v1.2 as a combined requirements source. First prove one thin end-to-end slice. Security gates are non-negotiable. Corrections persistence and the 20-link fixture are Tier B. Demo AI is cached by default; at most two live sections, six minutes total. Qwen benchmark remains unverified until local logs are attached. WP0 is delta-only; WP1 reuses golden WebForms and db500 fixtures; WP2 locks all eight contracts before parallel feature work.

## Verified repo map

- Solution: `AppBrief.slnx` (audit/handover reference).
- Source projects: `AppBrief.App`, `AppBrief.Contracts`, `AppBrief.Core`, `AppBrief.Diagrams`, `AppBrief.Documents`, `AppBrief.Extractors.Code`, `AppBrief.Extractors.Database`, `AppBrief.FactStore`, `AppBrief.Pipeline`, `AppBrief.Security`.
- Composition root: `src/AppBrief.App/Services/CompositionRoot.cs`.
- Pipeline run host: `src/AppBrief.App/Run/PipelineRunHost.cs`.
- Fact Store schema/migrations: `src/AppBrief.FactStore/Migrations/`.
- Generator registry: `src/AppBrief.Documents/Catalog/DocumentGeneratorRegistry.cs`.
- Exporters: `src/AppBrief.Documents/Exporters/StandardDocumentExporter.cs`; UI export service: `src/AppBrief.App/Services/DocumentExportService.cs`.
- Documents UI: `src/AppBrief.App/Views/DocumentsView.xaml`; view model: `src/AppBrief.App/ViewModels/DocumentsViewModel.cs`.
- Tests: `AppBrief.Tests.Architecture`, `AppBrief.Tests.App`, `AppBrief.Tests.Golden`, `AppBrief.Tests.Unit`.
- Recovery v1.2 schemas are supplied under `docs/recovery-pack/contracts/`.
- Pre-recovery sequencing superseded; see `WP0-DELTA-REPORT.md`.
