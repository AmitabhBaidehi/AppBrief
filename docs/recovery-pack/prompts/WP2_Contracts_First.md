# Codex Prompt – WP2: Commit Shared Contracts Before Parallel Work

**Mode:** Build Mode. Work only under `/contracts`, contract DTOs and their tests.

Use the eight schemas supplied in the v1.2 pack:
- `document-claim.schema.json`
- `evidence-bundle.schema.json`
- `ai-section-output.schema.json`
- `document-model.schema.json`
- `deliverable-plan.schema.json`
- `input-asset.schema.json`
- `human-correction.schema.json`
- `correlation-link.schema.json`

1. Copy/merge these into the repository's canonical `/contracts` folder without silently renaming fields.
2. Implement schema validation with Draft 2020-12 support.
3. Add valid and invalid JSON fixtures. Prove `additionalProperties=false` rejects unknown fields.
4. Prove DeliverablePlan accepts exactly D01–D10 and G01–G03 in the specified order and rejects missing/extra/duplicate/swapped items.
5. Define C# `ProviderCapabilities`, `GenerationRequest`, `GenerationResult`, `CitationIssue`, `CitationValidationResult`, `ITextGenerationProvider`, and `ICitationValidator` exactly as in the Shared Engineering Contracts document.
6. Ensure all producers/consumers use the shared DTOs. Search for duplicate private types and report conflicts; do not mass-refactor unrelated code.
7. Add contract tests for fake IDs, out-of-bundle IDs, wrong-but-existing FactId anchor mismatch, HumanCorrection lifecycle and ambiguous CorrelationLink storage.

**Stop condition:** schema and DTO tests pass; publish contract version and consumer migration note. Do not start generator feature work until this gate is met.
