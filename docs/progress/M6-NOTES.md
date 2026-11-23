# M6-1a - Desktop shell, Inputs and Analysis plan

Milestone M6, task M6-1a. Built on master after the unreviewed `m6-ui-shell` worktree was
inspected, saved to `%TEMP%\m6-old.patch` (with copies of its untracked folders), removed, and its
branch deleted.

## Built

- **Shell (phase 1, commit `be881b1`)**: WPF-UI `FluentWindow` shell, MVVM with CommunityToolkit.Mvvm,
  Forest and Cream theme dictionary (`src/AppBrief.App/Themes/ForestCream.xaml`) with the agreed
  tokens (Forest #12372A sidebar, Green #1F6B4A, Sage #E4EDE0, Cream #FAF6EC, Paper #FFFDF8,
  Ink #1C2B24, Muted #5F6B62, Border #E3DCC8, Ochre #B7791F, warning text #8A5A00, 8 px control and
  14 px card radii, no shadows, no gradients). Sidebar lists Inputs, Analysis plan, and the disabled
  Live run ("Available after you start a run") and Documents ("Available after the first run; the
  document viewer arrives in the next milestone"). Minimum window 1280x720.
- **Composition root** (`Services/CompositionRoot.cs`): `IProductIdentity`, `IWorkspaceService`,
  `SqlConnectionTester`, folder picker, preferences store, inventory service, view models, window.
  Brand strings come only from `IProductIdentity`.
- **Inputs screen (phase 2, commit `a968f14`)**: project card (name, optional client label, workspace
  folder with folder picker and recently used workspaces, create/open/save through `IWorkspaceService`);
  source card (folder picker, recent folders, inventory scan off the UI thread with progress and
  Cancel, then projects, files, lines of code and target frameworks); database card (typed server plus
  recent servers, Windows/SQL auth, trust-certificate checkbox, real `SqlConnectionTester` test,
  database list after success, password-in-memory note); disabled supplied-documents card
  ("Supplied documents: parsing arrives in Phase 3"); validation card with findings and fixes.
- **Analysis plan screen**: summary of code-only / database-only / both, the planned stages with
  reasons when unavailable, validation carried over from Inputs, and a Run button enabled only when at
  least one input is valid that reports "Live run arrives in the next step. Nothing has started."

## Numbers

- Release build: 0 warnings, 0 errors.
- Fast tests (`Category!=Slow&Category!=Integration`): 205 before + 12 new = **217 passed, 0 failed**
  (Architecture 12, App 12, Golden 27, Unit 166). New project `tests/AppBrief.Tests.App`.
- Code counts on screen were exercised with `tests/fixtures/golden-webforms` (68 C# files) through a
  stubbed inventory in tests; a real scan is read-only.

## Proposed statuses

| Requirement | Proposed | Reason |
| --- | --- | --- |
| FR-UI-01 | Partial | Shell and two screens; Live run and Documents are disabled placeholders. |
| FR-INP-01 | Done | `CreateProject_WritesProjectFileWithoutCredentials` asserts name, label and workspace file. |
| FR-INP-02 | Done | Folder picker plus `RecentSourceFolders_DeduplicatesAndPersistsAcrossSessions`. |
| FR-INP-03 | Done | `Scan_ShowsProjectsFilesLinesAndFrameworks` asserts counts and target frameworks. |
| FR-INP-04 | Partial | Typed server and recent servers, no server discovery; no live server connection. |
| FR-INP-11 | Partial | Save is asserted; open is implemented but not asserted. |
| FR-INP-12 | Partial | Name, workspace, source folder, unreadable folder and SQL credential errors have tests and fixes; encoding and bad credentials untested. |
| FR-SET-02 / FR-SET-03 | Not started | No encrypted credential persistence; passwords are session memory only. |
| UI-01 | Partial | Empty/loading/error/success text on both screens; not verified visually. |
| UI-02 | Partial | Status strings carry a glyph and a word; asserted in tests; no screen-reader check. |
| UI-03 | Partial | 1280x720 minimum set; 100-200% scaling not verified. |
| UI-04 | Partial | Async scans and connection tests with progress and Cancel; responsiveness not measured. |
| UI-05 | Partial | Sidebar with reasons; `Shell_Navigation_DisabledStepsCarryReasons` asserts them. |
| UI-07 | Partial | AutomationProperties.Name on interactive controls and focus styles; keyboard walk-through not done. |

## Not verified

- Visual appearance, DPI scaling, keyboard-only operation and screen-reader output: not checked.
- Real SQL Server connection through the screen: not run (no server available here).
- Fonts: OFL files for Inter and Source Serif 4 are already bundled in `assets/fonts` and embedded as
  `Assets/Fonts` resources; glyph rendering not inspected.
- Application startup was attempted once; see the task report for the result.

## Manual check list for the product owner (10 lines)

1. Launch the app: Forest sidebar, Cream content area, Source Serif 4 headings.
2. Confirm Live run and Documents are dimmed, with the reason under the label and on hover.
3. Type a project name, browse a workspace folder, press Create project: a ✔ message appears.
4. Open `appbrief.json` in that workspace: it holds the project name and no password.
5. Browse to `tests/fixtures/golden-webforms`, press Scan folder: counts and target frameworks appear; Cancel works mid-scan.
6. Press Test connection with an empty server: the button stays disabled.
7. Switch to SQL Server authentication: user name and password enable, and an empty password adds a finding with a fix.
8. Open the Analysis plan screen: code stages show "✔ Will run", database stages show "— Skipped" with a reason.
9. Press Run analysis: the message says the live run arrives in the next step.
10. Tab through both screens and confirm a visible focus outline on every control.

## M6-1b: Design and usability pass (2026-11-23)

Commits `de99801` (design system, sidebar, copy) and `49ed371` (Inputs and Analysis plan redesign).

### Design system
- Control templates in `Themes/ForestCream.xaml`: `TextBoxInput` (36 px, Paper fill, hover/focus ring, hint
  text via the `controls:InputHint` attached property, error border), `PasswordInput`, `ComboBoxInput`
  (custom template with `ComboBoxItemInput`, no native grey), `CheckBoxInput` (drawn box and tick),
  `PrimaryButton` / `SecondaryButton` / `LinkButton` with hover, pressed, focus-visible and neutral-grey
  disabled states, `ChipReady` / `ChipOptional` / `ChipAttention` / `ChipError` status chips,
  `InlineMessage` (+ warning/error), `CardStyle` (padding 20, radius 14), `SidebarBadge`,
  `SlimProgress`, and the type scale (`PageTitleText` 28 serif, `CardTitleText` 18 serif,
  `LabelText` 13 semibold, `BodyText` 14, `HelperText` 12 muted, stat value/label).
- Icons: WPF-UI `ui:SymbolIcon` (Fluent symbol set) — no new package.
- Sidebar: numbered steps 1 to 4 with a step icon, a state icon (check / padlock / chevron), Sage fill
  for the current step, keyboard focus ring, and one short reason in the tooltip for locked steps.
- Copy rule test `CopyRulesTests.VisibleCopy_ContainsNoInternalPlanningLanguage` scans App XAML
  attribute values and C# string literals for milestone/phase/not built/next step/coming soon/TODO/
  "arrives in"/workspace jargon.

### Screens
- Inputs: compact project card (name and label on one row, results folder with Change and a suggested
  per-user Documents path, "Open existing project…" link, Create as the only primary while no project
  exists, then a "Saved automatically" chip), source and database cards side by side above 1100 px
  (`WidthToColumnsConverter`) and stacked below, sticky footer with the missing-input hint and
  "Continue to analysis plan".
- Source card: browsing or typing a folder starts the scan; Cancel only while scanning; Rescan is a link
  shown after a scan; one status line; four stat tiles (Projects, Files, Lines of code, Target
  frameworks); recents hidden until they exist.
- Database card: server box, Windows auth default, SQL fields only in SQL mode, trust-certificate
  checkbox with helper, Test connection with an inline success or error message, database list only
  after success, session-only password note.
- Analysis plan: summary tiles, checklist with chips and reasons, findings, and a primary Run button
  that reports "Running an analysis is not available in this version yet."

### Numbers
- Release build 0 warnings. Fast tests: 217 + 6 new = **223 passed, 0 failed**
  (Architecture 12, App 18, Golden 27, Unit 166).
- Snapshots (`Category=Snapshot`, excluded from the fast filter): 8 PNGs in `artifacts/ui-snapshots/`
  (`inputs-empty`, `inputs-filled`, `inputs-connection-error`, `plan-one-input`, each at 100 and 150).

### Tests changed
- `InputsViewModelTests.Scan_ShowsProjectsFilesLinesAndFrameworks`: asserts the new stat properties
  instead of the removed combined status string.
- `InputsViewModelTests.Validation_MissingProjectAndResultsFolder_ReportsFixWithErrorMessage`: renamed
  and now looks for "results folder" instead of the removed "workspace folder" wording.
- `InputsViewModelTests.Plan_RunCommandExplainsThatRunningIsNotAvailableYet`: expects the new message.
- `InputsViewModelTests.Shell_Navigation_DisabledStepsCarryReasons`: expects the numbered steps, the short
  reasons and the 70-character limit.
- Added: `SourceFolderChange_StartsTheScanWithoutAScanButton`, `AutoSave_WritesChangesWithoutASaveButton`,
  `Continue_IsDisabledWithoutAValidInput_AndRaisesTheEventWithOne`, `RecentLists_AreHiddenUntilTheyHaveEntries`,
  `Shell_ContinuesToThePlanWhenTheInputsScreenAsks`, `CopyRulesTests`.

### Not verified
- Visual quality reviewed only from the headless renders above (no real window, no DPI scaling test,
  no keyboard walk-through, no screen reader), no real SQL Server connection.
- Auto-save writes on each change (atomic file replace) instead of a debounce timer, so a save is never
  lost; no password, user name or server credential is written to `appbrief.json` (asserted).

## M6-1c - Live run screen and debounced auto-save

### What was built
- `Run/PipelineRunHost.cs`: builds the real plan from the Inputs state (code only, database only or both) with the
  existing stages and runs it through `PipelineEngine` in the project workspace.
- `ViewModels/LiveRunViewModel.cs`: header chip (Preparing, Running, Paused, Cancelling, Cancelled, Completed,
  Completed with warnings, Failed), overall progress and ETA from measured throughput, stage rows with status
  label and glyph, counters, bounded log (5 000 lines) with stage/severity filters and Copy, ready-documents panel
  with an empty state, Pause/Resume/Cancel with the confirmation sentence, and one observable `RunState`
  (Idle, Scanning, Warning, Success, Failed, Cancelled) as the only hook for a future status companion.
- `Views/LiveRunView.xaml`: new screen using the existing ForestCream styles only; no existing screen was restyled.
- Engine events are queued and applied on the dispatcher at most every 250 ms (about 4 updates per second).
- Auto-save coalesces keystrokes into one write about 500 ms later (TimeProvider driven) and is flushed on
  Continue (navigation), project switch and app close; the atomic replace is unchanged.

### What the engine does not expose yet
- `IRunProgressReporter` only carries `RunProgressSnapshot` per stage (no counters, artifacts or log events), so the
  App derives counters from `RunExecutionResult.UnitResults` and stage states from step results. Work units are per
  project, so the files counter shows a dash instead of inventing a number.
- No artifact events: the ready-documents panel is always empty (FR-PRG-05 partial).
- Resume after cancel needs the engine run-state store, which is not attached, so the header shows Cancelled and the
  screen offers Back to inputs rather than a Resume button that would fail (FR-PRG-06 partial).

### Numbers
- Release build 0 warnings. Fast tests: 223 + 17 = **240 passed, 0 failed**
  (Architecture 12, App 35, Golden 27, Unit 166).
- Snapshots: `artifacts/ui-snapshots/live-run-{running,paused,completed-with-warnings,failed}-{100,150}.png`.
- Real-engine run on `tests/fixtures/golden-webforms`: both stages Done, 6 entities, 20 items need review, header
  "Completed with warnings" (coverage is never claimed complete without documents).

### Not verified
- Visual quality only from the headless renders; no real window check, no DPI scaling, no keyboard or screen reader
  walk-through, no real SQL Server run through the UI, no process kill test.
- UI-thread latency was not measured; only the event-to-update ratio is asserted.
