# Milestone M1e Truthful Baseline Matrix

**Milestone Status:** Not ready  
**Evaluation Time (UTC):** 2026-11-22T05:30:00Z  
**System Environment:** Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz (4 cores / 8 threads), 15.9 GB RAM, Microsoft Windows 11 Pro (10.0.26300), .NET 10.0.404  

## Summary Matrix

| Fixture | Nodes/Edges | Strategy | Checker Findings | Audit Findings | Crossings | Bends | Max Detour | Page | NeedsSplit | Status |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| ref-01-project-dependency | 12/13 | InHouse | CHK-11-COLLINEAR-BORDER (1)<br>CHK-13-SHARED-TRACK (7) | A3-COLLINEAR-BORDER (1)<br>A4-SHARED-TRACK (7) | 12 | 25 | 1.32 | WIDE (10.0pt) | NO | **FAILURES: 16** |
| ref-01-project-dependency | 12/13 | MsaglHybrid | CHK-13-SHARED-TRACK (6) | A4-SHARED-TRACK (6) | 3 | 19 | 1.10 | WIDE (10.0pt) | NO | **FAILURES: 12** |
| ref-01-project-dependency | 12/13 | MsaglRaw | CHK-05-ORTHOGONAL (12) | A8-ORTHOGONALITY (12) | 2 | 24 | 1.00 | WIDE (10.0pt) | NO | **FAILURES: 24** |
| ref-02-technology-stack | 20/13 | InHouse | CHK-11-COLLINEAR-BORDER (1)<br>CHK-13-SHARED-TRACK (7) | A3-COLLINEAR-BORDER (1)<br>A4-SHARED-TRACK (7)<br>A7-DETOUR-RATIO (1) | 12 | 51 | 3.68 | WIDE (9.1pt) | NO | **FAILURES: 17** |
| ref-02-technology-stack | 20/13 | MsaglHybrid | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | `N/A` |
| ref-02-technology-stack | 20/13 | MsaglRaw | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | `N/A` |
| ref-03-erd-overview | 10/10 | InHouse | CHK-12c-NODE-TEXT-TOUCH (6)<br>CHK-12a-LABEL-TOUCH-OWN (5)<br>CHK-12b-LABEL-TOUCH-OTHER (1)<br>CHK-13-SHARED-TRACK (1) | A1c-NODE-TEXT-TOUCH (6)<br>A1a-LABEL-TOUCH-OWN (6)<br>A4-SHARED-TRACK (1) | 0 | 19 | 1.12 | WIDE (10.0pt) | NO | **FAILURES: 26** |
| ref-03-erd-overview | 10/10 | MsaglHybrid | CHK-06-LABELCROSS (1)<br>CHK-11-COLLINEAR-BORDER (1)<br>CHK-12b-LABEL-TOUCH-OTHER (3)<br>CHK-12c-NODE-TEXT-TOUCH (5)<br>CHK-12a-LABEL-TOUCH-OWN (6)<br>CHK-13-SHARED-TRACK (2) | A1c-NODE-TEXT-TOUCH (5)<br>A1a-LABEL-TOUCH-OWN (7)<br>A1b-LABEL-TOUCH-OTHER (2)<br>A3-COLLINEAR-BORDER (1)<br>A4-SHARED-TRACK (2) | 1 | 20 | 1.75 | WIDE (10.0pt) | NO | **FAILURES: 35** |
| ref-03-erd-overview | 10/10 | MsaglRaw | CHK-05-ORTHOGONAL (10)<br>CHK-06-LABELCROSS (2)<br>CHK-12b-LABEL-TOUCH-OTHER (3)<br>CHK-12a-LABEL-TOUCH-OWN (9) | A8-ORTHOGONALITY (10)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1b-LABEL-TOUCH-OTHER (2) | 0 | 20 | 1.00 | WIDE (9.1pt) | NO | **FAILURES: 46** |
| ref-04-erd-subject-area | 12/12 | InHouse | CHK-03-FONTSIZE (67)<br>CHK-12c-NODE-TEXT-TOUCH (19)<br>CHK-12b-LABEL-TOUCH-OTHER (4)<br>CHK-12a-LABEL-TOUCH-OWN (2)<br>CHK-13-SHARED-TRACK (3) | A1a-LABEL-TOUCH-OWN (2)<br>A1c-NODE-TEXT-TOUCH (19)<br>A1b-LABEL-TOUCH-OTHER (4)<br>A4-SHARED-TRACK (3)<br>A7-DETOUR-RATIO (1) | 2 | 26 | 4.20 | WIDE (7.5pt) | YES | **FAILURES: 57** |
| ref-04-erd-subject-area | 12/12 | MsaglHybrid | CHK-03-FONTSIZE (67)<br>CHK-12c-NODE-TEXT-TOUCH (18)<br>CHK-12a-LABEL-TOUCH-OWN (2)<br>CHK-12b-LABEL-TOUCH-OTHER (1) | A1a-LABEL-TOUCH-OWN (2)<br>A1c-NODE-TEXT-TOUCH (18)<br>A1b-LABEL-TOUCH-OTHER (1)<br>A7-DETOUR-RATIO (1) | 2 | 18 | 4.20 | WIDE (7.4pt) | YES | **FAILURES: 43** |
| ref-04-erd-subject-area | 12/12 | MsaglRaw | CHK-03-FONTSIZE (67)<br>CHK-05-ORTHOGONAL (11)<br>CHK-06-LABELCROSS (1)<br>CHK-07-LABEL-OVERFLOW (4)<br>CHK-12a-LABEL-TOUCH-OWN (10)<br>CHK-12c-NODE-TEXT-TOUCH (2) | A8-ORTHOGONALITY (11)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1c-NODE-TEXT-TOUCH (2)<br>A6-TEXT-OVERFLOW (18) | 1 | 19 | 1.23 | WIDE (7.4pt) | YES | **FAILURES: 69** |
| ref-05-object-dependency | 25/23 | InHouse | CHK-12c-NODE-TEXT-TOUCH (1)<br>CHK-13-SHARED-TRACK (2) | A1c-NODE-TEXT-TOUCH (1)<br>A4-SHARED-TRACK (2) | 20 | 49 | 1.13 | WIDE (10.0pt) | NO | **FAILURES: 6** |
| ref-05-object-dependency | 25/23 | MsaglHybrid | CHK-12c-NODE-TEXT-TOUCH (2)<br>CHK-13-SHARED-TRACK (2) | A1c-NODE-TEXT-TOUCH (2)<br>A4-SHARED-TRACK (2) | 4 | 33 | 1.15 | WIDE (9.3pt) | NO | **FAILURES: 8** |
| ref-05-object-dependency | 25/23 | MsaglRaw | CHK-05-ORTHOGONAL (17) | A8-ORTHOGONALITY (17) | 1 | 34 | 1.00 | WIDE (9.4pt) | NO | **FAILURES: 34** |
| ref-06-stress | 25/24 | InHouse | CHK-03-FONTSIZE (50)<br>CHK-12c-NODE-TEXT-TOUCH (6)<br>CHK-13-SHARED-TRACK (3) | A1c-NODE-TEXT-TOUCH (6)<br>A4-SHARED-TRACK (3) | 22 | 35 | 1.64 | WIDE (5.6pt) | YES | **FAILURES: 18** |
| ref-06-stress | 25/24 | MsaglHybrid | CHK-03-FONTSIZE (51)<br>CHK-12c-NODE-TEXT-TOUCH (14)<br>CHK-13-SHARED-TRACK (9) | A1c-NODE-TEXT-TOUCH (14)<br>A4-SHARED-TRACK (9) | 5 | 43 | 1.53 | WIDE (6.2pt) | YES | **FAILURES: 46** |
| ref-06-stress | 25/24 | MsaglRaw | CHK-03-FONTSIZE (25)<br>CHK-05-ORTHOGONAL (23) | A8-ORTHOGONALITY (23) | 0 | 46 | 1.00 | WIDE (3.9pt) | YES | **FAILURES: 46** |

## NFR-PRF-06 Layout Benchmark (25-Node True Diagrams)

| Fixture | Nodes/Edges | In-House Median | In-House Max | Hybrid Median | Hybrid Max | SLA Threshold | Result |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| ref-05-object-dependency | 25/23 | 13.56 ms | 25.07 ms | 10.37 ms | 16.18 ms | < 2000 ms | **PASS** |
| ref-06-stress | 25/24 | 7.63 ms | 10.79 ms | 10.59 ms | 11.12 ms | < 2000 ms | **PASS** |

## Checker Gaps

### CHK-05 vs A8-ORTHOGONALITY (Chamfer / Orthogonality Check)
- **Description:** MSAGL Raw produces 45° diagonal chamfers on corners. DiagramChecker CHK-05-ORTHOGONAL flags them as internal errors; upgraded independent audit A8-ORTHOGONALITY now independently flags every non-horizontal/vertical segment.
- **Evidence / Occurrence:** Occurs across all MSAGL Raw runs (ref-01: 12, ref-03: 10, ref-04: 11, ref-05: 17, ref-06: 23). Zero occurrences on InHouse and MsaglHybrid.

### A7-DETOUR-RATIO (Audit-Only Metric)
- **Description:** Audit flags connectors whose actual length exceeds 3x the Manhattan bounding box distance (A7-DETOUR-RATIO). DiagramChecker currently only tracks total bends and crossings, without computing individual connector detour ratios.
- **Evidence / Occurrence:** ref-02 (ratio 3.68 on InHouse, MsaglHybrid, MsaglRaw), ref-04 (ratio 4.20 on InHouse, MsaglHybrid).

### CHK-03-FONTSIZE vs Audit (Checker-Only Target Budget Check)
- **Description:** DiagramChecker CHK-03 evaluates minimum font size against target page print budget (9 pt threshold). SvgAudit inspects static geometric element properties and text boxes, leaving page budget planning to PagePlanner.
- **Evidence / Occurrence:** ref-04 (67 node text labels) and ref-06 (25-51 labels) flagged in DiagramChecker when uncompacted diagram width exceeds WIDE budget.

### CHK-06-LABELCROSS / CHK-07-LABEL-OVERFLOW vs A1/A6 (Label Collisions & Overflow)
- **Description:** DiagramChecker CHK-06 detects connectors crossing edge label shapes, while SvgAudit A1a/A1b checks exact connector segments intersecting text bounding boxes. SvgAudit A6 detects text overflowing shape bounding boxes (e.g. MSAGL Raw on ref-04 where text extends outside unpadded MSAGL node bounds).
- **Evidence / Occurrence:** ref-03 (CHK-06 in MsaglHybrid/Raw), ref-04 (CHK-07 x4 and A6 x18 in MsaglRaw).
