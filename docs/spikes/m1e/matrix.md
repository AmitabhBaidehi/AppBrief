# Milestone M1e Truthful Baseline Matrix

**Milestone Status:** Not ready  
**Evaluation Time (UTC):** 2026-11-25T20:20:33Z  
**System Environment:** Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz (4 cores / 8 threads), 15.9 GB RAM, Microsoft Windows 11 Pro (10.0.26300), .NET 10.0.404  

**Determinism & Artefacts:** Compared 72 total files across 2 separate OS processes (36 visual SVG+PNG, 16 distinct SVG, 16 distinct PNG; 16 distinct checks JSON, 16 distinct audit JSON). Stripped fields: Metrics.LayoutTimeMs (in checks.json). Differences count: 0. Verified deterministic: True.

> **Failure Definition:** `Status = FAIL` if either Checker failures (excl. info and excused CHK-03 on NeedsSplit) > 0 OR Audit failures (excl. info) > 0. Info items (e.g. padded labels CHK-12a-LABEL-TOUCH-OWN-PADDED / A1a-LABEL-TOUCH-OWN-PADDED) and font size CHK-03 on fixtures flagged NeedsSplit=YES are excluded from failure totals.

## Summary Matrix

| Fixture | Nodes/Edges | Strategy | Checker Findings | Audit Findings | Checker failures (excl. info & excused CHK-03) | Audit failures (excl. info) | A1a (Fail / Padded) | Crossings | Bends | Max Detour | Page | NeedsSplit | Status |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| ref-01-project-dependency | 12/13 | InHouse | None | A1c-NODE-TEXT-TOUCH (5) | 0 | 5 | 0 / 0 | 14 | 40 | 1.65 | WIDE (10.0pt) | NO | **FAIL** (C: 0, A: 5) |
| ref-01-project-dependency | 12/13 | MsaglHybrid | None | None | 0 | 0 | 0 / 0 | 11 | 37 | 1.36 | WIDE (9.0pt) | NO | **ZERO FAILURES** |
| ref-01-project-dependency | 12/13 | MsaglRaw | CHK-05-ORTHOGONAL (12) | A8-ORTHOGONALITY (12) | 12 | 12 | 0 / 0 | 2 | 24 | 1.00 | WIDE (10.0pt) | NO | **FAIL** (C: 12, A: 12) |
| ref-02-technology-stack | 20/13 | InHouse | None | None | 0 | 0 | 0 / 0 | 12 | 60 | 2.34 | WIDE (9.1pt) | NO | **ZERO FAILURES** |
| ref-02-technology-stack | 20/13 | MsaglHybrid | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | - | - | - | `N/A` |
| ref-02-technology-stack | 20/13 | MsaglRaw | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | - | - | - | `N/A` |
| ref-03-erd-overview | 10/10 | InHouse | CHK-12a-LABEL-TOUCH-OWN-PADDED (4)<br>CHK-13-SHARED-TRACK (1) | A1a-LABEL-TOUCH-OWN-PADDED (4)<br>A4-SHARED-TRACK (1) | 1 | 1 | 0 / 4 | 3 | 34 | 1.19 | WIDE (10.0pt) | NO | **FAIL** (C: 1, A: 1) |
| ref-03-erd-overview | 10/10 | MsaglHybrid | CHK-03-FONTSIZE (13)<br>CHK-12a-LABEL-TOUCH-OWN-PADDED (3) | A1a-LABEL-TOUCH-OWN-PADDED (3) | 0 | 0 | 0 / 3 | 5 | 31 | 1.38 | WIDE (8.5pt) | YES | **ZERO FAILURES** |
| ref-03-erd-overview | 10/10 | MsaglRaw | CHK-05-ORTHOGONAL (10)<br>CHK-06-LABELCROSS (2)<br>CHK-12b-LABEL-TOUCH-OTHER (3)<br>CHK-12a-LABEL-TOUCH-OWN (9) | A8-ORTHOGONALITY (10)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1b-LABEL-TOUCH-OTHER (2) | 24 | 22 | 10 / 0 | 0 | 20 | 1.00 | WIDE (9.1pt) | NO | **FAIL** (C: 24, A: 22) |
| ref-04-erd-subject-area | 12/12 | InHouse | CHK-03-FONTSIZE (67)<br>CHK-12a-LABEL-TOUCH-OWN-PADDED (2)<br>CHK-12b-LABEL-TOUCH-OTHER (1) | A1a-LABEL-TOUCH-OWN-PADDED (2)<br>A1b-LABEL-TOUCH-OTHER (1) | 1 | 1 | 0 / 2 | 8 | 34 | 1.18 | WIDE (7.5pt) | YES | **FAIL** (C: 1, A: 1) |
| ref-04-erd-subject-area | 12/12 | MsaglHybrid | CHK-03-FONTSIZE (67) | None | 0 | 0 | 0 / 0 | 2 | 28 | 1.11 | WIDE (6.0pt) | YES | **ZERO FAILURES** |
| ref-04-erd-subject-area | 12/12 | MsaglRaw | CHK-03-FONTSIZE (67)<br>CHK-05-ORTHOGONAL (11)<br>CHK-06-LABELCROSS (1)<br>CHK-07-LABEL-OVERFLOW (4)<br>CHK-12a-LABEL-TOUCH-OWN (10)<br>CHK-12c-NODE-TEXT-TOUCH (2) | A8-ORTHOGONALITY (11)<br>A1a-LABEL-TOUCH-OWN (10)<br>A1c-NODE-TEXT-TOUCH (2)<br>A6-TEXT-OVERFLOW (18) | 28 | 41 | 10 / 0 | 1 | 19 | 1.00 | WIDE (7.4pt) | YES | **FAIL** (C: 28, A: 41) |
| ref-05-object-dependency | 25/23 | InHouse | None | None | 0 | 0 | 0 / 0 | 21 | 63 | 2.15 | WIDE (10.0pt) | NO | **ZERO FAILURES** |
| ref-05-object-dependency | 25/23 | MsaglHybrid | CHK-03-FONTSIZE (25) | None | 0 | 0 | 0 / 0 | 4 | 51 | 1.57 | WIDE (6.7pt) | YES | **ZERO FAILURES** |
| ref-05-object-dependency | 25/23 | MsaglRaw | CHK-05-ORTHOGONAL (17) | A8-ORTHOGONALITY (17) | 17 | 17 | 0 / 0 | 1 | 34 | 1.00 | WIDE (9.4pt) | NO | **FAIL** (C: 17, A: 17) |
| ref-06-stress | 25/24 | InHouse | CHK-03-FONTSIZE (50)<br>CHK-13-SHARED-TRACK (3) | A4-SHARED-TRACK (3) | 3 | 3 | 0 / 0 | 27 | 76 | 2.20 | WIDE (5.6pt) | YES | **FAIL** (C: 3, A: 3) |
| ref-06-stress | 25/24 | MsaglHybrid | CHK-03-FONTSIZE (51) | None | 0 | 0 | 0 / 0 | 17 | 60 | 1.80 | WIDE (4.7pt) | YES | **ZERO FAILURES** |
| ref-06-stress | 25/24 | MsaglRaw | CHK-03-FONTSIZE (25)<br>CHK-05-ORTHOGONAL (23) | A8-ORTHOGONALITY (23) | 23 | 23 | 0 / 0 | 0 | 46 | 1.00 | WIDE (3.9pt) | YES | **FAIL** (C: 23, A: 23) |

## Checker vs Audit Consistency Table

| Family | Fixture | Strategy | Checker Count | Audit Count | Match Status |
| :--- | :--- | :--- | :---: | :---: | :--- |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-03-erd-overview | MsaglRaw | 9 | 10 | **MISMATCH** |
| Own Edge Label Touch (CHK-12a vs A1a) | ref-04-erd-subject-area | MsaglRaw | 10 | 10 | MATCH |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-03-erd-overview | MsaglRaw | 3 | 2 | **MISMATCH** |
| Other Edge Label Touch (CHK-12b vs A1b) | ref-04-erd-subject-area | InHouse | 1 | 1 | MATCH |
| Node Text Touch (CHK-12c vs A1c) | ref-01-project-dependency | InHouse | 0 | 5 | **MISMATCH** |
| Node Text Touch (CHK-12c vs A1c) | ref-04-erd-subject-area | MsaglRaw | 2 | 2 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-03-erd-overview | InHouse | 1 | 1 | MATCH |
| Shared Track / Overlap (CHK-13 vs A4) | ref-06-stress | InHouse | 3 | 3 | MATCH |

## NFR-PRF-06 Layout Benchmark (25-Node True Diagrams)

> SRS quote: "Under 2 seconds, and under 60 seconds (Should, P1, proposed target)"

**NFR-PRF-06 layout benchmark: Partial** — warm 25-node layout measured on 2026-11-25. Cold-start in a fresh process and 100-page DOCX generation are not verified.  

| Fixture | Hybrid median / max (ms) | In-house median / max (ms) |
| :--- | :---: | :---: |

| ref-05-object-dependency (25 nodes, 23 edges) | 14.59 / 25.64 | 33.06 / 43.89 |

| ref-06-stress (25 nodes, 24 edges) | 51.71 / 61.98 | 18.14 / 21.25 |
