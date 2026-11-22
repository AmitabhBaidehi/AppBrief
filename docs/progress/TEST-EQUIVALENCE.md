# Test Equivalence Map: Legacy FactRepositoryTests vs SqliteFactStoreTests

This document maps the 8 removed legacy tests from `FactRepositoryTests.cs` (commit `7604ea3`) to their equivalent implementations in `SqliteFactStoreTests.cs`. Any test marked **"no equivalent"** is ported directly to `SqliteFactStoreTests.cs` in Step 5 without weakening assertions.

| Legacy Test in `FactRepositoryTests.cs` | New Test in `SqliteFactStoreTests.cs` | Status / Notes |
|:---|:---|:---|
| `IdStability_AcrossSeparateProcesses_IsIdentical` | `Ids_KnownAnswerVectors_AreStable` | **Equivalent**: Tests deterministic SHA-256 ID derivation and cross-process stability across normalization cases and entity types. |
| `SameInput_InsertedInDifferentOrder_GivesIdenticalQueryOutput` | *no equivalent* (to be added in Step 4/5) | **To be ported**: Will test query outputs across multiple insertion permutations against `SqliteFactStore`. |
| `ReRunningInsert_NeverDuplicates_RespectsNFR_REL_04` | `ReRunUpsert_DoesNotDuplicateEntitiesOrRelationships_NFR_REL_04` | **Equivalent**: Asserts repeated runs and upserts do not duplicate entity or relationship counts. |
| `Migration_V0_To_V1_PreservesData` | `OlderVersionDatabase_MigratesToCurrentVersionPreservingData` | **Equivalent**: Asserts upgrading from v0 database preserves data and migrates to target schema version. |
| `CorruptFileDiagnostics_ProducesActionablePlainEnglishMessage` | *no equivalent* (to be added in Step 5) | **To be ported**: Directly tests `MigrationRunner.VerifyDatabaseIntegrity` on corrupt header files to ensure FR-REC-03 actionable diagnostics are returned. |
| `PrecedenceResolver_EnforcesCorrectLayerOrdering_Approved_Over_Correction_Over_Extracted_Over_Ai` | `PrecedenceResolution_ApprovedBeatsCorrectionBeatsExtractedBeatsAi_AndRecordsConflict` | **Equivalent**: Asserts the 4-layer hierarchy ($4 > 3 > 2 > 1$), preserves lower facts, and records conflict rows. |
| `SecretMasking_PlantedFakeSecret_CannotBePersistedThroughAnyPublicApi` | `Secrets_NeverStoredInRawForm_OnlyMaskedValuesAccepted` | **Equivalent**: Verifies planted secrets (connection strings, tokens, passwords) are masked before persistence in entity name, metadata, and relationships. |
| `CrashTest_UncommittedTransaction_StoreReopensWithNoPartialWrite` | `ExceptionInsideTransaction_LeavesZeroPartialRows_NFR_REL_01` | **Equivalent**: Asserts aborted or uncommitted transactions leave zero partial rows in the store. |
