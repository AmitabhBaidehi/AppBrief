# Progress Log

## Milestone M1e: Generated Truthful Reporting & Audit Upgrades

### Step 2: Audit Upgrades and Checker Mirroring
- **Commit**: (pending)
- **Changes**:
  - Upgraded independent SVG audit `SvgAuditRunner`:
    - Added rule `A8-ORTHOGONALITY`: checks every connector segment to ensure dx == 0 or dy == 0 within tolerance (0.01 px).
    - Split `A1-TEXT-COLLISION` into explicit subtypes:
      - `A1a-TEXT-COLLISION-OWN-LABEL`: connector strikes its own edge label.
      - `A1b-TEXT-COLLISION-OTHER-LABEL`: connector strikes another edge label.
      - `A1c-TEXT-COLLISION-NODE`: connector strikes node text.
      - `A1d-TEXT-COLLISION-GROUP`: connector strikes group title text.
      - `A1e-TEXT-COLLISION-LEGEND`: connector strikes legend text.
    - Updated `DiagramChecker`:
      - Split `CHK-12` into `CHK-12a` (own edge label), `CHK-12b` (other edge label), `CHK-12c` (node text), `CHK-12d` (group title text), `CHK-12e` (legend text).
  - Added planted-defect unit tests:
    - `SvgAuditUnitTests`: CleanSvg, A8, A1a, A1b, A1c, A1d, A1e.
    - `DiagramCheckerTests`: CHK-12a, CHK-12b, CHK-12c, CHK-12d, CHK-12e.
  - Test verification:
    - `AppBrief.Tests.Golden`: 23 passed (was 18).
    - `AppBrief.Tests.Unit`: 27 passed (was 23).
    - `AppBrief.Tests.Architecture`: 8 passed (was 8).
    - Total: 58 passed (was 49), 0 warnings.
