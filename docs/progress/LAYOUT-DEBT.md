# Milestone M1: Layout Technical Debt Record

**Status Line:** M1: Parked, Not ready, AT-04 not met
**Generated Time (UTC):** 2026-11-25T20:20:33Z
**Target Milestone for Re-entry:** Before M5

## 1. Executive Summary & Re-entry Criteria

AT-04 remains **Not ready**: 6/6 fixtures now have a production strategy with zero checker/audit failures, but ref-06 has 17 crossings against a ceiling of 3; product-owner visual approval is also pending.

### Closure Criteria:
1. **Zero Automated Check Failures**: For every reference fixture (`ref-01` through `ref-06`), at least one production strategy (`InHouse` or `MsaglHybrid`) must achieve:
   - `DiagramChecker` error count = 0 (CHK-03 font budget failure excused only on confirmed `NeedsSplit` fixtures).
   - Independent `SvgAuditRunner` failure count = 0.
2. **Bounded Detour Ratio**: Maximum connector detour ratio $\le 3.0$ across all connectors.
3. **Edge Crossing Ceiling**: On `ref-06-stress`, total edge crossings must be $\le \text{MsaglRaw} + 3$ (currently MsaglRaw=0, ceiling is $\le 3$).
4. **Approval by Product Owner**: Complete visual review approval based on regenerated matrix and artifact inspection.
5. **NFR-PRF-06 Layout Benchmark**: The warm benchmark harness exists (`ReferenceDiagramSpikeTests.Benchmark_NfrPrf06_True25NodeDiagrams`); cold-start in a fresh process and 100-page DOCX generation are not verified against the proposed targets.

---

## 2. Per-Fixture Best Strategy Debt Status

| Fixture | Best Strategy | Checker Errors | Audit Failures | A1a (Fail/Pad) | Crossings | Bends | Max Detour | NeedsSplit | Status |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| `ref-01-project-dependency` | MsaglHybrid | 0 | 0 | 0 / 0 | 11 | 37 | 1.36 | NO | ZERO FAILURES |
| `ref-02-technology-stack` | InHouse | 0 | 0 | 0 / 0 | 12 | 60 | 2.34 | NO | ZERO FAILURES |
| `ref-03-erd-overview` | MsaglHybrid | 0 | 0 | 0 / 3 | 5 | 31 | 1.38 | YES | ZERO FAILURES |
| `ref-04-erd-subject-area` | MsaglHybrid | 0 | 0 | 0 / 0 | 2 | 28 | 1.11 | YES | ZERO FAILURES |
| `ref-05-object-dependency` | MsaglHybrid | 0 | 0 | 0 / 0 | 4 | 51 | 1.57 | YES | ZERO FAILURES |
| `ref-06-stress` | MsaglHybrid | 0 | 0 | 0 / 0 | 17 | 60 | 1.80 | YES | ZERO FAILURES |

---

## 3. Remaining Failures by Kind (Best Strategy per Fixture)

### `ref-01-project-dependency` (Best: MsaglHybrid)
- **Audit Findings:**
  - None
- **Checker Findings (Errors & Warnings):**
  - None

### `ref-02-technology-stack` (Best: InHouse)
- **Audit Findings:**
  - None
- **Checker Findings (Errors & Warnings):**
  - None

### `ref-03-erd-overview` (Best: MsaglHybrid)
- **Audit Findings:**
  - `A1a-LABEL-TOUCH-OWN-PADDED`: 3
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 13
  - `CHK-12a-LABEL-TOUCH-OWN-PADDED`: 3

### `ref-04-erd-subject-area` (Best: MsaglHybrid)
- **Audit Findings:**
  - None
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 67

### `ref-05-object-dependency` (Best: MsaglHybrid)
- **Audit Findings:**
  - None
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 25

### `ref-06-stress` (Best: MsaglHybrid)
- **Audit Findings:**
  - None
- **Checker Findings (Errors & Warnings):**
  - `CHK-03-FONTSIZE`: 51

---

## 4. Known Root Causes & Technical Diagnosis

The regenerated matrix and per-strategy JSON/SVG artifacts are the source of truth for current findings. 6/6 fixtures have a production strategy with zero checker/audit failures. Remaining closure work: reduce `ref-06-stress` crossings from 17 to 3 or fewer, complete the product-owner visual review, and verify the remaining milestone evidence listed above.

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
