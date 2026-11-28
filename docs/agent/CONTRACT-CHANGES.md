# Contract changes — v1.2.1

## Schema set

All eight v1.2 schemas are copied byte-for-byte to repository-root `contracts/`; names and fields are unchanged. `DocumentClaim`, `HumanCorrection`, and `CorrelationLink` remain schema-only Tier B contracts in this step.

## C# contracts

- Added Tier A DTOs for `InputAsset`, `EvidenceBundle`, and `AISectionOutput`, plus `DeliverablePlan` and its default fixed-order D01–D10/G01–G03 plan.
- Preserved the existing writer-facing `AppBrief.Documents.Model.DocumentModel`. `DocumentModelContractAdapter` maps its six supported legacy document IDs to the v1.2.1 wire DTO and requires the caller to supply the stable project ID.
- Added generation/provider and citation contracts in `AppBrief.Contracts.Generation`. `GenerationRequest` adds nullable `ModelTag` and `Temperature` defaulting to `0.2`.
- Added a separate `AppBrief.Contracts.Generation.FactRecord` projection and `ClaimRecord`; the existing Fact Store `FactRecord` and `Fact` types are unchanged.
- Added `claimStore` to `ICitationValidator.Validate`. `CitationValidationResult` keeps the pack's validity/issues/checked/accepted information and adds separate structural-valid and anchor-valid statement counts, as required by the v1.2.1 validation report.

## Existing DocumentModel mapping limits

- Caller-supplied `projectId` is required because the existing model contains a project name but no stable project ID.
- `CreatedAtUtc` and `Author` have no fields in the wire schema and are not serialized.
- Existing sections have no IDs; deterministic `Snnn` IDs and per-element `Snnn-Bnnn` block IDs are assigned.
- Existing section `FactIds` are copied to each emitted block (or a synthetic evidence-only callout for an otherwise empty section). The existing model has no claim IDs; `claimIds` is emitted empty.
- Existing page breaks are represented as `Callout` blocks with `kind: PageBreak`, since the wire block enum has no page-break value.
- Only legacy IDs `DOC-01`, `DOC-02`, `DOC-03`, `DOC-04`, `DOC-05`, and `DOC-15` have schema document-type mappings. Other IDs fail explicitly instead of being guessed.

## Schema validator and licence

No Draft 2020-12 validator existed in the repository. `AppBrief.Core.Contracts.ContractSchemaValidator` uses `JsonSchema.Net` 8.0.5 (MIT), which supports Draft 2020-12 and targets .NET 8+. Transitive versions are pinned to `JsonPointer.Net` 6.0.1 (MIT), `Json.More.Net` 2.2.0 (MIT), and `Humanizer.Core` 3.0.1 (MIT) to avoid newer package lines with different package terms. Schema JSON is embedded from root `contracts/`.

## Citation semantics

`CitationValidator` checks schema and FactId/ClaimId existence plus bundle allow-list membership, then checks named anchors against cited fact `SearchText`. Failures change the affected output statement to `Unknown` and set `reviewRequired=true`. Anchor extraction is lexical and intentionally limited to quoted/qualified identifiers and identifiers explicitly adjacent to entity-kind words; it does not establish factual entailment.

## Provider implementations — Recovery Plan v1.2 Phase A

- `OpenAiCompatibleProvider` serves Gemini, Groq, OpenRouter, and NVIDIA through root `appbrief.providers.json` profiles. Cloud `modelId` values stay blank until explicitly selected. The profile key environment variable is the only credential source; provider errors use fixed safe messages and never include response bodies or exception text.
- `OllamaProvider` uses `/api/chat` with `stream=false`, JSON format, temperature, `num_predict`, and configurable `num_ctx`; `/api/tags` discovery returns an installed model tag. The production Ollama host/model remains unverified on this development PC.
- Transient failures get at most one retry; `Retry-After` is honored. Schema-invalid AISectionOutput receives at most one correction request containing validation errors. `GenerationResult` includes optional finish metadata while preserving old constructor call sites.
- `ScriptedMockHttpMessageHandler` drives offline protocol scenarios; it creates no socket. No provider was called live.

## Cloud/offline guardrails — Recovery Plan v1.2 Phase B

- New workspaces store `ProjectProcessingPolicy` with LocalOnly + Confidential defaults. Existing manifests without this optional field resolve to the same default. Workspace autosave preserves the policy.
- A cloud provider is allowed only for CloudAllowed + Synthetic projects with a timestamped opt-in and disclosure. LocalOnly also denies any configured non-loopback host before the request handler runs. The selected provider is the only provider used; no fallback is present.
- `ProviderStatus` reports mode, classification, provider ID and model; `ProviderRuntime.StatusFor(request)` reflects a per-request model override.
- Provider errors do not include response bodies or exception messages. API keys are resolved only from the profile-named environment variable, held on the request Authorization header, and are not written to profiles, workspace state, logs or result JSON. No provider logging surface exists in this implementation.
- `CitationValidator.ValidateJson` validates raw JSON before DTO deserialization. This catches malformed JSON and unknown fields; parseable schema-invalid statements are downgraded, while malformed text is rejected with zero accepted statements.

## ProviderCheck — Recovery Plan v1.2 Phase C

- `tools/AppBrief.ProviderCheck` loads the checked-in profile list and synthetic fixture and reuses `ProviderAccessGate`, the selected provider, `ContractSchemaValidator`, and `CitationValidator`.
- Cloud profiles require the explicit `--synthetic` switch. The CLI can override model/base URL, and resolves an empty Ollama model from gated `/api/tags` discovery. Remote Ollama endpoints are blocked in LocalOnly unless the operator explicitly selects synthetic mode.
- Each run creates one `verify-<profile>-<yyyyMMdd-HHmm>.json` artifact using `CreateNew`; output contains no API key. The summary reports model, elapsed time, token counts/rate, schema/citation counts, injected fake-ID and wrong-anchor checks, and optional nvidia-smi peak VRAM.
- The mock-profile offline smoke run returned a schema-valid 636-word section, 8/8 structurally valid and anchor-valid statements, and successful fake-ID/wrong-anchor probes. Live Ollama/cloud calls remain Not verified; the Product Owner must run production checks.

## Recovery deliverable mapping — thin-slice Phase A

- `RecoveryDeliverableMapping` maps legacy generator IDs 1, 2, 3, 4, 5, 15 to D02, D06, D07, D08, D09, D10. D01/D03/D04/D05 are currently unmapped because no generator was registered for those items at this step.
- The registry-driven plan uses `Planned` for registered generators and `NotSupportedYet` for unmapped documents. Runtime status overrides are restricted to the deliverable-plan schema enum and known IDs.
- Existing D06 output may embed database ERD imagery under Section 8; G01 maps to that current output reference. G02/G03 have no equivalent existing output. All diagram plan rows remain `Planned` until a workspace run reports otherwise.
- `RecoveryDeliverablePlanBuilder.CountRows` derives status totals from document and diagram rows; totals reconcile with the contract's ten documents and three diagrams.

## Recovery thin slice — D01 Project Overview

- Added registry ID 16 for D01 and mapped it to schema document type `ProjectOverview` (`DOC-16`). The mapping is a recovery deliverable mapping; legacy IDs 1/2/3/4/5/15 remain mapped to D02/D06/D07/D08/D09/D10. D03/D04/D05 remain unsupported.
- `WorkspaceProjectFile` adds optional `ProviderProfileId`, `ProviderModelTag`, and `AiReplayOnly`; old workspace files retain LocalOnly/Confidential and default to the Ollama profile. `PipelineRunHost` uses existing `IDocumentProducer` / `DocumentWritingStage`, with the provider kept behind `ProviderAccessGate`.
- `ProjectOverviewDocumentProducer` reads deterministic Fact Store facts, masks secret values, builds a token-bounded bundle with stable hash and allow-list, calls `ProjectSummary.v1`, validates raw JSON/citations, and stores/replays cache entries under `outputs/ai-cache`. Replay misses and provider/schema failures use Extracted-only facts with an explicit unavailability note.
- Added `ClassifiedParagraphElement` so AISectionOutput classification is preserved in DOCX labels and in the DocumentModel contract. EvidenceBased maps to wire `Extracted`; AIInference maps to `AIInference`; downgraded statements map to `Unknown` and include validator issue codes. DOCX remains editable OpenXML.
- End-to-end fixture run: 67 included evidence facts, estimated 7,928 input tokens of 8,000; mock-only, no network. DOCX schema errors: 0. Generated artifact path and extracted text are recorded in `docs/progress/PROGRESS.md` and the task report. Provider production/live behavior, full suite, and visual review remain Not verified.

## Product Owner approved oracle correction — Phase 1 (2026-11-28)

- **File:** `tests/AppBrief.Tests.App/RealEngineLiveRunTests.cs` (`RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters`)
- **Change 1 (`Entities` expectation):** Old value `7` -> New value `Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories).Length + 2` (`6`).
- **Reason:** `tests/fixtures/golden-webforms` contains 4 `.csproj` files (`1` `code.inventory` + `4` `code.csharp` + `1` `documents.write` = `6` work units). The prior `7` was caused by `LiveRunViewModel` double-counting `1` completed snapshot from `UpdateAggregates()` on top of `units.Count` (`6`), and Step 37's `FlushPending()` turned it into `2 + 6 = 8`. Fixing `LiveRunViewModel` to set `Entities` once from `units.Count` produces the true count `6`.

## Product Owner approved oracle correction — Phase 2 (2026-11-28)

- **File:** `tests/AppBrief.Tests.App/RealEngineLiveRunTests.cs` (`RealEngine_GoldenWebForms_EndsWithDoneStagesAndRealCounters`)
- **Change 2 (`ExpectedStageNames` & derived `expectedEntities`):** Old `ExpectedStageNames` `{ "extractors.code.inventory", "extractors.code.csharp", "documents.write" }` -> New `{ "extractors.code.inventory", "extractors.code.csharp", "extractors.code.webforms", "extractors.code.webservices", "documents.write" }`; `expectedEntities` = `1 + projectCount * (ExpectedStageNames.Length - 2) + 1` (`14`).
- **Reason:** `PipelineRunHost` now wires `WebFormsMarkupStage` and `WebServicesExtractorStage` behind source detection, and `tests/fixtures/golden-webforms` contains both WebForms markup (`.aspx`/`.ascx`/`.Master`) and `<system.serviceModel>`/`.asmx` services.

## Product Owner approved catalog test updates (2026-11-28)

- **Files:** `tests/AppBrief.Tests.App/DocumentsScreenTests.cs`, `tests/AppBrief.Tests.App/PlanCatalogTests.cs`, `tests/AppBrief.Tests.App/SingleSourceOfTruthTests.cs`, `tests/AppBrief.Tests.Unit/Documents/DeliverableCatalogTests.cs`
- **Reason:** Updated assertions from the legacy 16-item / `"2 now, 14 later"` / `{1, 2}` expectations to the unified 13-item `D01–D10 + G01–G03` deliverable catalog and 10 registered document IDs `{1,2,3,4,5,10,11,12,15,16}`.

## InputsViewModelTests — Supplied document parsing (2026-11-28)
- `SelectedFiles_ProduceOneStatusRowPerSelectionAndKeepRepeatedSelections` in `tests/AppBrief.Tests.App/InputsViewModelTests.cs` updated from `NotSupportedYet == 3` to `NotSupportedYet == 1` (`.svg`) and `Pending == 3` (`.sql` + `.md` added twice), reflecting `SuppliedDocumentParser` support for `.md`, `.txt`, `.docx`, `.xlsx`, `.pptx`, `.vsdx`, and `.pdf` (FR-INP-13: `.drawio` explicitly unsupported in Phase 1).
