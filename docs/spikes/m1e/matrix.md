# Milestone M1e Truthful Baseline Matrix

**Milestone Status:** Not ready  
**Evaluation Time (UTC):** 2026-11-22T09:39:41Z  
**System Environment:** Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz (4 cores / 8 threads), 15.9 GB RAM, Microsoft Windows 11 Pro (10.0.26300), .NET 10.0.404  

**Determinism & Artefacts:** Compared 72 total files across 2 separate OS processes (36 visual SVG+PNG, 16 distinct SVG, 16 distinct PNG; 16 distinct checks JSON, 16 distinct audit JSON). Stripped fields: Metrics.LayoutTimeMs (in checks.json). Differences count: 0. Verified deterministic: True.

> **Failure Definition:** `Status = FAIL` if either Checker failures (excl. info and excused CHK-03 on NeedsSplit) > 0 OR Audit failures (excl. info) > 0. Info items (e.g. padded labels CHK-12a-LABEL-TOUCH-OWN-PADDED / A1a-LABEL-TOUCH-OWN-PADDED) and font size CHK-03 on fixtures flagged NeedsSplit=YES are excluded from failure totals.

## Summary Matrix

| Fixture | Nodes/Edges | Strategy | Checker Findings | Audit Findings | Checker failures (excl. info & excused CHK-03) | Audit failures (excl. info) | A1a (Fail / Padded) | Crossings | Bends | Max Detour | Page | NeedsSplit | Status |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| ref-01-project-dependency | 12/13 | InHouse | CHK-05-ORTHOGONAL (1)<br>CHK-12c-NODE-TEXT-TOUCH (6)<br>CHK-13-SHARED-TRACK (1) | A8-ORTHOGONALITY (1)<br>A1c-NODE-TEXT-TOUCH (6)<br>A4-SHARED-TRACK (1) | 8 | 8 | 0 / 0 | 18 | 18 | 1.08 | WIDE (10.0pt) | NO | **FAIL** (C: 8, A: 8) |
| ref-01-project-dependency | 12/13 | MsaglHybrid | CHK-11-COLLINEAR-BORDER (1)<br>CHK-12c-NODE-TEXT-TOUCH (6) | A1c-NODE-TEXT-TOUCH (6)<br>A3-COLLINEAR-BORDER (1) | 7 | 7 | 0 / 0 | 6 | 19 | 1.00 | WIDE (10.0pt) | NO | **FAIL** (C: 7, A: 7) |
| ref-01-project-dependency | 12/13 | MsaglRaw | CHK-05-ORTHOGONAL (12) | A8-ORTHOGONALITY (12) | 12 | 12 | 0 / 0 | 2 | 24 | 1.00 | WIDE (10.0pt) | NO | **FAIL** (C: 12, A: 12) |
| ref-02-technology-stack | 20/13 | InHouse | CHK-10-GROUP-TITLE (2)<br>CHK-11-COLLINEAR-BORDER (1)<br>CHK-12d-GROUP-TITLE-TOUCH (2)<br>CHK-14-DETOUR-RATIO (1)<br>CHK-13-SHARED-TRACK (7) | A1d-GROUP-TITLE-TOUCH (2)<br>A3-COLLINEAR-BORDER (1)<br>A4-SHARED-TRACK (7)<br>A7-DETOUR-RATIO (1) | 13 | 11 | 0 / 0 | 14 | 51 | 3.59 | WIDE (9.1pt) | NO | **FAIL** (C: 13, A: 11) |
| ref-02-technology-stack | 20/13 | MsaglHybrid | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | - | - | - | `N/A` |
| ref-02-technology-stack | 20/13 | MsaglRaw | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | - | - | - | `N/A` |
| ref-03-erd-overview | 10/10 | InHouse | CHK-12c-NODE-TEXT-TOUCH (6)<br>CHK-12a-LABEL-TOUCH-OWN-PADDED (2)<br>CHK-12b-LABEL-TOUCH-OTHER (1)<br>CHK-13-SHARED-TRACK (1) | A1c-NODE-TEXT-TOUCH (6)<br>A1a-LABEL-TOUCH-OWN-PADDED (2)<br>A1b-LABEL-TOUCH-OTHER (1)<br>A4-SHARED-TRACK (1) | 8 | 8 | 0 / 2 | 1 | 19 | 1.12 | WIDE (10.0pt) | NO | **FAIL** (C: 8, A: 8) |
| ref-03-erd-overview | 10/10 | MsaglHybrid | CHK-11-COLLINEAR-BORDER (1)<br>CHK-12c-NODE-TEXT-TOUCH (5)<br>CHK-12a-LABEL-TOUCH-OWN-PADDED (1)<br>CHK-12b-LABEL-TOUCH-OTHER (2)<br>CHK-12a-LABEL-TOUCH-OWN (1)<br>CHK-13-SHARED-TRACK (2) | A1c-NODE-TEXT-TOUCH (5)<br>A1a-LABEL-TOUCH-OWN-PADDED (1)<br>A1b-LABEL-TOUCH-OTHER (2)<br>A1a-LABEL-TOUCH-OWN (1)<br>A3-COLLINEAR-BORDER (1)<br>A4-SHARED-TRACK (2) | 11 | 11 | 1 / 1 | 1 | 22 | 1.69 | WIDE (10.0pt) | NO | **FAIL** (C: 11, A: 11) |
| ref-03-erd-overview | 10/10 | MsaglRaw | CHK-05-ORTHOGONAL (10)<br>CHK-06-LABELCROSS (2)<br>CHK-12b-LABEL-TOUCH-OTHER (3)<br>CHK-12a-LABEL-TOUCH-OWN (9) | A8-ORTHOGONALITY (10)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1b-LABEL-TOUCH-OTHER (2) | 24 | 22 | 10 / 0 | 0 | 20 | 1.00 | WIDE (9.1pt) | NO | **FAIL** (C: 24, A: 22) |
| ref-04-erd-subject-area | 12/12 | InHouse | CHK-03-FONTSIZE (67)<br>CHK-12c-NODE-TEXT-TOUCH (17)<br>CHK-12b-LABEL-TOUCH-OTHER (4)<br>CHK-12a-LABEL-TOUCH-OWN (6)<br>CHK-12a-LABEL-TOUCH-OWN-PADDED (3)<br>CHK-13-SHARED-TRACK (2) | A1a-LABEL-TOUCH-OWN (6)<br>A1c-NODE-TEXT-TOUCH (17)<br>A1b-LABEL-TOUCH-OTHER (4)<br>A1a-LABEL-TOUCH-OWN-PADDED (3)<br>A4-SHARED-TRACK (2) | 29 | 29 | 6 / 3 | 2 | 26 | 1.10 | WIDE (7.5pt) | YES | **FAIL** (C: 29, A: 29) |
| ref-04-erd-subject-area | 12/12 | MsaglHybrid | CHK-03-FONTSIZE (67)<br>CHK-12c-NODE-TEXT-TOUCH (9)<br>CHK-12a-LABEL-TOUCH-OWN (5) | A1a-LABEL-TOUCH-OWN (5)<br>A1c-NODE-TEXT-TOUCH (9) | 14 | 14 | 5 / 0 | 2 | 18 | 1.00 | WIDE (7.4pt) | YES | **FAIL** (C: 14, A: 14) |
| ref-04-erd-subject-area | 12/12 | MsaglRaw | CHK-03-FONTSIZE (67)<br>CHK-05-ORTHOGONAL (11)<br>CHK-06-LABELCROSS (1)<br>CHK-07-LABEL-OVERFLOW (4)<br>CHK-12a-LABEL-TOUCH-OWN (10)<br>CHK-12c-NODE-TEXT-TOUCH (2) | A8-ORTHOGONALITY (11)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1c-NODE-TEXT-TOUCH (2)<br>A6-TEXT-OVERFLOW (18) | 28 | 41 | 10 / 0 | 1 | 19 | 1.00 | WIDE (7.4pt) | YES | **FAIL** (C: 28, A: 41) |
| ref-05-object-dependency | 25/23 | InHouse | CHK-05-ORTHOGONAL (2)<br>CHK-12c-NODE-TEXT-TOUCH (7)<br>CHK-13-SHARED-TRACK (1) | A8-ORTHOGONALITY (2)<br>A1c-NODE-TEXT-TOUCH (7)<br>A4-SHARED-TRACK (1) | 10 | 10 | 0 / 0 | 20 | 51 | 1.26 | WIDE (10.0pt) | NO | **FAIL** (C: 10, A: 10) |
| ref-05-object-dependency | 25/23 | MsaglHybrid | CHK-12c-NODE-TEXT-TOUCH (3)<br>CHK-13-SHARED-TRACK (1) | A1c-NODE-TEXT-TOUCH (3)<br>A4-SHARED-TRACK (1) | 4 | 4 | 0 / 0 | 4 | 35 | 1.00 | WIDE (9.3pt) | NO | **FAIL** (C: 4, A: 4) |
| ref-05-object-dependency | 25/23 | MsaglRaw | CHK-05-ORTHOGONAL (17) | A8-ORTHOGONALITY (17) | 17 | 17 | 0 / 0 | 1 | 34 | 1.00 | WIDE (9.4pt) | NO | **FAIL** (C: 17, A: 17) |
| ref-06-stress | 25/24 | InHouse | CHK-03-FONTSIZE (50)<br>CHK-12c-NODE-TEXT-TOUCH (12)<br>CHK-13-SHARED-TRACK (2) | A1c-NODE-TEXT-TOUCH (12)<br>A4-SHARED-TRACK (2) | 14 | 14 | 0 / 0 | 22 | 30 | 1.29 | WIDE (5.6pt) | YES | **FAIL** (C: 14, A: 14) |
| ref-06-stress | 25/24 | MsaglHybrid | CHK-03-FONTSIZE (51)<br>CHK-12c-NODE-TEXT-TOUCH (9)<br>CHK-13-SHARED-TRACK (4) | A1c-NODE-TEXT-TOUCH (9)<br>A4-SHARED-TRACK (4) | 13 | 13 | 0 / 0 | 14 | 40 | 1.32 | WIDE (6.2pt) | YES | **FAIL** (C: 13, A: 13) |
| ref-06-stress | 25/24 | MsaglRaw | CHK-03-FONTSIZE (25)<br>CHK-05-ORTHOGONAL (23) | A8-ORTHOGONALITY (23) | 23 | 23 | 0 / 0 | 0 | 46 | 1.00 | WIDE (3.9pt) | YES | **FAIL** (C: 23, A: 23) |

## Checker vs Audit Consistency Table

| Family | Fixture | Strategy | Checker Count | Audit Count | Match Status |
| :--- | :--- | :--- | :---: | :---: | :--- |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-03-erd-overview | MsaglHybrid | 1 | 1 | MATCH |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-03-erd-overview | MsaglRaw | 9 | 10 | **MISMATCH** |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-04-erd-subject-area | InHouse | 6 | 6 | MATCH |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-04-erd-subject-area | MsaglHybrid | 5 | 5 | MATCH |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-04-erd-subject-area | MsaglRaw | 10 | 10 | MATCH |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-03-erd-overview | InHouse | 1 | 1 | MATCH |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-03-erd-overview | MsaglHybrid | 2 | 2 | MATCH |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-03-erd-overview | MsaglRaw | 3 | 2 | **MISMATCH** |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-04-erd-subject-area | InHouse | 4 | 4 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-01-project-dependency | InHouse | 6 | 6 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-01-project-dependency | MsaglHybrid | 6 | 6 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-03-erd-overview | InHouse | 6 | 6 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-03-erd-overview | MsaglHybrid | 5 | 5 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-04-erd-subject-area | InHouse | 17 | 17 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-04-erd-subject-area | MsaglHybrid | 9 | 9 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-04-erd-subject-area | MsaglRaw | 2 | 2 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-05-object-dependency | InHouse | 7 | 7 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-05-object-dependency | MsaglHybrid | 3 | 3 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-06-stress | InHouse | 12 | 12 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-06-stress | MsaglHybrid | 9 | 9 | MATCH |
| Collinear Border (CHK-11 vs A3) | ref-01-project-dependency | MsaglHybrid | 1 | 1 | MATCH |
| Collinear Border (CHK-11 vs A3) | ref-02-technology-stack | InHouse | 1 | 1 | MATCH |
| Collinear Border (CHK-11 vs A3) | ref-03-erd-overview | MsaglHybrid | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-01-project-dependency | InHouse | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-02-technology-stack | InHouse | 7 | 7 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-03-erd-overview | InHouse | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-03-erd-overview | MsaglHybrid | 2 | 2 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-04-erd-subject-area | InHouse | 2 | 2 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-05-object-dependency | InHouse | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-05-object-dependency | MsaglHybrid | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-06-stress | InHouse | 2 | 2 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-06-stress | MsaglHybrid | 4 | 4 | MATCH |

## NFR-PRF-06 Layout Benchmark (25-Node True Diagrams)

> SRS quote: "Under 2 seconds, and under 60 seconds (Should, P1, proposed target)"

**NFR-PRF-06 layout benchmark: Not verified (no benchmark harness yet; harness is part of layout re-entry before M5)**  

Benchmark harness will measure warm median/max and cold-start in a fresh process upon re-entry before M5.
