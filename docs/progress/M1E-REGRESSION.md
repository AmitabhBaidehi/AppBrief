# Milestone M1e Regression Report: 151038e vs HEAD

Comparison of product strategies (InHouse and MsaglHybrid) between commit `151038e` (Step 2) and `HEAD` (after Step 3 nudging and subsequent commits).

## Comparison Table

| Fixture | Strategy | Metric | 151038e | HEAD | Delta (HEAD - 151038e) | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| ref-01 | InHouse | Crossings | 12 | 18 | +6 | **WORSE** |
| ref-01 | InHouse | Bends | 25 | 18 | -7 | BETTER |
| ref-01 | InHouse | Max Detour | 1.32 | 1.08 | -0.23 | BETTER |
| ref-01 | InHouse | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-01 | InHouse | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-01 | InHouse | A1b | 0 | 0 | 0 | SAME |
| ref-01 | InHouse | CHK-12b | 0 | 0 | 0 | SAME |
| ref-01 | InHouse | A1c | 0 | 6 | +6 | **WORSE** |
| ref-01 | InHouse | CHK-12c | 0 | 6 | +6 | **WORSE** |
| ref-01 | InHouse | A3 | 1 | 0 | -1 | BETTER |
| ref-01 | InHouse | CHK-11 | 1 | 0 | -1 | BETTER |
| ref-01 | InHouse | A4 | 7 | 1 | -6 | BETTER |
| ref-01 | InHouse | CHK-13 | 7 | 1 | -6 | BETTER |
| ref-01 | InHouse | A8 | 0 | 1 | +1 | **WORSE** |
| ref-01 | InHouse | CHK-05 | 0 | 1 | +1 | **WORSE** |
| ref-01 | MsaglHybrid | Crossings | 3 | 6 | +3 | **WORSE** |
| ref-01 | MsaglHybrid | Bends | 19 | 19 | 0 | SAME |
| ref-01 | MsaglHybrid | Max Detour | 1.10 | 1.00 | -0.10 | BETTER |
| ref-01 | MsaglHybrid | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-01 | MsaglHybrid | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-01 | MsaglHybrid | A1b | 0 | 0 | 0 | SAME |
| ref-01 | MsaglHybrid | CHK-12b | 0 | 0 | 0 | SAME |
| ref-01 | MsaglHybrid | A1c | 0 | 6 | +6 | **WORSE** |
| ref-01 | MsaglHybrid | CHK-12c | 0 | 6 | +6 | **WORSE** |
| ref-01 | MsaglHybrid | A3 | 0 | 1 | +1 | **WORSE** |
| ref-01 | MsaglHybrid | CHK-11 | 0 | 1 | +1 | **WORSE** |
| ref-01 | MsaglHybrid | A4 | 6 | 0 | -6 | BETTER |
| ref-01 | MsaglHybrid | CHK-13 | 6 | 0 | -6 | BETTER |
| ref-01 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-01 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | Crossings | 12 | 14 | +2 | **WORSE** |
| ref-02 | InHouse | Bends | 51 | 51 | 0 | SAME |
| ref-02 | InHouse | Max Detour | 3.68 | 3.59 | -0.09 | BETTER |
| ref-02 | InHouse | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | A1b | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | CHK-12b | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | A1c | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | CHK-12c | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | A3 | 1 | 1 | 0 | SAME |
| ref-02 | InHouse | CHK-11 | 1 | 1 | 0 | SAME |
| ref-02 | InHouse | A4 | 7 | 7 | 0 | SAME |
| ref-02 | InHouse | CHK-13 | 7 | 7 | 0 | SAME |
| ref-02 | InHouse | A8 | 0 | 0 | 0 | SAME |
| ref-02 | InHouse | CHK-05 | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | Crossings | 12 | 14 | +2 | **WORSE** |
| ref-02 | MsaglHybrid | Bends | 51 | 51 | 0 | SAME |
| ref-02 | MsaglHybrid | Max Detour | 3.68 | 3.59 | -0.09 | BETTER |
| ref-02 | MsaglHybrid | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | A1b | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-12b | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | A1c | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-12c | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | A3 | 1 | 1 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-11 | 1 | 1 | 0 | SAME |
| ref-02 | MsaglHybrid | A4 | 7 | 7 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-13 | 7 | 7 | 0 | SAME |
| ref-02 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-02 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |
| ref-03 | InHouse | Crossings | 0 | 1 | +1 | **WORSE** |
| ref-03 | InHouse | Bends | 19 | 19 | 0 | SAME |
| ref-03 | InHouse | Max Detour | 1.12 | 1.12 | 0.00 | SAME |
| ref-03 | InHouse | A1a (fail) | 2 | 0 | -2 | BETTER |
| ref-03 | InHouse | CHK-12a (fail) | 2 | 0 | -2 | BETTER |
| ref-03 | InHouse | A1b | 2 | 1 | -1 | BETTER |
| ref-03 | InHouse | CHK-12b | 2 | 1 | -1 | BETTER |
| ref-03 | InHouse | A1c | 6 | 6 | 0 | SAME |
| ref-03 | InHouse | CHK-12c | 6 | 6 | 0 | SAME |
| ref-03 | InHouse | A3 | 0 | 0 | 0 | SAME |
| ref-03 | InHouse | CHK-11 | 0 | 0 | 0 | SAME |
| ref-03 | InHouse | A4 | 1 | 1 | 0 | SAME |
| ref-03 | InHouse | CHK-13 | 1 | 1 | 0 | SAME |
| ref-03 | InHouse | A8 | 0 | 0 | 0 | SAME |
| ref-03 | InHouse | CHK-05 | 0 | 0 | 0 | SAME |
| ref-03 | MsaglHybrid | Crossings | 1 | 1 | 0 | SAME |
| ref-03 | MsaglHybrid | Bends | 20 | 22 | +2 | **WORSE** |
| ref-03 | MsaglHybrid | Max Detour | 1.75 | 1.69 | -0.06 | BETTER |
| ref-03 | MsaglHybrid | A1a (fail) | 1 | 1 | 0 | SAME |
| ref-03 | MsaglHybrid | CHK-12a (fail) | 1 | 1 | 0 | SAME |
| ref-03 | MsaglHybrid | A1b | 1 | 2 | +1 | **WORSE** |
| ref-03 | MsaglHybrid | CHK-12b | 1 | 2 | +1 | **WORSE** |
| ref-03 | MsaglHybrid | A1c | 5 | 5 | 0 | SAME |
| ref-03 | MsaglHybrid | CHK-12c | 5 | 5 | 0 | SAME |
| ref-03 | MsaglHybrid | A3 | 1 | 1 | 0 | SAME |
| ref-03 | MsaglHybrid | CHK-11 | 1 | 1 | 0 | SAME |
| ref-03 | MsaglHybrid | A4 | 2 | 2 | 0 | SAME |
| ref-03 | MsaglHybrid | CHK-13 | 2 | 2 | 0 | SAME |
| ref-03 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-03 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |
| ref-04 | InHouse | Crossings | 2 | 2 | 0 | SAME |
| ref-04 | InHouse | Bends | 26 | 26 | 0 | SAME |
| ref-04 | InHouse | Max Detour | 1.10 | 1.10 | 0.00 | SAME |
| ref-04 | InHouse | A1a (fail) | 5 | 6 | +1 | **WORSE** |
| ref-04 | InHouse | CHK-12a (fail) | 5 | 6 | +1 | **WORSE** |
| ref-04 | InHouse | A1b | 3 | 4 | +1 | **WORSE** |
| ref-04 | InHouse | CHK-12b | 3 | 4 | +1 | **WORSE** |
| ref-04 | InHouse | A1c | 19 | 17 | -2 | BETTER |
| ref-04 | InHouse | CHK-12c | 19 | 17 | -2 | BETTER |
| ref-04 | InHouse | A3 | 0 | 0 | 0 | SAME |
| ref-04 | InHouse | CHK-11 | 0 | 0 | 0 | SAME |
| ref-04 | InHouse | A4 | 3 | 2 | -1 | BETTER |
| ref-04 | InHouse | CHK-13 | 3 | 2 | -1 | BETTER |
| ref-04 | InHouse | A8 | 0 | 0 | 0 | SAME |
| ref-04 | InHouse | CHK-05 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | Crossings | 2 | 2 | 0 | SAME |
| ref-04 | MsaglHybrid | Bends | 18 | 18 | 0 | SAME |
| ref-04 | MsaglHybrid | Max Detour | 1 | 1 | 0 | SAME |
| ref-04 | MsaglHybrid | A1a (fail) | 5 | 5 | 0 | SAME |
| ref-04 | MsaglHybrid | CHK-12a (fail) | 5 | 5 | 0 | SAME |
| ref-04 | MsaglHybrid | A1b | 1 | 0 | -1 | BETTER |
| ref-04 | MsaglHybrid | CHK-12b | 1 | 0 | -1 | BETTER |
| ref-04 | MsaglHybrid | A1c | 18 | 9 | -9 | BETTER |
| ref-04 | MsaglHybrid | CHK-12c | 18 | 9 | -9 | BETTER |
| ref-04 | MsaglHybrid | A3 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | CHK-11 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | A4 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | CHK-13 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-04 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | Crossings | 20 | 20 | 0 | SAME |
| ref-05 | InHouse | Bends | 49 | 51 | +2 | **WORSE** |
| ref-05 | InHouse | Max Detour | 1.13 | 1.26 | +0.13 | **WORSE** |
| ref-05 | InHouse | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | A1b | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | CHK-12b | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | A1c | 1 | 7 | +6 | **WORSE** |
| ref-05 | InHouse | CHK-12c | 1 | 7 | +6 | **WORSE** |
| ref-05 | InHouse | A3 | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | CHK-11 | 0 | 0 | 0 | SAME |
| ref-05 | InHouse | A4 | 2 | 1 | -1 | BETTER |
| ref-05 | InHouse | CHK-13 | 2 | 1 | -1 | BETTER |
| ref-05 | InHouse | A8 | 0 | 2 | +2 | **WORSE** |
| ref-05 | InHouse | CHK-05 | 0 | 2 | +2 | **WORSE** |
| ref-05 | MsaglHybrid | Crossings | 4 | 4 | 0 | SAME |
| ref-05 | MsaglHybrid | Bends | 33 | 35 | +2 | **WORSE** |
| ref-05 | MsaglHybrid | Max Detour | 1.15 | 1.00 | -0.15 | BETTER |
| ref-05 | MsaglHybrid | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | A1b | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | CHK-12b | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | A1c | 2 | 3 | +1 | **WORSE** |
| ref-05 | MsaglHybrid | CHK-12c | 2 | 3 | +1 | **WORSE** |
| ref-05 | MsaglHybrid | A3 | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | CHK-11 | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | A4 | 2 | 1 | -1 | BETTER |
| ref-05 | MsaglHybrid | CHK-13 | 2 | 1 | -1 | BETTER |
| ref-05 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-05 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | Crossings | 22 | 22 | 0 | SAME |
| ref-06 | InHouse | Bends | 35 | 30 | -5 | BETTER |
| ref-06 | InHouse | Max Detour | 1.64 | 1.29 | -0.34 | BETTER |
| ref-06 | InHouse | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | A1b | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | CHK-12b | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | A1c | 6 | 12 | +6 | **WORSE** |
| ref-06 | InHouse | CHK-12c | 6 | 12 | +6 | **WORSE** |
| ref-06 | InHouse | A3 | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | CHK-11 | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | A4 | 3 | 2 | -1 | BETTER |
| ref-06 | InHouse | CHK-13 | 3 | 2 | -1 | BETTER |
| ref-06 | InHouse | A8 | 0 | 0 | 0 | SAME |
| ref-06 | InHouse | CHK-05 | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | Crossings | 5 | 14 | +9 | **WORSE** |
| ref-06 | MsaglHybrid | Bends | 43 | 40 | -3 | BETTER |
| ref-06 | MsaglHybrid | Max Detour | 1.53 | 1.32 | -0.21 | BETTER |
| ref-06 | MsaglHybrid | A1a (fail) | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | CHK-12a (fail) | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | A1b | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | CHK-12b | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | A1c | 14 | 9 | -5 | BETTER |
| ref-06 | MsaglHybrid | CHK-12c | 14 | 9 | -5 | BETTER |
| ref-06 | MsaglHybrid | A3 | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | CHK-11 | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | A4 | 9 | 4 | -5 | BETTER |
| ref-06 | MsaglHybrid | CHK-13 | 9 | 4 | -5 | BETTER |
| ref-06 | MsaglHybrid | A8 | 0 | 0 | 0 | SAME |
| ref-06 | MsaglHybrid | CHK-05 | 0 | 0 | 0 | SAME |

## Metrics that got WORSE at HEAD

| Fixture | Strategy | Metric | 151038e | HEAD | Delta | Detail |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| ref-01 | InHouse | Crossings | 12 | 18 | +6 | Commit 8ecaff9 increased Crossings on ref-01 (InHouse) from 12 to 18 |
| ref-01 | InHouse | A1c | 0 | 6 | +6 | Commit 8ecaff9 increased A1c on ref-01 (InHouse) from 0 to 6 |
| ref-01 | InHouse | CHK-12c | 0 | 6 | +6 | Commit 8ecaff9 increased CHK-12c on ref-01 (InHouse) from 0 to 6 |
| ref-01 | InHouse | A8 | 0 | 1 | +1 | Commit 8ecaff9 increased A8 on ref-01 (InHouse) from 0 to 1 |
| ref-01 | InHouse | CHK-05 | 0 | 1 | +1 | Commit 8ecaff9 increased CHK-05 on ref-01 (InHouse) from 0 to 1 |
| ref-01 | MsaglHybrid | Crossings | 3 | 6 | +3 | Commit 8ecaff9 increased Crossings on ref-01 (MsaglHybrid) from 3 to 6 |
| ref-01 | MsaglHybrid | A1c | 0 | 6 | +6 | Commit 8ecaff9 increased A1c on ref-01 (MsaglHybrid) from 0 to 6 |
| ref-01 | MsaglHybrid | CHK-12c | 0 | 6 | +6 | Commit 8ecaff9 increased CHK-12c on ref-01 (MsaglHybrid) from 0 to 6 |
| ref-01 | MsaglHybrid | A3 | 0 | 1 | +1 | Commit 8ecaff9 increased A3 on ref-01 (MsaglHybrid) from 0 to 1 |
| ref-01 | MsaglHybrid | CHK-11 | 0 | 1 | +1 | Commit 8ecaff9 increased CHK-11 on ref-01 (MsaglHybrid) from 0 to 1 |
| ref-02 | InHouse | Crossings | 12 | 14 | +2 | Commit 8ecaff9 increased Crossings on ref-02 (InHouse) from 12 to 14 |
| ref-02 | MsaglHybrid | Crossings | 12 | 14 | +2 | Commit 8ecaff9 increased Crossings on ref-02 (MsaglHybrid) from 12 to 14 |
| ref-03 | InHouse | Crossings | 0 | 1 | +1 | Commit 8ecaff9 increased Crossings on ref-03 (InHouse) from 0 to 1 |
| ref-03 | MsaglHybrid | Bends | 20 | 22 | +2 | Commit 8ecaff9 increased Bends on ref-03 (MsaglHybrid) from 20 to 22 |
| ref-03 | MsaglHybrid | A1b | 1 | 2 | +1 | Commit 8ecaff9 increased A1b on ref-03 (MsaglHybrid) from 1 to 2 |
| ref-03 | MsaglHybrid | CHK-12b | 1 | 2 | +1 | Commit 8ecaff9 increased CHK-12b on ref-03 (MsaglHybrid) from 1 to 2 |
| ref-04 | InHouse | A1a (fail) | 5 | 6 | +1 | Commit 8ecaff9 increased A1a (fail) on ref-04 (InHouse) from 5 to 6 |
| ref-04 | InHouse | CHK-12a (fail) | 5 | 6 | +1 | Commit 8ecaff9 increased CHK-12a (fail) on ref-04 (InHouse) from 5 to 6 |
| ref-04 | InHouse | A1b | 3 | 4 | +1 | Commit 8ecaff9 increased A1b on ref-04 (InHouse) from 3 to 4 |
| ref-04 | InHouse | CHK-12b | 3 | 4 | +1 | Commit 8ecaff9 increased CHK-12b on ref-04 (InHouse) from 3 to 4 |
| ref-05 | InHouse | Bends | 49 | 51 | +2 | Commit 8ecaff9 increased Bends on ref-05 (InHouse) from 49 to 51 |
| ref-05 | InHouse | Max Detour | 1.13 | 1.26 | +0.13 | Commit 8ecaff9 increased Max Detour on ref-05 (InHouse) from 1.13 to 1.26 |
| ref-05 | InHouse | A1c | 1 | 7 | +6 | Commit 8ecaff9 increased A1c on ref-05 (InHouse) from 1 to 7 |
| ref-05 | InHouse | CHK-12c | 1 | 7 | +6 | Commit 8ecaff9 increased CHK-12c on ref-05 (InHouse) from 1 to 7 |
| ref-05 | InHouse | A8 | 0 | 2 | +2 | Commit 8ecaff9 increased A8 on ref-05 (InHouse) from 0 to 2 |
| ref-05 | InHouse | CHK-05 | 0 | 2 | +2 | Commit 8ecaff9 increased CHK-05 on ref-05 (InHouse) from 0 to 2 |
| ref-05 | MsaglHybrid | Bends | 33 | 35 | +2 | Commit 8ecaff9 increased Bends on ref-05 (MsaglHybrid) from 33 to 35 |
| ref-05 | MsaglHybrid | A1c | 2 | 3 | +1 | Commit 8ecaff9 increased A1c on ref-05 (MsaglHybrid) from 2 to 3 |
| ref-05 | MsaglHybrid | CHK-12c | 2 | 3 | +1 | Commit 8ecaff9 increased CHK-12c on ref-05 (MsaglHybrid) from 2 to 3 |
| ref-06 | InHouse | A1c | 6 | 12 | +6 | Commit 8ecaff9 increased A1c on ref-06 (InHouse) from 6 to 12 |
| ref-06 | InHouse | CHK-12c | 6 | 12 | +6 | Commit 8ecaff9 increased CHK-12c on ref-06 (InHouse) from 6 to 12 |
| ref-06 | MsaglHybrid | Crossings | 5 | 14 | +9 | Commit 8ecaff9 increased Crossings on ref-06 (MsaglHybrid) from 5 to 14 |

## Specific Regression Facts (Commit 8ecaff9)

- Commit 8ecaff9 increased Crossings on ref-01 (InHouse) by +6 (12 -> 18).
- Commit 8ecaff9 increased A1c on ref-01 (InHouse) by +6 (0 -> 6).
- Commit 8ecaff9 increased CHK-12c on ref-01 (InHouse) by +6 (0 -> 6).
- Commit 8ecaff9 increased A8 on ref-01 (InHouse) by +1 (0 -> 1).
- Commit 8ecaff9 increased CHK-05 on ref-01 (InHouse) by +1 (0 -> 1).
- Commit 8ecaff9 increased Crossings on ref-01 (MsaglHybrid) by +3 (3 -> 6).
- Commit 8ecaff9 increased A1c on ref-01 (MsaglHybrid) by +6 (0 -> 6).
- Commit 8ecaff9 increased CHK-12c on ref-01 (MsaglHybrid) by +6 (0 -> 6).
- Commit 8ecaff9 increased A3 on ref-01 (MsaglHybrid) by +1 (0 -> 1).
- Commit 8ecaff9 increased CHK-11 on ref-01 (MsaglHybrid) by +1 (0 -> 1).
- Commit 8ecaff9 increased Crossings on ref-02 (InHouse) by +2 (12 -> 14).
- Commit 8ecaff9 increased Crossings on ref-02 (MsaglHybrid) by +2 (12 -> 14).
- Commit 8ecaff9 increased Crossings on ref-03 (InHouse) by +1 (0 -> 1).
- Commit 8ecaff9 increased Bends on ref-03 (MsaglHybrid) by +2 (20 -> 22).
- Commit 8ecaff9 increased A1b on ref-03 (MsaglHybrid) by +1 (1 -> 2).
- Commit 8ecaff9 increased CHK-12b on ref-03 (MsaglHybrid) by +1 (1 -> 2).
- Commit 8ecaff9 increased A1a (fail) on ref-04 (InHouse) by +1 (5 -> 6).
- Commit 8ecaff9 increased CHK-12a (fail) on ref-04 (InHouse) by +1 (5 -> 6).
- Commit 8ecaff9 increased A1b on ref-04 (InHouse) by +1 (3 -> 4).
- Commit 8ecaff9 increased CHK-12b on ref-04 (InHouse) by +1 (3 -> 4).
- Commit 8ecaff9 increased Bends on ref-05 (InHouse) by +2 (49 -> 51).
- Commit 8ecaff9 increased Max Detour on ref-05 (InHouse) by +0.13 (1.13 -> 1.26).
- Commit 8ecaff9 increased A1c on ref-05 (InHouse) by +6 (1 -> 7).
- Commit 8ecaff9 increased CHK-12c on ref-05 (InHouse) by +6 (1 -> 7).
- Commit 8ecaff9 increased A8 on ref-05 (InHouse) by +2 (0 -> 2).
- Commit 8ecaff9 increased CHK-05 on ref-05 (InHouse) by +2 (0 -> 2).
- Commit 8ecaff9 increased Bends on ref-05 (MsaglHybrid) by +2 (33 -> 35).
- Commit 8ecaff9 increased A1c on ref-05 (MsaglHybrid) by +1 (2 -> 3).
- Commit 8ecaff9 increased CHK-12c on ref-05 (MsaglHybrid) by +1 (2 -> 3).
- Commit 8ecaff9 increased A1c on ref-06 (InHouse) by +6 (6 -> 12).
- Commit 8ecaff9 increased CHK-12c on ref-06 (InHouse) by +6 (6 -> 12).
- Commit 8ecaff9 increased Crossings on ref-06 (MsaglHybrid) by +9 (5 -> 14).
