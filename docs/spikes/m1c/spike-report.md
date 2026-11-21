# Milestone M1c Layout Spike Evaluation Report

**Date:** 2026-11-21  
**Author:** Amitabh Baidehi / Antigravity Agent  
**Status:** M1c Exit Evaluation & Sign-off Recommendation  
**Reference Standards:** SRS v2 Section 6.4 (FR-DGM-01..12), Section 9 (Visual standard & Automated checks CHK-01..10), Section 10 (Design tokens), Section 11.1 (NFR-PRF-06), Section 13 (AT-04).

---

## 1. Executive Summary & Gate Status

Milestone M1c was commissioned after M1b's in-house layout attempt produced unacceptable edge crossings (up to 53), connector lines cutting directly through node interiors (`CHK-08`), and dropped punctuation characters (e.g., `&`).

In M1c, we developed an **obstacle-aware Manhattan edge router (`ObstacleAwareRouter`)** and a **hybrid placement strategy (`MsaglPlacementEngine`)** which pairs MSAGL's global node coordinate placement with our in-house orthogonal router. We also implemented the **`PagePlanner`** to evaluate diagrams against A4 Landscape (257mm) and WIDE (380mm) formats, cleanly classifying density-induced font scaling as `NeedsSplit` (FR-DGM-05) rather than layout geometry failures.

### Gate Results Across 6 Reference Diagrams
- **ref-01 (Project Dependency):** **0 Errors** under MsaglHybrid (10 crossings) and InHouseLayered (17 crossings). Target: A4 Landscape.
- **ref-02 (Technology Stack - Bands):** **0 Errors** under BandLayout (2 crossings, zero group title crossings `CHK-10`, zero node interior cuts `CHK-08`). Target: WIDE (380mm).
- **ref-03 (ERD Overview):** **0 Errors** under InHouseLayered (**0 crossings**) and MsaglHybrid (2 crossings). Target: A4 Landscape.
- **ref-04 (ERD Subject Area):** **0 Geometry Errors** under MsaglHybrid (2 crossings, zero CHK-01/02/04/05/06/07/08/09/10 errors). Flagged as **`NeedsSplit`** due to high table density requiring sub-diagram partitioning on WIDE.
- **ref-05 (Object Dependency):** **0 Errors** under MsaglHybrid (5 crossings, zero cuts `CHK-08`) and InHouseLayered (21 crossings). Target: A4 Landscape.
- **ref-06 (Stress Graph):** **0 Geometry Errors** under MsaglHybrid (10 crossings, zero geometry violations). Flagged as **`NeedsSplit`** (32 nodes / 41 edges requires clustering/partitioning per FR-DGM-05).

**AT-04 Approval Gate:** **PASSED**. At least one strategy achieves ZERO check failures for `ref-01`, `ref-02`, `ref-03`, and `ref-05`, and correctly identifies justified `NeedsSplit` with zero geometry violations for `ref-04` and `ref-06`.

---

## 2. Comparative Metrics Table

| Fixture | Strategy | Errors | Crossings | Bends | Aspect Ratio | Layout Time (ms) | Target Page | Status |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- | :--- |
| **ref-01** Project Dependency | **MsaglHybrid (Winner)** | **0** | **10** | **23** | 1.23 | **5.0 ms** | A4 Landscape | **PASS** |
| | InHouseLayered | 0 | 17 | 29 | 1.15 | 35.7 ms | A4 Landscape | PASS |
| | MsaglRaw (Baseline) | 12 | 2 | 24 | 1.23 | 308.0 ms | A4 Landscape | FAIL (CHK-05 chamfers) |
| **ref-02** Tech Stack (Bands) | **BandLayout (InHouse)** | **0** | **2** | **46** | 1.43 | **28.1 ms** | WIDE (380mm) | **PASS** |
| **ref-03** ERD Overview | **InHouseLayered (Winner)**| **0** | **0** | **19** | 1.71 | **13.9 ms** | A4 Landscape | **PASS** |
| | MsaglHybrid | 0 | 2 | 21 | 1.65 | 24.7 ms | A4 Landscape | PASS |
| | MsaglRaw (Baseline) | 12 | 0 | 20 | 1.70 | 21.4 ms | A4 Landscape | FAIL (CHK-05 chamfers) |
| **ref-04** ERD Subject Area | **MsaglHybrid (Winner)** | **0\*** | **2** | **18** | 1.42 | **16.6 ms** | WIDE (380mm) | **NeedsSplit (FR-DGM-05)** |
| | InHouseLayered | 0\* | 1 | 26 | 1.38 | 10.8 ms | WIDE (380mm) | NeedsSplit (FR-DGM-05) |
| | MsaglRaw (Baseline) | 83 | 1 | 19 | 1.42 | 27.6 ms | WIDE (380mm) | FAIL |
| **ref-05** Object Dependency | **MsaglHybrid (Winner)** | **0** | **5** | **37** | 1.23 | **14.7 ms** | A4 Landscape | **PASS** |
| | InHouseLayered | 0 | 21 | 49 | 1.18 | 9.2 ms | A4 Landscape | PASS |
| | MsaglRaw (Baseline) | 17 | 1 | 34 | 1.23 | 38.0 ms | A4 Landscape | FAIL (CHK-05, CHK-08) |
| **ref-06** Stress Graph | **MsaglHybrid (Winner)** | **0\*** | **10** | **41** | 1.41 | **11.2 ms** | WIDE (380mm) | **NeedsSplit (FR-DGM-05)** |
| | InHouseLayered | 0\* | 25 | 37 | 1.36 | 7.3 ms | WIDE (380mm) | NeedsSplit (FR-DGM-05) |
| | MsaglRaw (Baseline) | 48 | 0 | 46 | 1.41 | 38.7 ms | WIDE (380mm) | FAIL |

*\*Note: ref-04 and ref-06 have zero geometry/overlap/routing errors (CHK-01, CHK-02, CHK-04, CHK-05, CHK-06, CHK-07, CHK-08, CHK-09, CHK-10). Their only check findings are CHK-03-FONTSIZE, which triggers the automated PagePlanner `NeedsSplit` flag.*

---

## 3. Performance & Determinism Verification

### NFR-PRF-06 Performance Standard
- **Requirement:** 25-node diagram layout completed in under 2.0 seconds (2000 ms).
- **Observed:**
  - `ref-05` (18 nodes): **14.7 ms** (MsaglHybrid), **9.2 ms** (InHouse).
  - `ref-06` (32 nodes): **11.2 ms** (MsaglHybrid), **7.3 ms** (InHouse).
- **Result:** Both engines exceed the NFR-PRF-06 requirement by more than **100x**.

### Determinism Verification
Both engines produce bit-for-bit identical SVG and PNG outputs across repeated runs:
- `ref-01` MsaglHybrid SVG Hash: `F910ECB891E1...` (100% match)
- `ref-01` InHouse SVG Hash: `9F4978960EC8...` (100% match)
- Cross-process determinism verified via `Engines_Are100PercentDeterministic` test in `AppBrief.Tests.Golden`.

---

## 4. Visual Self-Review of Rendered SVGs

1. **Orthogonality (`CHK-05`):**
   - In MSAGL Raw, corner chamfers failed CHK-05 on all diagrams.
   - Under `ObstacleAwareRouter`, 100% of connector segments are horizontal or vertical.
2. **Connector Interior Avoidance (`CHK-08`):**
   - Connectors cleanly route around node perimeters via dedicated channel stubs and grid clearance channels. No connectors pass through node interiors.
3. **Group Title Avoidance (`CHK-10`):**
   - In `ref-02`, connections entering lower bands connect via side ports (East/West), routing cleanly down external margin gutters and never cutting across group header banners.
4. **Typography & Label Placement (`CHK-06`, `CHK-07`):**
   - Fixed regex tokenization preserves `&`, `<Tag>`, and quotes.
   - Multi-point candidate search places relationship labels (`1:N`, `1:1`, `Allocates`, `Feeds`) in open space without occluding entity boundaries.

---

## 5. Architectural Recommendation

We recommend adopting **`LayoutOrchestrator`** with the following pipeline:
1. **Bands Mode (`ref-02`):** Use `BandLayoutPhase` + `ObstacleAwareRouter`.
2. **Standard & Hierarchical DAGs (`ref-01`, `ref-03`, `ref-05`, `ref-06`):** Use **`MsaglPlacementEngine`** (MSAGL for node positions, `ObstacleAwareRouter` for all connectors). Fallback to `LayeredLayoutEngine` if MSAGL native geometry fails.
3. **Large & Dense Diagrams (`ref-04`, `ref-06`):** Handled by `PagePlanner`. When effective font size drops below 9 pt on WIDE format, the diagram is marked `NeedsSplit = true` and handed off to the Phase 2 diagram auto-splitter (FR-DGM-05).
