# End-to-end failure investigation

## Step 0 — read-only reproduction evidence

- Owner project was copied from `C:\Users\abaid\OneDrive\Documents\Test` to `E:\Temp\appbrief-e2e\Test-copy-20261127`; the original project and source tree were not written.
- The copied project file identifies source root `E:\Projects\ITM_Tracker`. That directory exists.
- The original `logs` folder contains zero files, so the reported full run log could not be read. The supplied error message is retained as the failure evidence.
- The original `facts.db` contains database entities but zero `Project` entities, consistent with `SaveBatchAsync` rolling back the complete code inventory transaction. It has no `runs` or `run_steps` rows, so it does not retain the reported stage warning count.
- Read-only source inventory found 4 projects and these references: `ITM.Business -> ITM.Common, ITM.Data`; `ITM.Common -> none`; `ITM.Data -> ITM.Common`; `ITM.Web -> ITM.Business, ITM.Common, ITM.Data`.
- The missing ID `PROJECT_c76eaf3075a2898d73d8ccbd` deterministically maps to `ITM.Common`. That project exists under the scan root and parses successfully. `ITM.Business.csproj` is processed first in ordinal path order, before `ITM.Common.csproj`; the inventory stage currently persists the `References` relationship inline with the source fact, before the target entity exists. This is an insertion-order foreign-key failure, not an external, excluded, unsupported, or failed-to-parse project.
- The same source root also has 15 `.cs` files whose first relative path component is not a discovered project: 2 at the root (`Root`), 12 under `scratch`, and 1 under `brain`. The scanner inferred these owner names from folders, then attempted `Contains` relationships to project entities that were never discovered. This is a second foreign-key hazard.
- The original reported 88 warnings cannot be independently verified because no run log/run-state rows remain in the project copy.

## Reproduction and implementation status

- Step 1 reproduced both the unresolved-external and later-sorted-project failures with synthetic tests before the fix. After the fix, those tests plus a projectless-file regression report 3 tests, 0 failed, 0 skipped.
- Headless inventory on the real source root, writing only to the disposable project copy, completed: 4 project facts, 270 file facts, 87 excluded items, 15 unresolved project-ownership warnings, 0 failed coverage items and 87 skipped coverage entries for exclusions. The Fact Store contains 8 `References` relationships total (6 project references and 2 package references). All 3 internal project references from `ITM.Business`, the `ITM.Data` reference to `ITM.Common`, and all 3 `ITM.Web` references were resolved and persisted. No project-reference warnings.
- Other relationship writers reviewed: C# `Contains` and base/interface relationships are endpoint-safe by insertion order/placeholders; WebForms page inheritance uses an existing type map or a placeholder fact, page/control facts precede their edges, and parsed parent controls precede children; database module references check `GetFactByIdAsync`; subject-area edges are written after the area facts and use the table/area inventory. No additional same-risk change was supported by evidence. SharePoint and WebServices stages currently emit no relationships.
- Step 1 status: implemented and committed in `rec: step 30 - unresolved references no longer abort code inventory`.
- Step 2 deterministic document flow on the disposable copy: pending.
- Steps 3–6: pending.
