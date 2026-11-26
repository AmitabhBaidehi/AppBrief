# Fixture Readiness — 2026-11-26

**Fixture owner:** Amitabh (Product Owner). Full file sizes and SHA-256 hashes are recorded in `fixtures/manifest.json`.

| Fixture | Path | Source commit | Files | Aggregate SHA-256 |
|---|---|---|---:|---|
| Golden WebForms | `tests/fixtures/golden-webforms/` | `d511138369dd545f4c576b8c6cb59b67d04e2e96` | 111 | See manifest |
| db500 | `tests/fixtures/db500/` | `9809cb29c772403549356815434e17444223282a` | 6 | See manifest |

Both are synthetic in-repository fixtures. No fixture-specific LICENSE/COPYING/NOTICE file was found for either; licence terms are **Not verified** and require product-owner clarification before external distribution. The WebForms fixture was not built because a build was not needed for this inventory. The analysed fixture application was not executed.

No `.bak`, `.backup`, or `.bacpac` file exists under `tests/fixtures/db500/` (backup present: **No**). Restore and read-only SQL login setup were not attempted; there is no backup to restore. The checked-in SQL source is `tests/fixtures/db500/schema.sql`; this check did not apply it to a database. Fixture files are unchanged.

Step 4 of WP1 (supplied documents) and Step 5 (20 seeded correlation links) were skipped as Tier B, per the setup prompt.
