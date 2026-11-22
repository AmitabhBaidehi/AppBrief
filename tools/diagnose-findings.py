import json
import os
import re
import xml.etree.ElementTree as ET

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
spikes_dir = os.path.join(repo_root, "docs", "spikes", "m1e")

fixtures = [
    "ref-01-project-dependency",
    "ref-02-technology-stack",
    "ref-03-erd-overview",
    "ref-04-erd-subject-area",
    "ref-05-object-dependency",
    "ref-06-stress"
]
strats = ["inhouse", "msagl_hybrid", "msagl"]

detailed_findings = []
summary_counts = {}

for fix in fixtures:
    for st in strats:
        svg_p = os.path.join(spikes_dir, fix, f"{st}.svg")
        aud_p = os.path.join(spikes_dir, fix, f"{st}.audit.json")
        if not os.path.exists(svg_p) or not os.path.exists(aud_p):
            continue

        tree = ET.parse(svg_p)
        root = tree.getroot()

        # Connectors map
        connectors = {}
        for path in root.findall(".//{*}path"):
            d = path.attrib.get("d", "")
            f = path.attrib.get("data-from", "unknown")
            t = path.attrib.get("data-to", "unknown")
            cid = f"{f}->{t}"
            pts = []
            for m in re.finditer(r"([ML])\s*([0-9\.\-]+)\s+([0-9\.\-]+)", d):
                pts.append((float(m.group(2)), float(m.group(3))))
            if len(pts) >= 2:
                connectors[cid] = pts

        # Text boxes map
        boxes = {}
        for text in root.findall(".//{*}text"):
            role = text.attrib.get("data-role", "text")
            tx = float(text.attrib.get("x", "0"))
            ty = float(text.attrib.get("y", "0"))
            fs_val = text.attrib.get("font-size", "10")
            clean_fs = re.sub(r"[^\d.]", "", fs_val)
            fs = float(clean_fs) if clean_fs else 10.0
            val = text.text or ""
            tl_attr = text.attrib.get("textLength")
            tl = float(tl_attr) if tl_attr else (len(val) * fs * 0.65)
            th = fs * 1.25
            anchor = text.attrib.get("text-anchor", "")
            bx = tx - (tl / 2.0) if anchor == "middle" else tx
            by = ty - (fs * 0.9)
            df = text.attrib.get("data-from", "")
            dt = text.attrib.get("data-to", "")
            if df and dt:
                bid = f"{df}->{dt}:{val}"
            else:
                bid = f"text:{val}"
            boxes[bid] = (bx, by, tl, th, role)

        # Shapes map
        shapes = {}
        for g in root.findall(".//{*}g"):
            gid = g.attrib.get("data-id") or g.attrib.get("id")
            role = g.attrib.get("data-role", "box")
            rect = g.find("{*}rect")
            if rect is not None and gid:
                rx = float(rect.attrib.get("x", "0"))
                ry = float(rect.attrib.get("y", "0"))
                rw = float(rect.attrib.get("width", "0"))
                rh = float(rect.attrib.get("height", "0"))
                shapes[gid] = (rx, ry, rw, rh, role)

        with open(aud_p, encoding="utf-8-sig") as af:
            aud = json.load(af)

        for finding in aud.get("Findings", []):
            cid = finding["CheckId"]
            elem_ids = finding.get("ElementIds", [])
            conn_id = elem_ids[0] if len(elem_ids) > 0 else "unknown"
            other_id = elem_ids[1] if len(elem_ids) > 1 else "none"

            loc = "mid-path"
            pen_depth = 0.0
            coords = ""
            other_role = "unknown"

            pts = connectors.get(conn_id, [])
            if pts:
                p_start = pts[0]
                p_end = pts[-1]

                if other_id in boxes:
                    bx, by, bw, bh, other_role = boxes[other_id]
                    coords = f"box=({bx:.1f},{by:.1f},{bw:.1f},{bh:.1f})"

                    for i in range(len(pts) - 1):
                        p1 = pts[i]
                        p2 = pts[i + 1]
                        s_min_x = min(p1[0], p2[0])
                        s_max_x = max(p1[0], p2[0])
                        s_min_y = min(p1[1], p2[1])
                        s_max_y = max(p1[1], p2[1])

                        if not (s_max_x <= bx or s_min_x >= bx + bw or s_max_y <= by or s_min_y >= by + bh):
                            d_start = min(abs(p1[0] - p_start[0]) + abs(p1[1] - p_start[1]),
                                          abs(p2[0] - p_start[0]) + abs(p2[1] - p_start[1]))
                            d_end = min(abs(p1[0] - p_end[0]) + abs(p1[1] - p_end[1]),
                                        abs(p2[0] - p_end[0]) + abs(p2[1] - p_end[1]))
                            if min(d_start, d_end) <= 12.0:
                                loc = "at-port"

                            overlap_x = min(s_max_x, bx + bw) - max(s_min_x, bx)
                            overlap_y = min(s_max_y, by + bh) - max(s_min_y, by)
                            pen_depth = max(pen_depth, max(overlap_x, overlap_y))

                elif other_id in shapes:
                    sx, sy, sw, sh, other_role = shapes[other_id]
                    coords = f"shape=({sx:.1f},{sy:.1f},{sw:.1f},{sh:.1f})"
                    for i in range(len(pts) - 1):
                        d_start = min(abs(pts[i][0] - p_start[0]) + abs(pts[i][1] - p_start[1]),
                                      abs(pts[i+1][0] - p_start[0]) + abs(pts[i+1][1] - p_start[1]))
                        d_end = min(abs(pts[i][0] - p_end[0]) + abs(pts[i][1] - p_end[1]),
                                    abs(pts[i+1][0] - p_end[0]) + abs(pts[i+1][1] - p_end[1]))
                        if min(d_start, d_end) <= 12.0:
                            loc = "at-port"
                elif "SHARED" in cid or "A4" in cid:
                    other_role = "track"
                    other_pts = connectors.get(other_id, [])
                    if other_pts:
                        coords = f"conn1_len={len(pts)},conn2_len={len(other_pts)}"
                    for i in range(len(pts) - 1):
                        d_start = min(abs(pts[i][0] - p_start[0]) + abs(pts[i][1] - p_start[1]),
                                      abs(pts[i+1][0] - p_start[0]) + abs(pts[i+1][1] - p_start[1]))
                        d_end = min(abs(pts[i][0] - p_end[0]) + abs(pts[i][1] - p_end[1]),
                                    abs(pts[i+1][0] - p_end[0]) + abs(pts[i+1][1] - p_end[1]))
                        if min(d_start, d_end) <= 12.0:
                            loc = "at-port"

            key = (cid, loc)
            summary_counts[key] = summary_counts.get(key, 0) + 1

            detailed_findings.append({
                "fixture": fix,
                "strategy": st,
                "checkId": cid,
                "connectorId": conn_id,
                "otherElementId": other_id,
                "otherRole": other_role,
                "penetrationDepthPx": round(pen_depth, 2),
                "location": loc,
                "coordinates": coords,
                "message": finding["Message"]
            })

# Save findings.json
with open(os.path.join(spikes_dir, "findings.json"), "w", encoding="utf-8") as f:
    json.dump({
        "summary": {f"{k[0]} ({k[1]})": v for k, v in sorted(summary_counts.items())},
        "totalFindings": len(detailed_findings),
        "findings": detailed_findings
    }, f, indent=2)

# Write findings.md
md = [
    "# Milestone M1e Detailed Findings Diagnosis\n",
    "Comprehensive inventory and spatial classification of all audit findings across fixtures and layout strategies.\n",
    "## Findings Summary: At-Port vs. Mid-Path\n",
    "| Check ID | At-Port (<= 12px from Port) | Mid-Path (> 12px) | Total Occurrences |",
    "| :--- | :---: | :---: | :---: |"
]

all_check_ids = sorted(list(set(k[0] for k in summary_counts.keys())))
for cid in all_check_ids:
    at_port = summary_counts.get((cid, "at-port"), 0)
    mid_path = summary_counts.get((cid, "mid-path"), 0)
    md.append(f"| {cid} | {at_port} | {mid_path} | {at_port + mid_path} |")

md.append("\n## Detailed Findings Log\n")
md.append("| Fixture | Strategy | Check ID | Connector | Other Element | Location | Penetration (px) | Coords / Details |")
md.append("| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :--- |")

for item in detailed_findings:
    md.append(f"| {item['fixture']} | {item['strategy']} | {item['checkId']} | {item['connectorId']} | {item['otherElementId'][:35]} | {item['location']} | {item['penetrationDepthPx']} | {item['coordinates']} |")

with open(os.path.join(spikes_dir, "findings.md"), "w", encoding="utf-8") as f:
    f.write("\n".join(md))

print(f"findings.json and findings.md written successfully. Total findings: {len(detailed_findings)}")
