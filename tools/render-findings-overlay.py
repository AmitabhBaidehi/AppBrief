#!/usr/bin/env python3
"""
tools/render-findings-overlay.py
Renders debug overlays for all fixtures and strategies:
- Audit text bounding boxes in thin blue
- Offending connector segments in magenta
- Node rectangles in green
Saves to docs/spikes/m1e/overlays/<fixture>-<strategy>.png
"""

import os
import glob
import re
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPIKES_DIR = os.path.join(ROOT, "docs", "spikes", "m1e")
OVERLAYS_DIR = os.path.join(SPIKES_DIR, "overlays")

os.makedirs(OVERLAYS_DIR, exist_ok=True)

def parse_path_points(d):
    tokens = re.findall(r"([A-Za-z]|[-+]?(?:\d*\.\d+|\d+))", d)
    points = []
    i = 0
    curr = None
    while i < len(tokens):
        cmd = tokens[i]
        if cmd in ("M", "L"):
            x = float(tokens[i+1])
            y = float(tokens[i+2])
            curr = (x, y)
            points.append(curr)
            i += 3
        elif cmd == "V":
            y = float(tokens[i+1])
            curr = (curr[0], y) if curr else (0.0, y)
            points.append(curr)
            i += 2
        elif cmd == "H":
            x = float(tokens[i+1])
            curr = (x, curr[1]) if curr else (x, 0.0)
            points.append(curr)
            i += 2
        else:
            i += 1
    return points

def segment_intersects_box(p1, p2, box, padding=-1.0):
    bx, by, bw, bh = box
    min_x = bx - padding
    max_x = bx + bw + padding
    min_y = by - padding
    max_y = by + bh + padding

    sx1, sx2 = min(p1[0], p2[0]), max(p1[0], p2[0])
    sy1, sy2 = min(p1[1], p2[1]), max(p1[1], p2[1])

    if sx2 < min_x or sx1 > max_x or sy2 < min_y or sy1 > max_y:
        return False

    is_horizontal = abs(p1[1] - p2[1]) < 0.001
    is_vertical = abs(p1[0] - p2[0]) < 0.001

    if is_horizontal:
        y = p1[1]
        if y > min_y and y < max_y:
            overlap = min(sx2, max_x) - max(sx1, min_x)
            return overlap > 0.001
        return False

    if is_vertical:
        x = p1[0]
        if x > min_x and x < max_x:
            overlap = min(sy2, max_y) - max(sy1, min_y)
            return overlap > 0.001
        return False

    return False

def render_overlay_for_svg(svg_path, png_path, out_png_path):
    tree = ET.parse(svg_path)
    root = tree.getroot()

    # Get canvas dimensions
    w_str = root.get("width", "1000")
    h_str = root.get("height", "1000")
    w = int(float(w_str))
    h = int(float(h_str))

    # Base image: load png if exists, otherwise blank white
    if os.path.exists(png_path):
        base_img = Image.open(png_path).convert("RGBA")
        scale_x = base_img.width / w
        scale_y = base_img.height / h
    else:
        scale_x = scale_y = 1.0
        base_img = Image.new("RGBA", (w, h), (255, 255, 255, 255))

    overlay = Image.new("RGBA", base_img.size, (255, 255, 255, 0))
    draw = ImageDraw.Draw(overlay)

    # 1. Parse Nodes (Green)
    node_rects = []
    for g in root.iter("{http://www.w3.org/2000/svg}g"):
        role = g.get("data-role", "")
        if role in ("node", "table"):
            r = g.find("{http://www.w3.org/2000/svg}rect")
            if r is not None:
                rx = float(r.get("x", 0))
                ry = float(r.get("y", 0))
                rw = float(r.get("width", 0))
                rh = float(r.get("height", 0))
                node_rects.append((rx, ry, rw, rh))
                # draw green rectangle
                p0 = (rx * scale_x, ry * scale_y)
                p1 = ((rx + rw) * scale_x, (ry + rh) * scale_y)
                draw.rectangle([p0, p1], outline=(0, 200, 0, 255), width=2)

    # 2. Parse Text boxes (Thin blue)
    text_boxes = []
    for t in root.iter("{http://www.w3.org/2000/svg}text"):
        tx = float(t.get("x", 0))
        ty = float(t.get("y", 0))
        tl = float(t.get("textLength", 0))
        fs_str = t.get("font-size", "10").replace("pt", "").replace("px", "")
        fs = float(fs_str)
        anchor = t.get("text-anchor", "")
        if tl <= 0:
            tl = len(t.text or "") * (fs * 0.65)
        bx = tx - tl / 2.0 if anchor == "middle" else tx
        by = ty - (fs * 0.9)
        bh = fs * 1.25
        text_boxes.append((bx, by, tl, bh, t.text or "", t.get("data-role", "")))
        # draw thin blue rectangle
        p0 = (bx * scale_x, by * scale_y)
        p1 = ((bx + tl) * scale_x, (by + bh) * scale_y)
        draw.rectangle([p0, p1], outline=(0, 100, 255, 200), width=1)

    # 3. Parse Connectors and check collisions with text boxes
    for p in root.iter("{http://www.w3.org/2000/svg}path"):
        role = p.get("data-role", "")
        marker = p.get("marker-end")
        if role != "edge" and marker is None:
            continue
        d = p.get("d", "")
        pts = parse_path_points(d)
        if len(pts) < 2:
            continue

        for i in range(len(pts) - 1):
            p1 = pts[i]
            p2 = pts[i+1]
            collides = False
            for tb in text_boxes:
                if segment_intersects_box(p1, p2, (tb[0], tb[1], tb[2], tb[3]), padding=-1.0):
                    collides = True
                    break
            if collides:
                # draw offending connector segment in magenta
                s0 = (p1[0] * scale_x, p1[1] * scale_y)
                s1 = (p2[0] * scale_x, p2[1] * scale_y)
                draw.line([s0, s1], fill=(255, 0, 255, 255), width=3)

    final_img = Image.alpha_composite(base_img, overlay)
    final_img.save(out_png_path, "PNG")
    print(f"Rendered overlay: {out_png_path}")

def main():
    for fixture_dir in sorted(glob.glob(os.path.join(SPIKES_DIR, "ref-*"))):
        if not os.path.isdir(fixture_dir):
            continue
        fixture_name = os.path.basename(fixture_dir)
        for strategy in ["inhouse", "msagl_hybrid", "msagl"]:
            svg_path = os.path.join(fixture_dir, f"{strategy}.svg")
            png_path = os.path.join(fixture_dir, f"{strategy}.png")
            if os.path.exists(svg_path):
                out_png = os.path.join(OVERLAYS_DIR, f"{fixture_name}-{strategy}.png")
                render_overlay_for_svg(svg_path, png_path, out_png)

if __name__ == "__main__":
    main()
