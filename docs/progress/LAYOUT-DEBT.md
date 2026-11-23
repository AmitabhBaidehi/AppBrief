# Milestone M1: Layout Technical Debt Record

**Status Line:** M1: Parked, Not ready, AT-04 not met
**Generated Time (UTC):** 2026-11-22T09:39:41Z
**Target Milestone for Re-entry:** Before M5

## 1. Executive Summary & Re-entry Criteria

Per the Product Owner directive and Spike AT-04 requirements ("Zero automated check failures and approval by the product owner"), the diagram layout spike is **parked as Not Ready**.
Work on layout engines, routing, and checkers is paused to allow Milestone M2 (Fact Store) to proceed on schedule.

### Re-entry Criteria (Required to Unpark before M5):
1. **Zero Automated Check Failures**: For every reference fixture (`ref-01` through `ref-06`), at least one production strategy (`InHouse` or `MsaglHybrid`) must achieve:
   - `DiagramChecker` error count = 0 (CHK-03 font budget failure excused only on confirmed `NeedsSplit` fixtures).
   - Independent `SvgAuditRunner` failure count = 0.
2. **Bounded Detour Ratio**: Maximum connector detour ratio $\le 3.0$ across all connectors.
3. **Edge Crossing Ceiling**: On `ref-06-stress`, total edge crossings must be $\le \text{MsaglRaw} + 3$ (currently MsaglRaw=0, ceiling is $\le 3$).
4. **Approval by Product Owner**: Complete visual review approval based on regenerated matrix and artifact inspection.
5. **NFR-PRF-06 Layout Benchmark Harness**: Implement dedicated benchmark harness measuring warm median/max and cold-start in a fresh process against SRS target ("Under 2 seconds, and under 60 seconds", Should, P1). Currently: a harness exists - `ReferenceDiagramSpikeTests.Benchmark_NfrPrf06_True25NodeDiagrams` (Category=Slow, warm median and max over 5 runs per fixture; cold start in a fresh process is not measured). Measured 2026-11-23: ref-05 hybrid median 11.45 ms / max 15.57 ms, in-house median 10.13 ms / max 37.43 ms; ref-06-stress hybrid median 12.85 ms / max 16.41 ms, in-house median 8.43 ms / max 9.15 ms. The 100-page DOCX half of the requirement is not measured, and AT-04 (zero check failures plus PO approval) is still not met.

---

## 2. Per-Fixture Best Strategy Debt Status

| Fixture | Best Strategy | Checker Errors | Audit Failures | A1a (Fail/Pad) | Crossings | Bends | Max Detour | NeedsSplit | Status |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `ref-01-project-dependency` | MsaglHybrid | 7 | 7 | 0 / 0 | 6 | 19 | 1.00 | NO | FAIL (C: 7, A: 7) |
| `ref-02-technology-stack` | InHouse | 13 | 11 | 0 / 0 | 14 | 51 | 3.59 | NO | FAIL (C: 13, A: 11) |
| `ref-03-erd-overview` | InHouse | 8 | 8 | 0 / 2 | 1 | 19 | 1.12 | NO | FAIL (C: 8, A: 8) |
| `ref-04-erd-subject-area` | MsaglHybrid | 14 | 14 | 5 / 0 | 2 | 18 | 1.00 | YES | FAIL (C: 14, A: 14) |
| `ref-05-object-dependency` | MsaglHybrid | 4 | 4 | 0 / 0 | 4 | 35 | 1.00 | NO | FAIL (C: 4, A: 4) |
| `ref-06-stress` | MsaglHybrid | 13 | 13 | 0 / 0 | 14 | 40 | 1.32 | YES | FAIL (C: 13, A: 13) |

---

## 3. Remaining Failures by Kind (Best Strategy per Fixture)

### `ref-01-project-dependency` (Best: MsaglHybrid)
- **Audit Findings:**
  - `A1c-NODE-TEXT-TOUCH`: 6
  - `A3-COLLINEAR-BORDER`: 1
- **Checker Findings (Errors & Warnings):**
  - `CHK-11-COLLINEAR-BORDER`: 1
  - `CHK-12c-NODE-TEXT-TOUCH`: 6

### `ref-02-technology-stack` (Best: InHouse)
- **Audit Findings:**
  - `A1d-GROUP-TITLE-TOUCH`: 2
  - `A3-COLLINEAR-BORDER`: 1
  - `A4-SHARED-TRACK`: 7
  - `A7-DETOUR-RATIO`: 1
- **Checker Findings (Errors & Warnings):**
  - `CHK-10-GROUP-TITLE`: 2
  - `CHK-11-COLLINEAR-BORDER`: 1
  - `CHK-12d-GROUP-TITLE-TOUCH`: 2
  - `CHK-13-SHARED-TRACK`: 7
  - `CHK-14-DETOUR-RATIO`: 1

### `ref-03-erd-overview` (Best: InHouse)
- **Audit Findings:**
  - `A1a-LABEL-TOUCH-OWN-PADDED`: 2
  - `A1b-LABEL-TOUCH-OTHER`: 1
  - `A1c-NODE-TEXT-TOUCH`: 6
  - `A4-SHARED-TRACK`: 1
- **Checker Findings (Errors & Warnings):**
  - `CHK-12a-LABEL-TOUCH-OWN-PADDED`: 2
  - `CHK-12b-LABEL-TOUCH-OTHER`: 1
  - `CHK-12c-NODE-TEXT-TOUCH`: 6
  - `CHK-13-SHARED-TRACK`: 1

### `ref-04-erd-subject-area` (Best: MsaglHybrid)
- **Audit Findings:**
  - `A1a-LABEL-TOUCH-OWN`: 5
  - `A1c-NODE-TEXT-TOUCH`: 9
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 67
  - `CHK-12a-LABEL-TOUCH-OWN`: 5
  - `CHK-12c-NODE-TEXT-TOUCH`: 9

### `ref-05-object-dependency` (Best: MsaglHybrid)
- **Audit Findings:**
  - `A1c-NODE-TEXT-TOUCH`: 3
  - `A4-SHARED-TRACK`: 1
- **Checker Findings (Errors & Warnings):**
  - `CHK-12c-NODE-TEXT-TOUCH`: 3
  - `CHK-13-SHARED-TRACK`: 1

### `ref-06-stress` (Best: MsaglHybrid)
- **Audit Findings:**
  - `A1c-NODE-TEXT-TOUCH`: 9
  - `A4-SHARED-TRACK`: 4
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 51
  - `CHK-12c-NODE-TEXT-TOUCH`: 9
  - `CHK-13-SHARED-TRACK`: 4

---

## 4. Known Root Causes & Technical Diagnosis

1. **A1c Connector Penetration of Node Bodies & Text Corridors**:
   - Connectors enter and traverse directly through the interior of node rectangles and column text rows before making an orthogonal turn to their destination port.
   - Example: On `ref-03` InHouse, `sa_auth->sa_audit` routes along X=400.0, passing from Y=45.0 to Y=115.0 directly through the body and title text of its own destination node `sa_audit` (rect: `(280.0, 45.0, 160.0, 70.0)`).
   - Similar physical penetrations occur on `ref-04` (`tbl_order_items`, `tbl_customers`) and `ref-06` (`n_dst_1`).
   - *Remediation when unparked*: Channel router must treat the entire uninflated node bounding box as an impassable obstacle during Manhattan channel selection, forcing all entry/exit paths into perimeter gutters.

2. **A4 / CHK-13 Shared Tracks in Narrow Channels**:
   - When multiple connectors share a channel with narrow clearance ($\le 24\text{ px}$ between adjacent nodes), nudging with $\ge 4\text{ px}$ track spacing is rejected by collision checks to avoid breaching node bounding boxes.
   - Example: On `ref-01`, `prj_core`, `prj_ext_code`, `prj_factstore`, and `prj_pipeline` all route into `prj_contracts` across Y=306.40. Shifting them vertically conflicts with `prj_core` (Y=271) or `prj_diagrams` (Y=330).
   - Example: On `ref-02`, multi-edge fan-outs through the 35 px band gutter channel lead to 7 overlapping collinear track pairs.
   - *Remediation when unparked*: Introduce minimum channel expansion in `LayeredLayoutEngine` and expand gutter spacing in banded layout.

3. **CHK-03 Font Size on NeedsSplit Fixtures**:
   - High-density diagrams (`ref-04` with 12 wide ERD tables and `ref-06` with 25 nodes) exceed single-page WIDE width budgets when uncompacted, dropping minimum text size below the 9.0 pt readability threshold.
   - *Remediation when unparked*: Implement multi-page partitioning / sub-diagram clustering before rendering.

---

## 5. Possible Regressions from Step 3 (Track Nudging & Hub Port Distribution)

Comparison between commit `151038e` (Step 2) and `HEAD` (recorded in `M1E-REGRESSION.md`):
- **A1c / CHK-12c Node Text Touches**:
  - `ref-01` InHouse and MsaglHybrid increased by +6 (from 0 to 6) due to nudged segments shifting into node text regions.
  - `ref-05` InHouse increased by +6 (from 1 to 7) and MsaglHybrid by +1 (from 2 to 3).
  - `ref-06` InHouse increased by +6 (from 6 to 12).
- **Edge Crossings**:
  - `ref-01` InHouse increased by +6 (12 -> 18) and MsaglHybrid by +3 (3 -> 6).
  - `ref-02` InHouse increased by +2 (12 -> 14).
  - `ref-03` InHouse increased by +1 (0 -> 1).
  - `ref-06` MsaglHybrid increased by +9 (5 -> 14) as nudging diverged parallel routes.
- **Total Bends & Max Detour**:
  - `ref-03` MsaglHybrid bends increased by +2 (20 -> 22).
  - `ref-05` InHouse bends increased by +2 (49 -> 51) and Max Detour ratio increased by +0.13 (1.13 -> 1.26).
  - `ref-05` MsaglHybrid bends increased by +2 (33 -> 35).
- **Border / Label Touches**:
  - `ref-01` InHouse A8 increased by +1 (0 -> 1); MsaglHybrid A3 increased by +1 (0 -> 1).
  - `ref-03` MsaglHybrid A1b increased by +1 (1 -> 2).
  - `ref-04` InHouse A1a (fail) increased by +1 (5 -> 6) and A1b increased by +1 (3 -> 4).
  - `ref-05` InHouse A8 increased by +2 (0 -> 2).
