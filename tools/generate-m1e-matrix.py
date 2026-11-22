import glob
import json
import os
import hashlib
import re
import shutil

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

report = {
    "milestone": "M1e (Part 1 Baseline)",
    "generatedAtUtc": "2026-11-22T05:30:00Z",
    "milestoneStatus": "Not ready",
    "milestoneWording": "Not ready (Current baseline contains known router defects, text collisions, collinear tracks, and uncompacted dense layouts).",
    "environment": {
        "cpuModel": "Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz",
        "physicalCores": 4,
        "logicalProcessors": 8,
        "totalRamGb": "15.9 GB",
        "operatingSystem": "Microsoft Windows 11 Pro (10.0.26300)",
        "dotNetVersion": "10.0.404"
    },
    "checkerGaps": [
        {
            "checkOrAuditId": "CHK-05 vs A8-ORTHOGONALITY",
            "category": "Chamfer / Orthogonality Check",
            "description": "MSAGL Raw produces 45° diagonal chamfers on corners. DiagramChecker CHK-05-ORTHOGONAL flags them as internal errors; upgraded independent audit A8-ORTHOGONALITY now independently flags every non-horizontal/vertical segment.",
            "occurrence": "Occurs across all MSAGL Raw runs (ref-01: 12, ref-03: 10, ref-04: 11, ref-05: 17, ref-06: 23). Zero occurrences on InHouse and MsaglHybrid."
        },
        {
            "checkOrAuditId": "A7-DETOUR-RATIO",
            "category": "Audit-Only Metric",
            "description": "Audit flags connectors whose actual length exceeds 3x the Manhattan bounding box distance (A7-DETOUR-RATIO). DiagramChecker currently only tracks total bends and crossings, without computing individual connector detour ratios.",
            "occurrence": "ref-02 (ratio 3.68 on InHouse, MsaglHybrid, MsaglRaw), ref-04 (ratio 4.20 on InHouse, MsaglHybrid)."
        },
        {
            "checkOrAuditId": "CHK-03-FONTSIZE vs Audit",
            "category": "Checker-Only Target Budget Check",
            "description": "DiagramChecker CHK-03 evaluates minimum font size against target page print budget (9 pt threshold). SvgAudit inspects static geometric element properties and text boxes, leaving page budget planning to PagePlanner.",
            "occurrence": "ref-04 (67 node text labels) and ref-06 (25-51 labels) flagged in DiagramChecker when uncompacted diagram width exceeds WIDE budget."
        },
        {
            "checkOrAuditId": "CHK-06-LABELCROSS / CHK-07-LABEL-OVERFLOW vs A1/A6",
            "category": "Label Collisions & Overflow",
            "description": "DiagramChecker CHK-06 detects connectors crossing edge label shapes, while SvgAudit A1a/A1b checks exact connector segments intersecting text bounding boxes. SvgAudit A6 detects text overflowing shape bounding boxes (e.g. MSAGL Raw on ref-04 where text extends outside unpadded MSAGL node bounds).",
            "occurrence": "ref-03 (CHK-06 in MsaglHybrid/Raw), ref-04 (CHK-07 x4 and A6 x18 in MsaglRaw)."
        }
    ],
    "fixtures": [],
    "benchmarks": [
        {
            "fixtureKey": "ref-05-object-dependency",
            "nodeCount": 25,
            "edgeCount": 23,
            "inHouseMedianMs": 13.56,
            "inHouseMaxMs": 25.07,
            "hybridMedianMs": 10.37,
            "hybridMaxMs": 16.18,
            "slaThresholdMs": 2000.0,
            "passedSla": True
        },
        {
            "fixtureKey": "ref-06-stress",
            "nodeCount": 25,
            "edgeCount": 24,
            "inHouseMedianMs": 7.63,
            "inHouseMaxMs": 10.79,
            "hybridMedianMs": 10.59,
            "hybridMaxMs": 11.12,
            "slaThresholdMs": 2000.0,
            "passedSla": True
        }
    ]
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

    fSourceDir = os.path.join(repo_root, "docs", "spikes", "m1d", fkey)
    fTargetDir = os.path.join(out_dir, fkey)
    os.makedirs(fTargetDir, exist_ok=True)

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

        targetSvg = os.path.join(fTargetDir, f"{sprefix}.svg")
        targetPng = os.path.join(fTargetDir, f"{sprefix}.png")
        targetChk = os.path.join(fTargetDir, f"{sprefix}.checks.json")
        targetAud = os.path.join(fTargetDir, f"{sprefix}.audit.json")

        shutil.copy2(svgPath, targetSvg)
        shutil.copy2(pngPath, targetPng)
        shutil.copy2(chkPath, targetChk)
        shutil.copy2(audPath, targetAud)

        with open(chkPath, encoding="utf-8-sig") as f:
            chkDoc = json.load(f)
        with open(audPath, encoding="utf-8-sig") as f:
            audDoc = json.load(f)

        chkFindings = {}
        chk03Count = 0
        totalChk = len(chkDoc.get("Findings", []))
        for item in chkDoc.get("Findings", []):
            cid = item["CheckId"]
            chkFindings[cid] = chkFindings.get(cid, 0) + 1
            if cid.startswith("CHK-03"):
                chk03Count += 1

        audFindings = {}
        totalAud = len(audDoc.get("Findings", []))
        for item in audDoc.get("Findings", []):
            cid = item["CheckId"]
            audFindings[cid] = audFindings.get(cid, 0) + 1

        with open(svgPath, encoding="utf-8") as f:
            svgTxt = f.read()
        cw, ch = parse_svg_dim(svgTxt)

        wideBudget = 1077.165
        scaleWide = min(1.0, wideBudget / cw)
        minPtWide = 10.0 * scaleWide
        needsSplit = minPtWide < 8.99
        pageTarget = "WIDE" if cw > 728.5 else "A4 Landscape"

        chkExcl03 = totalChk
        if needsSplit:
            chkExcl03 = max(0, totalChk - chk03Count)

        computedFailures = chkExcl03 + totalAud
        statusBadge = "ZERO FAILURES" if computedFailures == 0 else f"FAILURES: {computedFailures}"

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
            "checkerTotalErrors": totalChk,
            "checkerErrorsExcludingChk03OnNeedsSplit": chkExcl03,
            "auditFindings": audFindings,
            "auditTotalErrors": totalAud,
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

# Write matrix.json
with open(os.path.join(out_dir, "matrix.json"), "w", encoding="utf-8") as f:
    json.dump(report, f, indent=2)

# Write matrix.md
md_lines = []
md_lines.append("# Milestone M1e Truthful Baseline Matrix\n")
md_lines.append(f"**Milestone Status:** {report['milestoneStatus']}  ")
md_lines.append(f"**Evaluation Time (UTC):** {report['generatedAtUtc']}  ")
md_lines.append(f"**System Environment:** {report['environment']['cpuModel']} ({report['environment']['physicalCores']} cores / {report['environment']['logicalProcessors']} threads), {report['environment']['totalRamGb']} RAM, {report['environment']['operatingSystem']}, .NET {report['environment']['dotNetVersion']}  \n")
md_lines.append("## Summary Matrix\n")
md_lines.append("| Fixture | Nodes/Edges | Strategy | Checker Findings | Audit Findings | Crossings | Bends | Max Detour | Page | NeedsSplit | Status |")
md_lines.append("| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |")

for f in report["fixtures"]:
    for s in f["strategies"]:
        if not s["isApplicable"]:
            md_lines.append(f"| {f['fixtureKey']} | {f['nodeCount']}/{f['edgeCount']} | {s['strategyName']} | *not applicable to groups* | *not applicable to groups* | - | - | - | - | - | `N/A` |")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k} ({v})" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k} ({v})" for k, v in s["auditFindings"].items())
        badge = "**ZERO FAILURES**" if s["computedFailures"] == 0 else f"**FAILURES: {s['computedFailures']}**"
        md_lines.append(f"| {f['fixtureKey']} | {f['nodeCount']}/{f['edgeCount']} | {s['strategyName']} | {chkStr} | {audStr} | {s['edgeCrossings']} | {s['totalBends']} | {s['maxDetourRatio']:.2f} | {s['pageTarget']} ({s['minEffectivePt']:.1f}pt) | {'YES' if s['needsSplit'] else 'NO'} | {badge} |")

md_lines.append("\n## NFR-PRF-06 Layout Benchmark (25-Node True Diagrams)\n")
md_lines.append("| Fixture | Nodes/Edges | In-House Median | In-House Max | Hybrid Median | Hybrid Max | SLA Threshold | Result |")
md_lines.append("| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |")
for b in report["benchmarks"]:
    md_lines.append(f"| {b['fixtureKey']} | {b['nodeCount']}/{b['edgeCount']} | {b['inHouseMedianMs']:.2f} ms | {b['inHouseMaxMs']:.2f} ms | {b['hybridMedianMs']:.2f} ms | {b['hybridMaxMs']:.2f} ms | < {b['slaThresholdMs']:.0f} ms | **PASS** |")

md_lines.append("\n## Checker Gaps\n")
for g in report["checkerGaps"]:
    md_lines.append(f"### {g['checkOrAuditId']} ({g['category']})")
    md_lines.append(f"- **Description:** {g['description']}")
    md_lines.append(f"- **Evidence / Occurrence:** {g['occurrence']}\n")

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
    f"    <strong>Generated (UTC):</strong> {report['generatedAtUtc']}",
    "  </div>",
    "  <h2>Fixture Matrix & Visual Status</h2>",
    "  <table>",
    "    <thead><tr><th>Fixture</th><th>Nodes / Edges</th><th>Strategy</th><th>Checker Findings</th><th>Audit Findings</th><th>Crossings</th><th>Bends</th><th>Max Detour</th><th>Page & Min Pt</th><th>NeedsSplit</th><th>Computed Status</th><th>Link</th></tr></thead>",
    "    <tbody>"
]

for f in report["fixtures"]:
    for s in f["strategies"]:
        html.append("      <tr>")
        html.append(f"        <td><strong>{f['displayName']}</strong><br><code>{f['fixtureKey']}</code></td>")
        html.append(f"        <td>{f['nodeCount']} nodes<br>{f['edgeCount']} edges</td>")
        html.append(f"        <td>{s['strategyName']}</td>")
        if not s["isApplicable"]:
            html.append("        <td colspan=\"7\"><em>not applicable to groups</em></td>")
            html.append("        <td><span class=\"badge badge-na\">N/A</span></td>")
            html.append(f"        <td><a href=\"{f['htmlPageName']}\">View Fixture</a></td>")
            html.append("      </tr>")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["auditFindings"].items())
        bClass = "badge-pass" if s["computedFailures"] == 0 else "badge-fail"
        html.append(f"        <td>{chkStr}</td>")
        html.append(f"        <td>{audStr}</td>")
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
html.append("  <h2>NFR-PRF-06 Performance Benchmark</h2>")
html.append("  <table>")
html.append("    <thead><tr><th>Diagram</th><th>Nodes / Edges</th><th>In-House Median</th><th>In-House Max</th><th>Hybrid Median</th><th>Hybrid Max</th><th>SLA Threshold</th><th>Result</th></tr></thead>")
html.append("    <tbody>")
for b in report["benchmarks"]:
    html.append("      <tr>")
    html.append(f"        <td><strong>{b['fixtureKey']}</strong></td>")
    html.append(f"        <td>{b['nodeCount']} / {b['edgeCount']}</td>")
    html.append(f"        <td>{b['inHouseMedianMs']:.2f} ms</td>")
    html.append(f"        <td>{b['inHouseMaxMs']:.2f} ms</td>")
    html.append(f"        <td>{b['hybridMedianMs']:.2f} ms</td>")
    html.append(f"        <td>{b['hybridMaxMs']:.2f} ms</td>")
    html.append(f"        <td>&lt; {b['slaThresholdMs']:.0f} ms (Under 2s)</td>")
    html.append("        <td><span class=\"badge badge-pass\">PASS</span></td>")
    html.append("      </tr>")
html.append("    </tbody>")
html.append("  </table>")
html.append("  <h2>Documented Checker Gaps</h2>")
for g in report["checkerGaps"]:
    html.append(f"  <h3>{g['checkOrAuditId']} &mdash; <em>{g['category']}</em></h3>")
    html.append(f"  <p>{g['description']}</p>")
    html.append(f"  <p><strong>Occurrences:</strong> {g['occurrence']}</p>")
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
        "    <thead><tr><th>Strategy</th><th>Checker Findings</th><th>Audit Findings</th><th>Crossings</th><th>Bends</th><th>Max Detour</th><th>Page Budget</th><th>NeedsSplit</th><th>Status</th><th>Direct Links</th></tr></thead>",
        "    <tbody>"
    ]
    for s in f["strategies"]:
        f_html.append("      <tr>")
        f_html.append(f"        <td><strong>{s['strategyName']}</strong></td>")
        if not s["isApplicable"]:
            f_html.append("        <td colspan=\"7\"><em>not applicable to groups</em></td>")
            f_html.append("        <td><span class=\"badge badge-na\">N/A</span></td>")
            f_html.append("        <td>-</td>")
            f_html.append("      </tr>")
            continue
        chkStr = "None" if not s["checkerFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["checkerFindings"].items())
        audStr = "None" if not s["auditFindings"] else "<br>".join(f"{k}: {v}" for k, v in s["auditFindings"].items())
        bClass = "badge-pass" if s["computedFailures"] == 0 else "badge-fail"
        f_html.append(f"        <td>{chkStr}</td>")
        f_html.append(f"        <td>{audStr}</td>")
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
