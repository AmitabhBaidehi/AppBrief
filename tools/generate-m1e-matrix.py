import glob
import json
import os
import hashlib
import re
import shutil
from datetime import datetime, timezone

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
out_dir = os.path.join(repo_root, "docs", "spikes", "m1e")
os.makedirs(out_dir, exist_ok=True)

fixture_defs = [
    ("ref-01-project-dependency", "ref-01", "Project Dependency Diagram"),
    ("ref-02-technology-stack", "ref-02", "Technology Stack (Banded)"),
    ("ref-03-erd-overview", "ref-03", "ERD Overview Diagram"),
    ("ref-04-erd-subject-area", "ref-04", "Orders Subject Area ERD"),
    ("ref-05-object-dependency", "ref-05", "Object Dependency Diagram"),
    ("ref-06-stress", "ref-06", "Stress / Dense Reference Diagram")
]

strats = [
    ("InHouse", "inhouse"),
    ("MsaglHybrid", "msagl_hybrid"),
    ("MsaglRaw", "msagl")
]

now_utc = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")

determinism_file = os.path.join(out_dir, "determinism.json")
if os.path.exists(determinism_file):
    with open(determinism_file, "r", encoding="utf-8") as f:
        det_data = json.load(f)
    determinism_summary = det_data
    determinism_explanation = (
        f"Compared {det_data.get('totalFilesCompared', 0)} total files across 2 separate OS processes ({det_data.get('totalVisualFiles', 0)} visual SVG+PNG, {det_data.get('distinctSvgHashes', 0)} distinct SVG, {det_data.get('distinctPngHashes', 0)} distinct PNG; {det_data.get('distinctChecksHashes', 0)} distinct checks JSON, {det_data.get('distinctAuditHashes', 0)} distinct audit JSON). "
        f"Stripped fields: {', '.join(det_data.get('strippedFields', []))}. "
        f"Differences count: {det_data.get('differencesCount', 0)}. Verified deterministic: {det_data.get('verifiedDeterministic', False)}."
    )
else:
    determinism_summary = {
        "status": "Not verified",
        "reason": "determinism.json not found; run tools/verify-determinism.py"
    }
    determinism_explanation = "Not verified (run tools/verify-determinism.py to generate determinism.json)"

report = {
    "milestone": "M1e (Parked Baseline)",
    "generatedAtUtc": now_utc,
    "milestoneStatus": "Not ready",
    "milestoneWording": "Not ready (AT-04 not met; current baseline contains known router defects, text collisions, collinear tracks, and uncompacted dense layouts).",
    "environment": {
        "cpuModel": "Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz",
        "physicalCores": 4,
        "logicalProcessors": 8,
        "totalRamGb": "15.9 GB",
        "operatingSystem": "Microsoft Windows 11 Pro (10.0.26300)",
        "dotNetVersion": "10.0.404"
    },
    "determinismSummary": determinism_summary,
    "determinismExplanation": determinism_explanation,
    "benchmarks": {
        "status": "Partial",
        "reason": "Warm 25-node layout benchmark ran on 2026-11-25; cold-start in a fresh process and 100-page DOCX generation were not measured",
        "measuredAtUtc": "2026-11-25T07:15:49Z",
        "results": [
            {"fixture": "ref-05-object-dependency", "nodes": 25, "edges": 23, "hybridMedianMs": 14.59, "hybridMaxMs": 25.64, "inHouseMedianMs": 33.06, "inHouseMaxMs": 43.89},
            {"fixture": "ref-06-stress", "nodes": 25, "edges": 24, "hybridMedianMs": 51.71, "hybridMaxMs": 61.98, "inHouseMedianMs": 18.14, "inHouseMaxMs": 21.25},
        ],
        "srsQuote": "Under 2 seconds, and under 60 seconds (Should, P1, proposed target)"
    },
    "fixtures": [],
    "consistencyFamilies": []
}

def parse_svg_dim(txt):
    m = re.search(r'viewBox="0 0 ([0-9.]+) ([0-9.]+)"', txt)
    if m:
        return float(m.group(1)), float(m.group(2))
    return 1000.0, 700.0

for fkey, fshort, fdisplay in fixture_defs:
    fpath = os.path.join(repo_root, "tests", "AppBrief.Tests.Golden", "Diagrams", "reference", f"{fkey}.json")
    with open(fpath, encoding="utf-8-sig") as f:
        fjson = json.load(f)
    nodes = len(fjson.get("Nodes", []))
    edges = len(fjson.get("Edges", []))
    mode = fjson.get("Mode", "Layered")

    fRes = {
        "fixtureKey": fkey,
        "displayName": fdisplay,
        "htmlPageName": f"{fshort}.html",
        "nodeCount": nodes,
        "edgeCount": edges,
        "layoutMode": mode,
        "strategies": []
    }

    fSourceDir = os.path.join(out_dir, fkey)

    for sname, sprefix in strats:
        isApplicable = True
        notAppReason = None
        if mode == "Bands" and (sname == "MsaglHybrid" or sname == "MsaglRaw"):
            isApplicable = False
            notAppReason = "not applicable to groups"

        chkPath = os.path.join(fSourceDir, f"{sprefix}.checks.json")
        audPath = os.path.join(fSourceDir, f"{sprefix}.audit.json")
        svgPath = os.path.join(fSourceDir, f"{sprefix}.svg")
        pngPath = os.path.join(fSourceDir, f"{sprefix}.png")

        with open(chkPath, encoding="utf-8-sig") as f:
            chkDoc = json.load(f)
        with open(audPath, encoding="utf-8-sig") as f:
            audDoc = json.load(f)

        chkFindings = {}
        chk03Count = 0
        totalChkErrors = 0
        for item in chkDoc.get("Findings", []):
            cid = item["CheckId"]
            sev = item.get("Severity", 1)
            # In checks.json, Severity: 1 is Error, 0 is Warning/Info; or string "Error"
            is_info = (cid.endswith("PADDED") or sev == 0 or sev == "Info" or sev == "Warning")
            chkFindings[cid] = chkFindings.get(cid, 0) + 1
            if not is_info:
                totalChkErrors += 1
            if cid.startswith("CHK-03"):
                chk03Count += 1

        audFindings = {}
        a1aFailCount = 0
        a1aPaddedCount = 0
        totalAudErrors = 0
        for item in audDoc.get("Findings", []):
            cid = item["CheckId"]
            audFindings[cid] = audFindings.get(cid, 0) + 1
            if cid == "A1a-LABEL-TOUCH-OWN-PADDED":
                a1aPaddedCount += 1
            else:
                totalAudErrors += 1
                if cid == "A1a-LABEL-TOUCH-OWN":
                    a1aFailCount += 1

        with open(svgPath, encoding="utf-8") as f:
            svgTxt = f.read()
        cw, ch = parse_svg_dim(svgTxt)

        wideBudget = 1077.165
        scaleWide = min(1.0, wideBudget / cw)
        minPtWide = 10.0 * scaleWide
        needsSplit = minPtWide < 8.99
        pageTarget = "WIDE" if cw > 728.5 else "A4 Landscape"

        chkExcl03 = totalChkErrors
        if needsSplit:
            chkExcl03 = max(0, totalChkErrors - chk03Count)

        # Failure totals exclude padded info
        computedFailures = chkExcl03 + totalAudErrors
        if computedFailures == 0:
            statusBadge = "ZERO FAILURES"
        else:
            statusBadge = f"FAIL (C: {chkExcl03}, A: {totalAudErrors})"

        with open(svgPath, "rb") as f:
            svgBytes = f.read()
        with open(pngPath, "rb") as f:
            pngBytes = f.read()
        shaSvg = hashlib.sha256(svgBytes).hexdigest()
        shaPng = hashlib.sha256(pngBytes).hexdigest()

        sRes = {
            "strategyName": sname,
            "isApplicable": isApplicable,
            "notApplicableReason": notAppReason,
            "checkerFindings": chkFindings,
            "checkerTotalErrors": totalChkErrors,
            "checkerErrorsExcludingChk03OnNeedsSplit": chkExcl03,
            "auditFindings": audFindings,
            "auditTotalErrors": totalAudErrors,
            "a1aFailCount": a1aFailCount,
            "a1aPaddedCount": a1aPaddedCount,
            "computedFailures": computedFailures,
            "statusBadge": statusBadge,
            "edgeCrossings": chkDoc.get("Metrics", {}).get("EdgeCrossings", 0),
            "totalBends": chkDoc.get("Metrics", {}).get("TotalBends", 0),
            "maxDetourRatio": round(audDoc.get("MaxDetourRatio", 1.0), 2),
            "canvasWidth": cw,
            "canvasHeight": ch,
            "pageTarget": pageTarget,
            "minEffectivePt": round(minPtWide, 1),
            "needsSplit": needsSplit,
            "computedStatus": "PASS" if computedFailures == 0 else ("N/A" if not isApplicable else "FAIL"),
            "pngFileName": f"{fkey}/{sprefix}.png",
            "svgFileName": f"{fkey}/{sprefix}.svg",
            "sha256Svg": shaSvg,
            "sha256Png": shaPng
        }
        fRes["strategies"].append(sRes)

    appStrats = [s for s in fRes["strategies"] if s["isApplicable"]]
    best = sorted(appStrats, key=lambda s: (s["computedFailures"], s["edgeCrossings"], s["totalBends"]))[0]
    fRes["bestStrategyName"] = best["strategyName"]
    fRes["bestStrategyPng"] = best["pngFileName"]
    report["fixtures"].append(fRes)

# Consistency families comparison
families = [
    ("CHK-12a", "A1a", "Own Edge Label Touch"),
    ("CHK-12b", "A1b", "Other Edge Label Touch"),
    ("CHK-12c", "A1c", "Node Text Touch"),
    ("CHK-11", "A3", "Collinear Border"),
    ("CHK-13", "A4", "Shared Track / Overlap")
]

for chk_pre, aud_pre, fam_title in families:
    rows = []
    for f in report["fixtures"]:
        for s in f["strategies"]:
            if not s["isApplicable"]:
                continue
            chk_cnt = sum(cnt for cid, cnt in s["checkerFindings"].items() if cid.startswith(chk_pre) and not cid.endswith("PADDED"))
            aud_cnt = sum(cnt for cid, cnt in s["auditFindings"].items() if cid.startswith(aud_pre) and not cid.endswith("PADDED"))
            if chk_cnt > 0 or aud_cnt > 0:
                rows.append({
                    "fixture": f["fixtureKey"],
                    "strategy": s["strategyName"],
                    "checkerCount": chk_cnt,
                    "auditCount": aud_cnt,
                    "mismatch": chk_cnt != aud_cnt
                })
    report["consistencyFamilies"].append({
        "family": fam_title,
        "checkerPrefix": chk_pre,
        "auditPrefix": aud_pre,
        "rows": rows
    })

# Write matrix.json
with open(os.path.join(out_dir, "matrix.json"), "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2)

# Write matrix.md
md_lines = []
md_lines.append("# Milestone M1e Truthful Baseline Matrix\n")
md_lines.append(f"**Milestone Status:** {report['milestoneStatus']}  ")
md_lines.append(f"**Evaluation Time (UTC):** {report['generatedAtUtc']}  ")
md_lines.append(f"**System Environment:** {report['environment']['cpuModel']} ({report['environment']['physicalCores']} cores / {report['environment']['logicalProcessors']} threads), {report['environment']['totalRamGb']} RAM, {report['environment']['operatingSystem']}, .NET {report['environment']['dotNetVersion']}  \n")
md_lines.append(f"**Determinism & Artefacts:** {report['determinismExplanation']}\n")
md_lines.append("> **Failure Definition:** `Status = FAIL` if either Checker failures (excl. info and excused CHK-03 on NeedsSplit) > 0 OR Audit failures (excl. info) > 0. Info items (e.g. padded labels CHK-12a-LABEL-TOUCH-OWN-PADDED / A1a-LABEL-TOUCH-OWN-PADDED) and font size CHK-03 on fixtures flagged NeedsSplit=YES are excluded from failure totals.\n")

md_lines.append("## Summary Matrix\n")
md_lines.append("| Fixture | Nodes/Edges | Strategy | Checker Findings | Audit Findings | Checker failures (excl. info & excused CHK-03) | Audit failures (excl. info) | A1a (Fail / Padded) | Crossings | Bends | Max Detour | Page | NeedsSplit | Status |")
md_lines.append("| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |")

for f in report["fixtures"]:
    for s in f["strategies"]:
        if not s["isApplicable"]:
            md_lines.append(f"| {f['fixtureKey']} | {f['nodeCount']}/{f['edgeCount']} | {s['strategyName']} | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | - | - | - | `N/A` |")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k} ({v})" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k} ({v})" for k, v in s["auditFindings"].items())
        badge = "**ZERO FAILURES**" if s["computedFailures"] == 0 else f"**FAIL** (C: {s['checkerErrorsExcludingChk03OnNeedsSplit']}, A: {s['auditTotalErrors']})"
        a1a_col = f"{s['a1aFailCount']} / {s['a1aPaddedCount']}"
        md_lines.append(f"| {f['fixtureKey']} | {f['nodeCount']}/{f['edgeCount']} | {s['strategyName']} | {chkStr} | {audStr} | {s['checkerErrorsExcludingChk03OnNeedsSplit']} | {s['auditTotalErrors']} | {a1a_col} | {s['edgeCrossings']} | {s['totalBends']} | {s['maxDetourRatio']:.2f} | {s['pageTarget']} ({s['minEffectivePt']:.1f}pt) | {'YES' if s['needsSplit'] else 'NO'} | {badge} |")

md_lines.append("\n## Checker vs Audit Consistency Table\n")
md_lines.append("| Family | Fixture | Strategy | Checker Count | Audit Count | Match Status |")
md_lines.append("| :--- | :--- | :--- | :---: | :---: | :--- |")
for fam in report["consistencyFamilies"]:
    for r in fam["rows"]:
        match_str = "MATCH" if not r["mismatch"] else "**MISMATCH**"
        md_lines.append(f"| {fam['family']} ({fam['checkerPrefix']} vs {fam['auditPrefix']}) | {r['fixture']} | {r['strategy']} | {r['checkerCount']} | {r['auditCount']} | {match_str} |")

md_lines.append("\n## NFR-PRF-06 Layout Benchmark (25-Node True Diagrams)\n")
md_lines.append(f"> SRS quote: \"{report['benchmarks']['srsQuote']}\"\n")
md_lines.append("**NFR-PRF-06 layout benchmark: Partial** — warm 25-node layout measured on 2026-11-25. Cold-start in a fresh process and 100-page DOCX generation are not verified.  \n")
md_lines.append("| Fixture | Hybrid median / max (ms) | In-house median / max (ms) |\n| :--- | :---: | :---: |\n")
for b in report["benchmarks"]["results"]:
    md_lines.append(f"| {b['fixture']} ({b['nodes']} nodes, {b['edges']} edges) | {b['hybridMedianMs']:.2f} / {b['hybridMaxMs']:.2f} | {b['inHouseMedianMs']:.2f} / {b['inHouseMaxMs']:.2f} |\n")

with open(os.path.join(out_dir, "matrix.md"), "w", encoding="utf-8") as f:
    f.write("\n".join(md_lines))

# Write index.html
html = [
    "<!DOCTYPE html>",
    "<html lang=\"en\">",
    "<head>",
    "  <meta charset=\"utf-8\">",
    "  <title>AppBrief M1e Baseline Truth Matrix</title>",
    "  <style>",
    "    body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; margin: 30px; background: #faf6ec; color: #1c2b24; }",
    "    h1, h2, h3 { color: #12372a; }",
    "    .badge { display: inline-block; padding: 4px 10px; border-radius: 4px; font-weight: bold; font-size: 13px; }",
    "    .badge-fail { background: #ffebee; color: #c62828; border: 1px solid #ef9a9a; }",
    "    .badge-pass { background: #e8f5e9; color: #2e7d32; border: 1px solid #a5d6a7; }",
    "    .badge-na { background: #eee; color: #666; border: 1px solid #ccc; }",
    "    table { border-collapse: collapse; width: 100%; background: #fffdf8; box-shadow: 0 1px 3px rgba(0,0,0,0.1); margin: 20px 0; }",
    "    th, td { border: 1px solid #e3dcc8; padding: 10px 12px; text-align: left; vertical-align: top; font-size: 13px; }",
    "    th { background: #f0ebe1; color: #12372a; font-weight: 600; }",
    "    tr:hover { background: #f7f3ea; }",
    "    .env-box { background: #fffdf8; padding: 15px 20px; border: 1px solid #e3dcc8; border-radius: 6px; margin-bottom: 25px; font-size: 14px; }",
    "    a { color: #1f6b4a; font-weight: 600; text-decoration: none; }",
    "    a:hover { text-decoration: underline; }",
    "  </style>",
    "</head>",
    "<body>",
    "  <h1>AppBrief - Milestone M1e Truthful Baseline Matrix</h1>",
    f"  <p><strong>Milestone Status:</strong> <span class=\"badge {'badge-pass' if report['milestoneStatus'] == 'Ready for product owner review' else 'badge-fail'}\">{report['milestoneStatus']}</span> &mdash; <em>{report['milestoneWording']}</em></p>",
    "  <div class=\"env-box\">",
    f"    <strong>Test Machine Info:</strong> {report['environment']['cpuModel']} ({report['environment']['physicalCores']} Cores / {report['environment']['logicalProcessors']} Threads) | RAM: {report['environment']['totalRamGb']} | OS: {report['environment']['operatingSystem']} | .NET: {report['environment']['dotNetVersion']}<br>",
    f"    <strong>Generated (UTC):</strong> {report['generatedAtUtc']}<br>",
    f"    <strong>Determinism:</strong> {report['determinismExplanation']}",
    "  </div>",
    "  <h2>Fixture Matrix & Visual Status</h2>",
    "  <table>",
    "    <thead><tr><th>Fixture</th><th>Nodes / Edges</th><th>Strategy</th><th>Checker Findings</th><th>Audit Findings</th><th>A1a (Fail / Pad)</th><th>Crossings</th><th>Bends</th><th>Max Detour</th><th>Page & Min Pt</th><th>NeedsSplit</th><th>Computed Status</th><th>Link</th></tr></thead>",
    "    <tbody>"
]

for f in report["fixtures"]:
    for s in f["strategies"]:
        html.append("      <tr>")
        html.append(f"        <td><strong>{f['displayName']}</strong><br><code>{f['fixtureKey']}</code></td>")
        html.append(f"        <td>{f['nodeCount']} nodes<br>{f['edgeCount']} edges</td>")
        html.append(f"        <td>{s['strategyName']}</td>")
        if not s["isApplicable"]:
            html.append("        <td colspan=\"8\"><em>not applicable to groups</em></td>")
            html.append("        <td><span class=\"badge badge-na\">N/A</span></td>")
            html.append(f"        <td><a href=\"{f['htmlPageName']}\">View Fixture</a></td>")
            html.append("      </tr>")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["auditFindings"].items())
        bClass = "badge-pass" if s["computedFailures"] == 0 else "badge-fail"
        html.append(f"        <td>{chkStr}</td>")
        html.append(f"        <td>{audStr}</td>")
        html.append(f"        <td>{s['a1aFailCount']} / {s['a1aPaddedCount']}</td>")
        html.append(f"        <td>{s['edgeCrossings']}</td>")
        html.append(f"        <td>{s['totalBends']}</td>")
        html.append(f"        <td>{s['maxDetourRatio']:.2f}</td>")
        html.append(f"        <td>{s['pageTarget']}<br>({s['minEffectivePt']:.1f} pt)</td>")
        html.append(f"        <td>{'<strong>YES</strong>' if s['needsSplit'] else 'NO'}</td>")
        html.append(f"        <td><span class=\"badge {bClass}\">{s['statusBadge']}</span></td>")
        html.append(f"        <td><a href=\"{f['htmlPageName']}\">View Fixture</a></td>")
        html.append("      </tr>")

html.append("    </tbody>")
html.append("  </table>")

html.append("  <h2>Checker vs Audit Consistency Table</h2>")
html.append("  <table>")
html.append("    <thead><tr><th>Check Family</th><th>Fixture</th><th>Strategy</th><th>Checker Count</th><th>Audit Count</th><th>Status</th></tr></thead>")
html.append("    <tbody>")
for fam in report["consistencyFamilies"]:
    for r in fam["rows"]:
        stClass = "badge-pass" if not r["mismatch"] else "badge-fail"
        stText = "MATCH" if not r["mismatch"] else "MISMATCH"
        html.append(f"      <tr><td>{fam['family']} ({fam['checkerPrefix']} vs {fam['auditPrefix']})</td><td>{r['fixture']}</td><td>{r['strategy']}</td><td>{r['checkerCount']}</td><td>{r['auditCount']}</td><td><span class=\"badge {stClass}\">{stText}</span></td></tr>")
html.append("    </tbody>")
html.append("  </table>")

html.append("  <h2>NFR-PRF-06 Performance Benchmark</h2>")
html.append(f"  <p><em>SRS Requirement: \"{report['benchmarks']['srsQuote']}\"</em></p>")
html.append("  <p><strong>NFR-PRF-06 layout benchmark: Partial.</strong> Warm 25-node layout measured on 2026-11-25; cold-start in a fresh process and 100-page DOCX generation are not verified.</p>")
html.append("  <table><thead><tr><th>Fixture</th><th>Hybrid median / max (ms)</th><th>In-house median / max (ms)</th></tr></thead><tbody>")
for b in report["benchmarks"]["results"]:
    html.append(f"    <tr><td>{b['fixture']} ({b['nodes']} nodes, {b['edges']} edges)</td><td>{b['hybridMedianMs']:.2f} / {b['hybridMaxMs']:.2f}</td><td>{b['inHouseMedianMs']:.2f} / {b['inHouseMaxMs']:.2f}</td></tr>")
html.append("  </tbody></table>")
html.append("</body>")
html.append("</html>")

with open(os.path.join(out_dir, "index.html"), "w", encoding="utf-8") as f:
    f.write("\n".join(html))

# Write per-fixture pages ref-01.html to ref-06.html
for f in report["fixtures"]:
    bestStrategy = [s for s in f["strategies"] if s["strategyName"] == f["bestStrategyName"]][0]
    f_html = [
        "<!DOCTYPE html>",
        "<html lang=\"en\">",
        "<head>",
        "  <meta charset=\"utf-8\">",
        f"  <title>{f['displayName']} - Detailed Truth Report</title>",
        "  <style>",
        "    body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; margin: 30px; background: #faf6ec; color: #1c2b24; }",
        "    h1, h2, h3 { color: #12372a; }",
        "    .badge { display: inline-block; padding: 4px 10px; border-radius: 4px; font-weight: bold; font-size: 13px; }",
        "    .badge-fail { background: #ffebee; color: #c62828; border: 1px solid #ef9a9a; }",
        "    .badge-pass { background: #e8f5e9; color: #2e7d32; border: 1px solid #a5d6a7; }",
        "    .badge-na { background: #eee; color: #666; border: 1px solid #ccc; }",
        "    .image-container { background: #fffdf8; padding: 20px; border: 1px solid #e3dcc8; border-radius: 8px; margin: 20px 0; text-align: center; }",
        "    img.full-diagram { width: 100%; height: auto; max-width: 100%; display: block; border-radius: 4px; box-shadow: 0 2px 6px rgba(0,0,0,0.15); }",
        "    table { border-collapse: collapse; width: 100%; background: #fffdf8; box-shadow: 0 1px 3px rgba(0,0,0,0.1); margin: 20px 0; }",
        "    th, td { border: 1px solid #e3dcc8; padding: 10px 12px; text-align: left; vertical-align: top; font-size: 13px; }",
        "    th { background: #f0ebe1; color: #12372a; font-weight: 600; }",
        "    a { color: #1f6b4a; font-weight: 600; text-decoration: none; }",
        "    a:hover { text-decoration: underline; }",
        "    .nav { margin-bottom: 20px; font-size: 14px; }",
        "  </style>",
        "</head>",
        "<body>",
        "  <div class=\"nav\"><a href=\"index.html\">&larr; Back to Index Matrix</a></div>",
        f"  <h1>{f['displayName']}</h1>",
        f"  <p><strong>Fixture:</strong> <code>{f['fixtureKey']}</code> | <strong>Nodes:</strong> {f['nodeCount']} | <strong>Edges:</strong> {f['edgeCount']} | <strong>Mode:</strong> {f['layoutMode']}</p>",
        f"  <p><strong>Best Strategy:</strong> <code>{f['bestStrategyName']}</code> &mdash; Status: <span class=\"badge {'badge-pass' if bestStrategy['computedFailures'] == 0 else 'badge-fail'}\">{bestStrategy['statusBadge']}</span></p>",
        "  <h2>Best Strategy Full Diagram Rendering (Full Width)</h2>",
        "  <div class=\"image-container\">",
        f"    <img class=\"full-diagram\" src=\"{f['bestStrategyPng']}\" alt=\"{f['displayName']} {f['bestStrategyName']} Render\">",
        f"    <p style=\"font-size:12px; color:#5f6b62; margin-top:10px;\">Rendered via {bestStrategy['strategyName']} | Canvas: {bestStrategy['canvasWidth']:.1f} x {bestStrategy['canvasHeight']:.1f} px | SHA-256: <code>{bestStrategy['sha256Png']}</code></p>",
        "  </div>",
        "  <h2>Strategy Comparison Matrix</h2>",
        "  <table>",
        "    <thead><tr><th>Strategy</th><th>Checker Findings</th><th>Audit Findings</th><th>A1a (Fail / Pad)</th><th>Crossings</th><th>Bends</th><th>Max Detour</th><th>Page Budget</th><th>NeedsSplit</th><th>Status</th><th>Direct Links</th></tr></thead>",
        "    <tbody>"
    ]
    for s in f["strategies"]:
        f_html.append("      <tr>")
        f_html.append(f"        <td><strong>{s['strategyName']}</strong></td>")
        if not s["isApplicable"]:
            f_html.append("        <td colspan=\"8\"><em>not applicable to groups</em></td>")
            f_html.append("        <td><span class=\"badge badge-na\">N/A</span></td>")
            f_html.append("        <td>-</td>")
            f_html.append("      </tr>")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["auditFindings"].items())
        bClass = "badge-pass" if s["computedFailures"] == 0 else "badge-fail"
        f_html.append(f"        <td>{chkStr}</td>")
        f_html.append(f"        <td>{audStr}</td>")
        f_html.append(f"        <td>{s['a1aFailCount']} / {s['a1aPaddedCount']}</td>")
        f_html.append(f"        <td>{s['edgeCrossings']}</td>")
        f_html.append(f"        <td>{s['totalBends']}</td>")
        f_html.append(f"        <td>{s['maxDetourRatio']:.2f}</td>")
        f_html.append(f"        <td>{s['pageTarget']} ({s['minEffectivePt']:.1f} pt)</td>")
        f_html.append(f"        <td>{'<strong>YES</strong>' if s['needsSplit'] else 'NO'}</td>")
        f_html.append(f"        <td><span class=\"badge {bClass}\">{s['statusBadge']}</span></td>")
        f_html.append(f"        <td><a href=\"{s['pngFileName']}\" target=\"_blank\">PNG</a> | <a href=\"{s['svgFileName']}\" target=\"_blank\">SVG</a></td>")
        f_html.append("      </tr>")

    f_html.append("    </tbody>")
    f_html.append("  </table>")
    f_html.append("</body>")
    f_html.append("</html>")

    with open(os.path.join(out_dir, f["htmlPageName"]), "w", encoding="utf-8") as f:
        f.write("\n".join(f_html))

print("All M1e reports generated successfully.")
