# Codex Prompt – WP1: Golden Fixture Readiness

**Mode:** Build Mode. **Owner:** Product Owner must name one fixture owner before work starts.

Locate and reuse the existing golden WebForms fixture and `db500` database fixture. Do not create a replacement fixture unless either is missing, unlicensed or technically unusable. Never derive fixtures from confidential client code/data.

1. Record exact paths, commit/source, licence and content hashes.
2. Confirm the WebForms fixture builds only if needed for fixture verification; do not execute the analysed application as part of AppBrief analysis.
3. Confirm the db500 backup can be restored locally and create/use a read-only SQL login. Do not mutate the source fixture database.
4. Add a small set of representative supplied docs (DOCX/PDF/XLSX/diagram if already available) and a fixture manifest.
5. Prepare 20 seeded expected correlation links across COR-01..COR-06: table↔entity, SP↔SQL call, endpoint↔claim, column↔property, claim↔code/DB, module dependencies. Include explicit, normalized, ambiguous and conflicting examples.
6. Store expected results and hashes in `fixtures/manifest.json`; mark any unavailable format `NotSupportedYet`, never silently omit it.

**Stop condition:** produce a readiness report and manifest. If fixtures are absent, report exact blocker and ask Product Owner; do not invent fixture paths or ownership.
