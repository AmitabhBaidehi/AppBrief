# Documents view investigation — NewTest

- Reproduced read-only on a copy at `E:\Temp\appbrief-docs-view\NewTest-copy`; original `C:\Users\abaid\OneDrive\Documents\NewTest` was not modified.
- `outputs\1.0` contains 22 deliverable files (10 document titles: six legacy documents with DOCX/Markdown/PDF; four AI documents with DOCX only) plus `documents.index.json`.
- The index has only four entries: 10 (SRS), 11 (HLD), 12 (LLD), 16 (Project Overview). Every path is absolute and points to the original OneDrive project.
- Root cause: written files exist but are not indexed (case b), and the remaining indexed paths are machine-specific (case c on a copied workspace). `DocumentWritingStage` overwrites the index with only the producers that ran in the latest run. `DocumentsViewModel` trusts that index for both generated status and file lookup. The old catalog buttons can only preview Fact Store generators 1 and 2; the AI documents and legacy documents 3,4,5,15,10,11,12,16 return null, leaving the viewer empty. Deliverable rows are plain text, with no selection command.
- Labels observed in the supplied outputs: `[CONFIRMED]`, `[Confirmed]`, `[Extracted]`, `[SKIPPED]`, `[Skipped]`. Other bracketed text includes code attributes such as `[Authorize]`; vocabulary is unchanged in this fix.
- Existing generated IDs differ: legacy outputs use `DOC-01`, `DOC-02`, `DOC-03`, `DOC-04`, `DOC-05`, `DOC-15`; recovery outputs use `D01`, `D03`, `D04`, `D05`. The existing recovery mapping maps the legacy numbers to `D02`, `D06`–`D10`.
- Progress code has a final `ApplyResultAsync` assignment to 100%, but the reported 88% indicates the run completion path is not consistently applying the terminal snapshot/result to the view model. Fix and verification are recorded below.

## Implementation and verification

- `DocumentWritingStage` now indexes written files discovered by mapped title, stores paths relative to the revision folder, and records skipped documents whenever a run writes any output. The Documents view also resolves old absolute index paths by local filename and recovers files missing from the index by title.
- Copied-project view-model regression: all 10 mapped documents resolve from the copied output, all 10 show Generated, G01 is Generated from the database document and G02/G03 show Skipped, and clicking D07 selects catalog document 3 and opens a preview. Preview text maps the legacy visible identifier to its recovery ID; no files are renamed or modified.
- Writer formatting maps legacy document IDs through the existing recovery mapping in DOCX, PDF and Markdown output. Source/Revision data stays available from the existing Fact Store preview when present; file-only fallback supplies a content preview and Open file/Open folder actions.
- Release build: 0 warnings, 0 errors. Focused App verification: 31 passed, 1 failed (RealEngine entity count 8 vs expected 7); its progress assertion (`100%`) passed before that failure. Unit Recovery mapping/document-stage tests: 9 passed, 0 failed, 0 skipped.
- Real UI check on the disposable copy: Release app opened `NewTest-copy`; Documents screen displayed 11 Generated / 2 Skipped and clicking D07 opened its file preview. Screenshot-based check was against the binary before the final preview-ID remapping edit; that last edit is covered by the focused view-model test, not the UI rerun.
- Remaining observed confidence labels: `[CONFIRMED]`, `[Confirmed]`, `[Extracted]`, `[SKIPPED]`, `[Skipped]`.

