# Traceability reconciliation for SRS v2.1

**Date:** 2026-11-26  
**Sources:** `docs/AppBrief_Software_Requirements_Specification_v2.docx` (document identifies itself as version 2.1) and the current `docs/progress/PROGRESS.md` lifecycle/evidence record.

## Result

The SRS requirement index contains **289 unique IDs**. The previous traceability CSV had **158 IDs**; every one matched the SRS index. All **144 P1 IDs** were already present (**0 P1 ID gaps**). The remaining **131 IDs** were P2/P3 items that had no row: **95 P2** and **36 P3**. They are now included in `p1-traceability.csv` as `Parked`, with implementation `Deferred` and acceptance `Not Tested`, because Progress.md places these phases after Phase 1.

The updated CSV now maps **289 / 289 SRS IDs**, with no duplicate IDs and no CSV IDs outside the SRS index. Requirement statements, priorities, and phases for added rows come from the SRS. Existing rows and their historical status values/evidence were preserved; M14 explicitly says those legacy status cells must not be treated as current implementation status. Existing structured mascot evidence remains intact.

## Status interpretation and open reconciliation

This reconciliation closes the **ID and phase coverage gap**. It does not certify the implementation/acceptance state of every existing P1 row: legacy `Partial` is ambiguous under the Progress.md lifecycle policy, and this pass did not re-audit every implementation and asserting test. Those rows remain at their recorded evidence/status until a bounded, evidence-based status review. New P2/P3 rows carry separate implementation and acceptance states in the evidence cell to preserve the required five-field CSV schema and its existing structural guard.

## Phase counts

| SRS phase | IDs | Traceability treatment |
|---|---:|---|
| P1 | 144 | Already mapped; retain current evidence/status pending requirement-by-requirement evidence review |
| P2 | 95 | Parked; Implementation: Deferred; Acceptance: Not Tested |
| P3 | 36 | Parked; Implementation: Deferred; Acceptance: Not Tested |
| **Total** | **289** | **All indexed SRS IDs mapped** |

**Next planned implementation item:** FR-GEN-02, per-document selection and input-supported default selection, after confirming its P1 implementation evidence in the focused requirement task.
