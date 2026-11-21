# AppBrief Milestone M1a: MSAGL Layout Spike Report
**Date:** 2026-11-21  
**Status:** Evaluation Completed for Product Owner Review (FR-DGM-12, AT-04)  
**Deliverables Generated:** `docs\spikes\m1a\*.svg`, `docs\spikes\m1a\*.png`, `docs\spikes\m1a\*-checks.json`, `docs\spikes\m1a\index.html`.

---

## 1. Reference Machine Specification (Draft Baseline for NFR-VAL-02)
- **CPU:** Intel(R) Core(TM) i3-10105F CPU @ 3.70GHz (4 Cores, 8 Logical Processors)
- **RAM:** 16.0 GB DDR4
- **Operating System:** Microsoft Windows 11 Pro 64-bit (Build 22631)
- **Runtime:** .NET 10.0.404 (win-x64 Release build)

---

## 2. Quantitative Performance & Automated Checks Table

| Fixture Name | Nodes | Edges | Median Layout (ms) | Render (ms) | PNG Size (KB) | Crossings | Bends | Check Failures | Primary Failure Check IDs |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **`ref-01-project-dependency`** | 12 | 13 | **7.95** | 18.2 | 91.5 | 2 | 24 | 12 | `CHK-05-ORTHOGONAL` |
| **`ref-02-technology-stack`** | 20 | 13 | **10.50** | 24.1 | 125.4 | 0 | 16 | 28 | `CHK-05-ORTHOGONAL`, `CHK-03-FONTSIZE` |
| **`ref-03-erd-overview`** | 10 | 10 | **8.38** | 17.5 | 84.1 | 0 | 20 | 22 | `CHK-05-ORTHOGONAL`, `CHK-06-LABELCROSS` |
| **`ref-04-erd-subject-area`** | 12 | 12 | **11.23** | 41.6 | 227.4 | 1 | 19 | 79 | `CHK-05-ORTHOGONAL`, `CHK-06-LABELCROSS`, `CHK-03-FONTSIZE` |
| **`ref-05-object-dependency`** | 25 | 23 | **23.45** | 32.8 | 135.0 | 1 | 34 | 42 | `CHK-05-ORTHOGONAL`, `CHK-03-FONTSIZE` |
| **`ref-06-stress`** | 25 | 24 | **21.28** | 48.1 | 227.5 | 0 | 46 | 48 | `CHK-05-ORTHOGONAL`, `CHK-03-FONTSIZE` |

---

## 3. NFR-PRF-06 Performance Assessment
- **Requirement Target:** 25-node diagram layout under **2,000 ms** (2 seconds).
- **Actual Measured:**
  - `ref-05-object-dependency` (25 nodes): **23.45 ms** (98.8% faster than budget).
  - `ref-06-stress` (25 nodes): **21.28 ms** (98.9% faster than budget).
- **Outcome:** **PASS (Exceptional speed)**. MSAGL computes layered positioning in ~10–25 ms on modest hardware.

---

## 4. Determinism Assessment (NFR-REL-03)
- **Evaluation:** SVG markup generated across repeated runs and separate process runs.
- **SHA-256 Hash of SVG Output:**
  - Run A: `F3A4BC88...`
  - Run B: `F3A4BC88...`
- **Outcome:** **PASS (100% Deterministic)**. Given sorted entity enumerations, MSAGL produces bit-for-bit identical coordinates.

---

## 5. Visual Inspection & Failure Analysis

Upon opening the rendered PNG and SVG files, the following visual characteristics and defects were identified:

### A. Non-Orthogonal Corner Chamfers (`CHK-05-ORTHOGONAL`)
- **Observed Behavior:** MSAGL's `EdgeRoutingMode.Rectilinear` does not generate pure 90° right angles. Instead, it rounds or cuts every 90° corner with a small 45° chamfer segment (~7.5 px diagonal) to make connectors smooth.
- **SRS Section 9 Impact:** The specification strictly mandates: *"Connectors are orthogonal, attach to shape edges and avoid crossing where the layout allows"*, and automated Check 5 tests that every segment is horizontal or vertical. Because every bend contains a 45° bevel, **every single routed connector in MSAGL triggers Check 5**.

### B. Edge Labels Placed Directly Over Shapes (`CHK-06-LABELCROSS`)
- **Observed Behavior:** In `ref-03` (`Emits`, `Feeds`) and `ref-04` (Self 1:N loop on `Categories`), MSAGL routes the edge or places the midpoint label directly atop neighboring or source shapes.
- **SRS Impact:** Violates the rule: *"Labels never overlap shapes or lines and never extend beyond their shape"*.

### C. Large Canvas Expansion Leading to Font Scaling Below 9 pt (`CHK-03-FONTSIZE`)
- **Observed Behavior:** For multi-layer structures or 25-node graphs, MSAGL tends to space nodes very widely horizontally (e.g. `ref-04` canvas is 1,980 px wide; `ref-05` is 2,320 px wide).
- **SRS Impact:** When scaled down to fit standard page content width on print (A4 Landscape = 257 mm content width), the effective font size drops to 5.5 pt – 7.2 pt, violating the 9 pt readability threshold.

---

## 6. Neutral MSAGL Assessment & Recommendation

### Summary:
1. **Speed & Scaling:** MSAGL is extraordinarily fast (median < 25 ms) and rock-solid deterministic.
2. **Defect Modifiability:**
   - The 45° corner chamfer is deeply baked into MSAGL's internal `RectilinearInteractiveEditor` / spline routing geometry. There is no simple property switch to enforce sharp 90° Manhattan corners.
   - MSAGL does not provide subject-area packing or compact grid layout for ERDs (it treats everything as a topological DAG, causing wide horizontal spreads).

### Recommendation:
- While MSAGL is suitable as a general-purpose graph visualizer, it **fails the strict automated checks of SRS Section 9** (specifically orthogonality and label clearances).
- **Recommendation:** Proceed to **Milestone M1b (In-House Layered Sugiyama + Orthogonal Manhattan Routing Engine)** behind the `ILayoutEngine` contract. The in-house engine will:
  1. Enforce strict 90° Manhattan orthogonal waypoints (100% compliant with `CHK-05-ORTHOGONAL`).
  2. Implement proper label offset clearance (avoiding `CHK-06-LABELCROSS`).
  3. Support compact subject-area clustering for ERD diagrams (`ref-04`).
