import xml.etree.ElementTree as ET

tree = ET.parse("docs/spikes/m1e/ref-04-erd-subject-area/inhouse.svg")
root = tree.getroot()
nodes = {}
for g in root.findall(".//{*}g"):
    if g.attrib.get("data-role") == "node":
        nid = g.attrib.get("data-id")
        r = g.find("{*}rect")
        nodes[nid] = (float(r.attrib["x"]), float(r.attrib["y"]), float(r.attrib["width"]), float(r.attrib["height"]))

for text in root.findall(".//{*}text"):
    if text.attrib.get("data-role") == "node-text":
        tx = float(text.attrib["x"])
        ty = float(text.attrib["y"])
        tl = float(text.attrib.get("textLength", 0))
        val = text.text or ""
        for nid, (nx, ny, nw, nh) in nodes.items():
            if nx <= tx <= nx + nw and ny <= ty <= ny + nh + 20:
                rg = (nx + nw) - (tx + tl)
                lg = tx - nx
                if rg < 15.0 or lg < 15.0:
                    print(f"Node {nid} text '{val}': node_w={nw:.1f}, text_x={tx:.1f}, text_w={tl:.1f}, left_gap={lg:.1f}, right_gap={rg:.1f}")
