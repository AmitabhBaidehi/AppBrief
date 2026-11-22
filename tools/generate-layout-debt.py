import json
import os

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
matrix_path = os.path.join(repo_root, "docs", "spikes", "m1e", "matrix.json")
findings_path = os.path.join(repo_root, "docs", "spikes", "m1e", "findings.json")
output_path = os.path.join(repo_root, "docs", "progress", "LAYOUT-DEBT.md")

with open(matrix_path, "r", encoding="utf-8") as f:
    matrix = json.load(f)

with open(findings_path, "r", encoding="utf-8") as f:
    findings_data = json.load(f)

findings = findings_data.get("findings", [])

lines = []
lines.append("# Milestone M1: Layout Technical Debt Record")
lines.append("")
lines.append("**Status Line:** M1: Parked, Not ready, AT-04 not met")
lines.append(f"**Generated Time (UTC):** {matrix['generatedAtUtc']}")
lines.append("**Target Milestone for Re-entry:** Before M5")
lines.append("")
lines.append("## 1. Executive Summary & Re-entry Criteria")
lines.append("")
lines.append("Per the Product Owner directive and Spike AT-04 requirements (\"Zero automated check failures and approval by the product owner\"), the diagram layout spike is **parked as Not Ready**.")
lines.append("Work on layout engines, routing, and checkers is paused to allow Milestone M2 (Fact Store) to proceed on schedule.")
lines.append("")
lines.append("### Re-entry Criteria (Required to Unpark before M5):")
lines.append("1. **Zero Automated Check Failures**: For every reference fixture (`ref-01` through `ref-06`), at least one production strategy (`InHouse` or `MsaglHybrid`) must achieve:")
lines.append("   - `DiagramChecker` error count = 0 (CHK-03 font budget failure excused only on confirmed `NeedsSplit` fixtures).")
lines.append("   - Independent `SvgAuditRunner` failure count = 0.")
lines.append("2. **Bounded Detour Ratio**: Maximum connector detour ratio $\\le 3.0$ across all connectors.")
lines.append("3. **Edge Crossing Ceiling**: On `ref-06-stress`, total edge crossings must be $\\le \\text{MsaglRaw} + 3$ (currently MsaglRaw=0, ceiling is $\\le 3$).")
lines.append("4. **Approval by Product Owner**: Complete visual review approval based on regenerated matrix and artifact inspection.")
lines.append("5. **NFR-PRF-06 Layout Benchmark Harness**: Implement dedicated benchmark harness measuring warm median/max and cold-start in a fresh process against SRS target (\"Under 2 seconds, and under 60 seconds\", Should, P1). Currently: Not verified (no benchmark harness yet; harness is part of layout re-entry before M5).")
lines.append("")
lines.append("---")
lines.append("")
lines.append("## 2. Per-Fixture Best Strategy Debt Status")
lines.append("")
lines.append("| Fixture | Best Strategy | Checker Errors | Audit Failures | A1a (Fail/Pad) | Crossings | Bends | Max Detour | NeedsSplit | Status |")
lines.append("| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |")

for f in matrix["fixtures"]:
    fkey = f["fixtureKey"]
    best_name = f["bestStrategyName"]
    best_strat = [s for s in f["strategies"] if s["strategyName"] == best_name][0]

    chk_errs = best_strat["checkerErrorsExcludingChk03OnNeedsSplit"]
    aud_errs = best_strat["auditTotalErrors"]
    a1a_stat = f"{best_strat['a1aFailCount']} / {best_strat['a1aPaddedCount']}"
    cr = best_strat["edgeCrossings"]
    bd = best_strat["totalBends"]
    dt = best_strat["maxDetourRatio"]
    ns = "YES" if best_strat["needsSplit"] else "NO"
    badge = best_strat["statusBadge"]

    lines.append(f"| `{fkey}` | {best_name} | {chk_errs} | {aud_errs} | {a1a_stat} | {cr} | {bd} | {dt:.2f} | {ns} | {badge} |")

lines.append("")
lines.append("---")
lines.append("")
lines.append("## 3. Remaining Failures by Kind (Best Strategy per Fixture)")
lines.append("")

for f in matrix["fixtures"]:
    fkey = f["fixtureKey"]
    best_name = f["bestStrategyName"]
    best_strat = [s for s in f["strategies"] if s["strategyName"] == best_name][0]

    lines.append(f"### `{fkey}` (Best: {best_name})")
    lines.append(f"- **Audit Findings:**")
    if not best_strat["auditFindings"]:
        lines.append("  - None")
    else:
        for k, v in sorted(best_strat["auditFindings"].items()):
            lines.append(f"  - `{k}`: {v}")
    lines.append(f"- **Checker Findings (Errors & Warnings):**")
    if not best_strat["checkerFindings"]:
        lines.append("  - None")
    else:
        for k, v in sorted(best_strat["checkerFindings"].items()):
            lines.append(f"  - `{k}`: {v}")
    lines.append("")

lines.append("---")
lines.append("")
lines.append("## 4. Known Root Causes & Technical Diagnosis")
lines.append("")
lines.append("1. **A1c Connector Penetration of Node Bodies & Text Corridors**:")
lines.append("   - Connectors enter and traverse directly through the interior of node rectangles and column text rows before making an orthogonal turn to their destination port.")
lines.append("   - Example: On `ref-03` InHouse, `sa_auth->sa_audit` routes along X=400.0, passing from Y=45.0 to Y=115.0 directly through the body and title text of its own destination node `sa_audit` (rect: `(280.0, 45.0, 160.0, 70.0)`).")
lines.append("   - Similar physical penetrations occur on `ref-04` (`tbl_order_items`, `tbl_customers`) and `ref-06` (`n_dst_1`).")
lines.append("   - *Remediation when unparked*: Channel router must treat the entire uninflated node bounding box as an impassable obstacle during Manhattan channel selection, forcing all entry/exit paths into perimeter gutters.")
lines.append("")
lines.append("2. **A4 / CHK-13 Shared Tracks in Narrow Channels**:")
lines.append("   - When multiple connectors share a channel with narrow clearance ($\\le 24\\text{ px}$ between adjacent nodes), nudging with $\\ge 4\\text{ px}$ track spacing is rejected by collision checks to avoid breaching node bounding boxes.")
lines.append("   - Example: On `ref-01`, `prj_core`, `prj_ext_code`, `prj_factstore`, and `prj_pipeline` all route into `prj_contracts` across Y=306.40. Shifting them vertically conflicts with `prj_core` (Y=271) or `prj_diagrams` (Y=330).")
lines.append("   - Example: On `ref-02`, multi-edge fan-outs through the 35 px band gutter channel lead to 7 overlapping collinear track pairs.")
lines.append("   - *Remediation when unparked*: Introduce minimum channel expansion in `LayeredLayoutEngine` and expand gutter spacing in banded layout.")
lines.append("")
lines.append("3. **CHK-03 Font Size on NeedsSplit Fixtures**:")
lines.append("   - High-density diagrams (`ref-04` with 12 wide ERD tables and `ref-06` with 25 nodes) exceed single-page WIDE width budgets when uncompacted, dropping minimum text size below the 9.0 pt readability threshold.")
lines.append("   - *Remediation when unparked*: Implement multi-page partitioning / sub-diagram clustering before rendering.")
lines.append("")
lines.append("---")
lines.append("")
lines.append("## 5. Possible Regressions from Step 3 (Track Nudging & Hub Port Distribution)")
lines.append("")
lines.append("Comparison between commit `151038e` (Step 2) and `HEAD` (recorded in `M1E-REGRESSION.md`):")
lines.append("- **A1c / CHK-12c Node Text Touches**:")
lines.append("  - `ref-01` InHouse and MsaglHybrid increased by +6 (from 0 to 6) due to nudged segments shifting into node text regions.")
lines.append("  - `ref-05` InHouse increased by +6 (from 1 to 7) and MsaglHybrid by +1 (from 2 to 3).")
lines.append("  - `ref-06` InHouse increased by +6 (from 6 to 12).")
lines.append("- **Edge Crossings**:")
lines.append("  - `ref-01` InHouse increased by +6 (12 -> 18) and MsaglHybrid by +3 (3 -> 6).")
lines.append("  - `ref-02` InHouse increased by +2 (12 -> 14).")
lines.append("  - `ref-03` InHouse increased by +1 (0 -> 1).")
lines.append("  - `ref-06` MsaglHybrid increased by +9 (5 -> 14) as nudging diverged parallel routes.")
lines.append("- **Total Bends & Max Detour**:")
lines.append("  - `ref-03` MsaglHybrid bends increased by +2 (20 -> 22).")
lines.append("  - `ref-05` InHouse bends increased by +2 (49 -> 51) and Max Detour ratio increased by +0.13 (1.13 -> 1.26).")
lines.append("  - `ref-05` MsaglHybrid bends increased by +2 (33 -> 35).")
lines.append("- **Border / Label Touches**:")
lines.append("  - `ref-01` InHouse A8 increased by +1 (0 -> 1); MsaglHybrid A3 increased by +1 (0 -> 1).")
lines.append("  - `ref-03` MsaglHybrid A1b increased by +1 (1 -> 2).")
lines.append("  - `ref-04` InHouse A1a (fail) increased by +1 (5 -> 6) and A1b increased by +1 (3 -> 4).")
lines.append("  - `ref-05` InHouse A8 increased by +2 (0 -> 2).")

with open(output_path, "w", encoding="utf-8") as f:
    f.write("\n".join(lines) + "\n")

print(f"LAYOUT-DEBT.md generated successfully at {output_path}")
