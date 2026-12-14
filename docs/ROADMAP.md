# AppBrief Roadmap & Known Limitations

## Current Status

AppBrief has a working 5-layer static analysis pipeline (`L0`–`L4`), embedded SQLite Fact Store, WPF desktop UI, deterministic DOCX/PDF/Markdown/Excel/Diagram exporters, and multi-provider AI routing (including local Ollama).

## Known Limitations

1. **Windows-Only Desktop UI:** `AppBrief.App` targets `net10.0-windows` (WPF) and uses Windows DPAPI for local secret storage.
2. **Deliverable Coverage:** While core deliverables (e.g., D01, D04 HLD, D05 LLD, and deterministic exporters) are implemented, some cataloged deliverables remain partial or under active refinement.
3. **Resume-After-Restart:** `PipelineEngine` supports pause/cancel/resume in-session, but full end-to-end resume after a process restart is not yet proven across all stages.
4. **Offline NuGet Audit:** In air-gapped environments, `dotnet build` with `TreatWarningsAsErrors=true` may fail on `NU1900` unless NuGet audit is disabled or packages are cached with audit off.

## Planned Improvements

- Complete end-to-end verification of resume-after-restart across all pipeline stages.
- Expand deliverable producer parity and visual diagram layout polish.
- Add UI screenshots and walkthroughs to `README.md`.
- Finalize open-source/commercial `LICENSE` selection.
