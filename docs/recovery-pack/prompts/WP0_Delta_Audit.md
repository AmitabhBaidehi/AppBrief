# Codex Prompt – WP0: 23 Nov Audit Delta Check

**Mode:** Build/Integration preparation only. **Do not run a full audit.**

Read `AUDIT-2026-11-23.md`, `CONTEXT-HANDOVER.md`, the current Git HEAD and the baseline audit commit SHA. If either audit file is missing or its baseline cannot be established, stop and report the exact missing item; do not substitute a repository-wide audit.

1. Record baseline commit SHA and current HEAD.
2. List files changed since the baseline (use Git diff; if Git metadata is unavailable, compare tracked status/timestamps/hashes and state the limitation).
3. Map only changed files to prior audit findings, affected requirements, modules and focused tests.
4. Identify post-audit work that may affect the six existing M13 generators: `InventoryAndTechnologyStackGenerator`, `DatabaseDocumentationGenerator`, `CodeStructureGenerator`, `InterfacesAndIntegrationsGenerator`, `RolesAndSecurityGenerator`, `GapsAndRisksGenerator`.
5. Run only focused tests justified by the delta.
6. Produce `WP0-DELTA-REPORT.md` with: reusable, changed, new, regressed, unknown, blockers, tests run/not run and evidence paths.

**Stop condition:** report is complete. No code edits, no broad refactor, no full audit unless Product Owner explicitly authorises it.
