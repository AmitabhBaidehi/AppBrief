#!/usr/bin/env python3
import json
import os
import subprocess
import sys
import hashlib
import tempfile
import shutil

repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
output_json_path = os.path.join(repo_root, "docs", "spikes", "m1e", "determinism.json")

print("Starting 2 separate process runs of spike generation...")

def run_spike_in_process(work_dir):
    cmd = [
        "dotnet", "test",
        os.path.join(repo_root, "tests", "AppBrief.Tests.Golden", "AppBrief.Tests.Golden.csproj"),
        "-c", "Release",
        "--filter", "FullyQualifiedName~RunAllStrategiesOnFixture"
    ]
    res = subprocess.run(cmd, cwd=repo_root, capture_output=True, text=True)
    if res.returncode != 0:
        print("Spike generation failed in process:", res.stderr, res.stdout)
        sys.exit(1)

# Step 1: Snapshot current files on disk as Run 1
fixture_defs = [
    "ref-01-project-dependency",
    "ref-02-technology-stack",
    "ref-03-erd-overview",
    "ref-04-erd-subject-area",
    "ref-05-object-dependency",
    "ref-06-stress"
]
strats = ["inhouse", "msagl_hybrid", "msagl"]

m1e_dir = os.path.join(repo_root, "docs", "spikes", "m1e")

def collect_hashes():
    hashes = {}
    for f in fixture_defs:
        for s in strats:
            svg_path = os.path.join(m1e_dir, f, f"{s}.svg")
            png_path = os.path.join(m1e_dir, f, f"{s}.png")
            chk_path = os.path.join(m1e_dir, f, f"{s}.checks.json")
            aud_path = os.path.join(m1e_dir, f, f"{s}.audit.json")

            if os.path.exists(svg_path):
                with open(svg_path, "rb") as fp:
                    hashes[f"{f}/{s}.svg"] = hashlib.sha256(fp.read()).hexdigest()

            if os.path.exists(png_path):
                with open(png_path, "rb") as fp:
                    hashes[f"{f}/{s}.png"] = hashlib.sha256(fp.read()).hexdigest()

            if os.path.exists(chk_path):
                with open(chk_path, "r", encoding="utf-8-sig") as fp:
                    doc = json.load(fp)
                if "Metrics" in doc and "LayoutTimeMs" in doc["Metrics"]:
                    del doc["Metrics"]["LayoutTimeMs"]
                norm = json.dumps(doc, sort_keys=True).encode("utf-8")
                hashes[f"{f}/{s}.checks.json"] = hashlib.sha256(norm).hexdigest()

            if os.path.exists(aud_path):
                with open(aud_path, "r", encoding="utf-8-sig") as fp:
                    doc = json.load(fp)
                norm = json.dumps(doc, sort_keys=True).encode("utf-8")
                hashes[f"{f}/{s}.audit.json"] = hashlib.sha256(norm).hexdigest()
    return hashes

# Process 1
print("Running Process 1...")
run_spike_in_process(repo_root)
run1_hashes = collect_hashes()

# Process 2
print("Running Process 2...")
run_spike_in_process(repo_root)
run2_hashes = collect_hashes()

# Compare
differences = []
all_keys = sorted(set(run1_hashes.keys()) | set(run2_hashes.keys()))
for k in all_keys:
    h1 = run1_hashes.get(k)
    h2 = run2_hashes.get(k)
    if h1 != h2:
        differences.append({
            "file": k,
            "run1Hash": h1,
            "run2Hash": h2
        })

# Compute distinct visual and JSON hashes
visual_files = [k for k in all_keys if k.endswith(".svg") or k.endswith(".png")]
svg_hashes = set(run2_hashes[k] for k in all_keys if k.endswith(".svg"))
png_hashes = set(run2_hashes[k] for k in all_keys if k.endswith(".png"))
chk_hashes = set(run2_hashes[k] for k in all_keys if k.endswith(".checks.json"))
aud_hashes = set(run2_hashes[k] for k in all_keys if k.endswith(".audit.json"))

out_data = {
    "totalFilesCompared": len(all_keys),
    "totalVisualFiles": len(visual_files),
    "distinctSvgHashes": len(svg_hashes),
    "distinctPngHashes": len(png_hashes),
    "distinctChecksHashes": len(chk_hashes),
    "distinctAuditHashes": len(aud_hashes),
    "strippedFields": ["Metrics.LayoutTimeMs (in checks.json)"],
    "differencesCount": len(differences),
    "differences": differences,
    "verifiedDeterministic": (len(differences) == 0)
}

os.makedirs(os.path.dirname(output_json_path), exist_ok=True)
with open(output_json_path, "w", encoding="utf-8") as fp:
    json.dump(out_data, fp, indent=2)

print(f"Determinism verification complete. Differences: {len(differences)}. Written to {output_json_path}")
