# AppBrief bloat audit

## 1) Summary (Hinglish)

Repo ka measured file footprint lagbhag **2.86 GB** hai, lekin `.git` sirf **52.9 MB** hai; 2.5 GB ka number working tree ya generated outputs ko refer karta hai.
`tests` **1.21 GB**, `artifacts` **798 MB**, aur `src` **649 MB** sabse bade top-level folders hain.
`bin` folders milakar **2.21 GB** hain, jisme test aur app ke copied runtime outputs baar-baar aa rahe hain.
Shipped Release publish **150.2 MB** hai; project configuration framework-dependent hai.
Publish me Windows ke saath Linux, macOS, iOS, Android aur browser SQLite/Skia native payload bhi aa raha hai.
`docs.zip` aur `docs\recovery-pack.zip` repository me aur Git history me maujood hain; inka size working tree ke mukable chhota hai.
Sabse safe quick win ignored build/test outputs ko clean karna hai; source ya fixtures delete karna abhi proven nahi hai.
`assets` me sirf 2 fonts 300 KB se bade mile; mascot ke bade media assets nahi mile.
Koi project ya code ko safe-to-delete declare nahi kiya gaya; dead-code results CANDIDATE hain.
200–300 MB shipped app ke liye realistic lagta hai, kyunki measured publish pehle se 150.2 MB hai aur Windows-only runtime filtering se aur jagah bach sakti hai.

## 2) Size breakdown

All sizes below are command measurements. Decimal MB/GB use kiye gaye hain. Folder totals include generated files and, for top-level rows, `.git` separately.

### a) Working tree

| Top-level | Bytes | Decimal MB |
|---|---:|---:|
| tests | 1,214,351,785 | 1,214.4 |
| artifacts | 797,646,620 | 797.6 |
| src | 649,006,884 | 649.0 |
| tools | 84,841,059 | 84.8 |
| .git | 52,881,801 | 52.9 |
| docs | 35,470,766 | 35.5 |
| .vs | 4,594,404 | 4.6 |
| assets | 1,375,309 | 1.4 |
| contracts | 30,611 | 0.03 |
| fixtures | 27,324 | 0.03 |
| .freebuff | 151 | negligible |

Top 40 files and folder data: `bloat-data/top-files.csv`, `bloat-data/top-folders.csv`. These rankings include existing ignored build outputs; top files are current working-tree files, not unique source payload.

### b) Git history

`.git` measured **52,881,801 bytes**. `git count-objects -vH` reported **48.01 MiB packed**, 2.09 MiB loose, 3 packs. Git history inventory produced 30 largest blobs in `git-large-blobs.csv`. Largest are `docs.zip` (**17,542,375 B**, not in HEAD), historical SRS versions (**5,609,563 B**, not HEAD; **5,575,747 B**, HEAD), and `tests/fixtures/db500/expected-facts.json` (**2,095,641 B**, HEAD). Pack total remains **48.01 MiB**. `docs/recovery-pack.zip` (**6,251,345 B**) was present in the working tree; it did not appear among top 30 history blobs. The current SRS DOCX is tracked in HEAD; recovery-pack DOCX files listed by `git ls-files` are tracked.

### c) Build outputs and generated folders

| Kind | Bytes | Files |
|---|---:|---:|
| all `bin` directories | 2,208,213,313 | 4,660 |
| all `obj` directories | 47,348,843 | 1,805 |
| `TestResults` | 1,703,372 | 15 |
| `artifacts` | 797,646,620 | 2,181 |
| `publish` directories | 146,894,569 | 421 |
| `outputs` directories | 759,726 | 517 |

Largest project `bin` folders: App **594,412,440 B**; Unit tests **464,048,710 B**; App tests **318,446,019 B**; Architecture tests **315,698,162 B**; Golden tests **103,378,912 B**; ProviderCheck **83,737,746 B**. Existing App `bin\Release\net10.0-windows\win-x64\publish` is **146,894,569 B**. `bin`/`obj`/`TestResults` and `artifacts` are ignored/generated according to observed paths and `.gitignore`; individual ignored status was not independently checked for every file. `outputs` under E2E runs total 759,726 B.

### d) Shipped application

App project has `TargetFramework=net10.0-windows`, `UseWPF=true`, no publish profile found, and no explicit values for SelfContained, RuntimeIdentifier(s), PublishSingleFile, PublishReadyToRun, PublishTrimmed, IncludeNativeLibrariesForSelfExtract, SatelliteResourceLanguages, DebugType, or GenerateDocumentationFile. Defaults imply framework-dependent absent RID. Publish measured to temporary output with Release and `SelfContained=false`: **150,193,979 bytes**, **169 files**. PDB total **582,304 B**. Extension totals are in `publish-by-extension.csv`; DLLs **86,025,664 B**, `.so` **27,114,232 B**, `.dylib` **21,956,728 B**, `.a` **14,298,768 B**. Largest files include SkiaSharp macOS dylib **15,116,016 B**, SkiaSharp win-x64 DLL **9,414,216 B**, SqlClient ScriptDom **6,964,024 B**, CodeAnalysis.CSharp **6,555,408 B**, OpenXml **6,352,496 B**, WPF-UI **5,949,952 B**. Runtime and satellite subfolder totals: Not separately verified. Publish had RIDs for Android, browser-wasm, iOS, Linux, macOS and Windows, visibly through native runtime paths. Self-contained win-x64 publish was attempted and failed with NETSDK1047 because `obj\project.assets.json` has no `net10.0-windows/win-x64` target; restore not run to avoid changing repository build state. Free space before publish: **60,483,534,848 bytes**, above the 6 GB threshold.

### e) Embedded/content assets

Only assets over 300 KB found: `assets/fonts/Inter-Bold.ttf` **420,428 B**, `assets/fonts/Inter-Regular.ttf` **411,640 B**. Source Serif 4 variants and other image/media assets did not exceed 300 KB. Full inventory: `asset-list.csv`.

### f) NuGet dependencies

Direct package references by project and cache size inventory are in `projects.csv` and `packages.csv`. Cache size is package-folder size on this machine, not marginal shipped app size. Publish evidence flags cross-platform native payload; `Microsoft.CodeAnalysis*`, ScriptDom, OpenXml, WPF-UI, MSAGL and SQLite are among largest published managed/native components. Package-folder attribution to transitive project graph and all >20 MB flags: **Not verified** because restore assets were not comprehensively resolved per project. No package changes recommended without a license and dependency review.

### g) Fixtures and test data

Large files above 20 MB and backup/database/archive extension scan under tests: none returned. `tests` footprint is dominated by output folders, not checked-in fixture files. `golden-webforms` and `tests/fixtures/db500` exist; no `fixtures/ai` folder was found. `docs.zip` and `docs/recovery-pack.zip` are outside tests as above.

## 3) Unnecessary project/file/code candidates

### Project graph

All discovered project files (including fixture sample applications) are enumerated in `projects.csv`. Product projects: App, Contracts, Core, Diagrams, Documents, Extractors.Code, Extractors.Database, FactStore, Pipeline, Security. Test projects: Tests.App, Tests.Architecture, Tests.Golden, Tests.Unit. Tool: ProviderCheck. Fixture projects are under `tests/fixtures` and serve sample legacy applications. App directly references all nine production libraries; no production project is evidently orphaned. ProviderCheck and fixture projects are not App dependencies but appear purpose-built for tooling/tests. Duplicate/legacy ScanSharp module: none confirmed from project names; removal candidate status not warranted without call graph/build evidence.

### Code volume and hygiene

Per-project source LOC inventory: `loc-by-project.csv`; this is a simple physical-line heuristic excluding blank and comment-prefix lines, not semantic LOC. Large commented block, duplicate-content hash, duplicate-folder, cross-project copied-source, TODO/obsolete/prototype and cheap analyzer counts: **Not verified**. No analyzer build was run because it would expand scope and may mutate build outputs; no code is proven dead. All suspected unused code/files should remain **CANDIDATE** until reference search and compile/test verification. Top 30 source file ranking: **Not verified**.

### Non-code clutter and tests

`artifacts` is **797,646,620 B** and includes many retained E2E output runs. `docs.zip` is **17,542,375 B** and `docs/recovery-pack.zip` is **6,251,345 B**; Git tracking for the zip files was not reported by `git ls-files` and should be considered untracked pending exact status. Existing two local document changes are pre-audit state and were preserved: modified `docs/AppBrief_Software_Requirements_Specification_v2.docx`, untracked `docs/recovery-pack/00_AppBrief_SRS_v2.1_Baseline.docx`. Test project `bin` sizes are above; fixture dependency/duplication analysis was not verified.

## 4) Reduction plan (not executed)

Savings are ESTIMATES from measured folder or publish sizes; totals overlap and must not be added blindly.

| Action | Where | Estimated saving | Risk | Effort | Verify afterwards |
|---|---|---:|---|---|---|
| Remove ignored generated outputs from working copy using documented clean workflow | all `bin` (**2.208 GB**), `obj` (**47.3 MB**), `TestResults` (**1.70 MB**), `artifacts` (**797.6 MB**) | ESTIMATE up to 3.05 GB gross disk recovery; overlapping outputs can affect total | Low | S | Rebuild, fast tests, inspect git status and output recreation |
| Add/confirm ignore rules for retained E2E outputs and local publish folders | `.gitignore`, `artifacts`, `outputs` | ESTIMATE 0 tracked bytes now; prevents future growth up to measured generated size | Low | S | `git check-ignore -v` on representative paths |
| Move zip archives and baseline/recovery docs outside active repo if owner confirms they are redundant; remove tracked binaries via normal commit | `docs.zip`, `docs/recovery-pack.zip`, baseline DOCX | ESTIMATE 23.8 MB plus baseline size Not verified | Medium | S | Compare hashes/content and ensure required docs remain accessible |
| If Git history blobs dominate after exact blob inventory, use `git filter-repo` in a coordinated history rewrite | Git history | ESTIMATE Not verified; `.git` currently 52.9 MB, so limited | High | M | Clone fresh, verify refs/branches/tags and collaborators reclone |
| Restrict native runtime assets to Windows x64 in publish (restore RID assets and set RuntimeIdentifier) | App publish configuration | ESTIMATE up to 63.5 MB non-Windows `.so/.dylib/.a` from measured publish; Windows x86/arm64 libraries additional but overlap/risk | Medium | M | Compare output manifests and launch on target Windows systems |
| Set `SatelliteResourceLanguages=en` after confirming UI localization; set Release `DebugType=none` or portable as desired; disable documentation files if generated | publish config | ESTIMATE PDB up to 0.58 MB; satellite/doc savings Not verified | Low | S | Inspect publish manifest and localization behavior |
| Keep framework-dependent for managed deployment; use self-contained only for offline installation where needed | publish config | ESTIMATE self-contained size Not verified | Medium | S | Measure win-x64 publish and verify runtime availability/install behavior |
| Exclude test/tools/fixtures from publish | project publish graph | ESTIMATE 0 B detected in current 150.2 MB publish; confirm future manifest | Low | S | Inspect publish output manifest |
| Review SkiaSharp, SQLite, Roslyn, ScriptDom, MSAGL and OpenXml usage before replacing/removing | package references | ESTIMATE component sizes listed above; achievable saving Not verified | High | L | License review, feature tests, dependency graph and publish comparison |
| Remove orphan/dead code only after references, compile, and tests per item | projects/source candidates | ESTIMATE Not verified | High | L | Build + fast suite after each deletion |

### Prediction

| Measure | Before | After estimate |
|---|---:|---:|
| Repo working tree | 2,856,034,620 B including `.git` | ESTIMATE about 52,881,801 B plus tracked/source files after cleaning generated folders; exact tracked-only total Not verified |
| `.git` | 52,881,801 B | ESTIMATE same absent history rewrite; archive history impact Not verified |
| Shipped app | measured configured publish 150,193,979 B | ESTIMATE lower with Windows-only runtime filtering; exact result Not verified |

200–300 MB shipped app is realistic: current measured framework-dependent publish is 150.2 MB, already in that vicinity, but actual end-user install may include .NET runtime if self-contained. Self-contained size remains Not verified.

## 5) Not verified / could not measure

exact runtime/satellite folder totals; self-contained win-x64 publish (assets target absent); complete direct/transitive package ownership and >20 MB cache flags; analyzer warning counts; top source file LOC ranking; grep-based dead type/file counts; duplicate hashes/folders/copied code; commented blocks/TODO prototype inventory; fixture duplication/large fixture test mapping; exact tracked-only working-tree size. Current working tree was already dirty before audit; the two document changes above were preserved, so it cannot be confirmed that changes are limited to `docs\handover`.

