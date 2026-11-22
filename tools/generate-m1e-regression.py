import os
import json

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
wt_dir = r"E:\Projects\AppBrief-wt-151038e\docs\spikes\m1e"
head_dir = r"E:\Projects\AppBrief\docs\spikes\m1e"

fixtures = [
    ("ref-01-project-dependency", "ref-01", "Project Dependency Diagram"),
    ("ref-02-technology-stack", "ref-02", "Technology Stack (Banded)"),
    ("ref-03-erd-overview", "ref-03", "ERD Overview Diagram"),
    ("ref-04-erd-subject-area", "ref-04", "Orders Subject Area ERD"),
    ("ref-05-object-dependency", "ref-05", "Object Dependency Diagram"),
    ("ref-06-stress", "ref-06", "Stress / Dense Reference Diagram")
]

strategies = [
    ("InHouse", "inhouse"),
    ("MsaglHybrid", "msagl_hybrid")
]

def extract_data(base_dir):
    data = {}
    for f_dir, f_short, f_title in fixtures:
        data[f_short] = {}
        for s_label, s_file in strategies:
            c_path = os.path.join(base_dir, f_dir, f"{s_file}.checks.json")
            a_path = os.path.join(base_dir, f_dir, f"{s_file}.audit.json")
            if not os.path.exists(c_path) or not os.path.exists(a_path):
                continue
            with open(c_path, "r", encoding="utf-8-sig") as fp:
                c = json.load(fp)
            with open(a_path, "r", encoding="utf-8-sig") as fp:
                a = json.load(fp)
            
            c_findings = c.get("Findings", [])
            a_findings = a.get("Findings", [])
            c_metrics = c.get("Metrics", {})
            
            # Count audit findings
            a1a_fail = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A1a") and "PADDED" not in item.get("CheckId", ""))
            a1b = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A1b"))
            a1c = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A1c"))
            a3 = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A3"))
            a4 = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A4"))
            a8 = sum(1 for item in a_findings if item.get("CheckId", "").startswith("A8"))
            
            # Count checker findings
            chk12a_fail = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-12a") and "PADDED" not in item.get("CheckId", ""))
            chk12b = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-12b"))
            chk12c = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-12c"))
            chk11 = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-11"))
            chk13 = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-13"))
            chk05 = sum(1 for item in c_findings if item.get("CheckId", "").startswith("CHK-05"))
            
            crossings = c_metrics.get("EdgeCrossings", 0)
            bends = c_metrics.get("TotalBends", 0)
            max_detour = a.get("MaxDetourRatio", 1.0)
            
            data[f_short][s_label] = {
                "crossings": crossings,
                "bends": bends,
                "maxDetour": max_detour,
                "a1a": a1a_fail,
                "a1b": a1b,
                "a1c": a1c,
                "a3": a3,
                "a4": a4,
                "a8": a8,
                "chk12a": chk12a_fail,
                "chk12b": chk12b,
                "chk12c": chk12c,
                "chk11": chk11,
                "chk13": chk13,
                "chk05": chk05
            }
    return data

wt_data = extract_data(wt_dir)
head_data = extract_data(head_dir)

lines = []
lines.append("# Milestone M1e Regression Report: 151038e vs HEAD")
lines.append("")
lines.append("Comparison of product strategies (InHouse and MsaglHybrid) between commit `151038e` (Step 2) and `HEAD` (after Step 3 nudging and subsequent commits).")
lines.append("")
lines.append("## Comparison Table")
lines.append("")
lines.append("| Fixture | Strategy | Metric | 151038e | HEAD | Delta (HEAD - 151038e) | Status |")
lines.append("| :--- | :--- | :--- | :---: | :---: | :---: | :--- |")

worse_metrics = []

metrics_list = [
    ("Crossings", "crossings"),
    ("Bends", "bends"),
    ("Max Detour", "maxDetour"),
    ("A1a (fail)", "a1a"),
    ("CHK-12a (fail)", "chk12a"),
    ("A1b", "a1b"),
    ("CHK-12b", "chk12b"),
    ("A1c", "a1c"),
    ("CHK-12c", "chk12c"),
    ("A3", "a3"),
    ("CHK-11", "chk11"),
    ("A4", "a4"),
    ("CHK-13", "chk13"),
    ("A8", "a8"),
    ("CHK-05", "chk05")
]

for _, f_short, f_title in fixtures:
    for s_label, _ in strategies:
        if s_label not in wt_data.get(f_short, {}) or s_label not in head_data.get(f_short, {}):
            continue
        wt_vals = wt_data[f_short][s_label]
        head_vals = head_data[f_short][s_label]
        
        for m_display, m_key in metrics_list:
            v_old = wt_vals[m_key]
            v_new = head_vals[m_key]
            
            if isinstance(v_old, float):
                diff = round(v_new - v_old, 2)
                old_str = f"{v_old:.2f}"
                new_str = f"{v_new:.2f}"
                diff_str = f"{diff:+.2f}" if diff != 0 else "0.00"
            else:
                diff = v_new - v_old
                old_str = str(v_old)
                new_str = str(v_new)
                diff_str = f"{diff:+d}" if diff != 0 else "0"
            
            status = "SAME"
            if diff > 0:
                status = "**WORSE**"
                worse_metrics.append((f_short, s_label, m_display, old_str, new_str, diff_str))
            elif diff < 0:
                status = "BETTER"
            
            lines.append(f"| {f_short} | {s_label} | {m_display} | {old_str} | {new_str} | {diff_str} | {status} |")

lines.append("")
lines.append("## Metrics that got WORSE at HEAD")
lines.append("")
if worse_metrics:
    lines.append("| Fixture | Strategy | Metric | 151038e | HEAD | Delta | Detail |")
    lines.append("| :--- | :--- | :--- | :---: | :---: | :---: | :--- |")
    for f_short, s_label, m_display, old_str, new_str, diff_str in worse_metrics:
        lines.append(f"| {f_short} | {s_label} | {m_display} | {old_str} | {new_str} | {diff_str} | Commit 8ecaff9 increased {m_display} on {f_short} ({s_label}) from {old_str} to {new_str} |")
else:
    lines.append("None. No metrics regressed.")

lines.append("")
lines.append("## Specific Regression Facts (Commit 8ecaff9)")
lines.append("")
for f_short, s_label, m_display, old_str, new_str, diff_str in worse_metrics:
    lines.append(f"- Commit 8ecaff9 increased {m_display} on {f_short} ({s_label}) by {diff_str} ({old_str} -> {new_str}).")

out_file = os.path.join(repo_root, "docs", "progress", "M1E-REGRESSION.md")
with open(out_file, "w", encoding="utf-8") as fp:
    fp.write("\n".join(lines) + "\n")

print(f"Generated {out_file} successfully.")
print(f"Total worse metrics: {len(worse_metrics)}")
for w in worse_metrics:
    print(w)
