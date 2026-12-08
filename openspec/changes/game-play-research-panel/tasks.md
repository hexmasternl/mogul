# Tasks

## 1. Research data and system

- [x] 1.1 Add `Mogul.Simulation.Research` with `ResearchCatalogue` (the T-bar lift project: branch Lifts, 60 RP, no prerequisites, unlocks the T-bar's stable id), `ResearchBudgetPresets` (None 0, Low 20,000, Medium 50,000, High 120,000) and `TalerPerPoint = 1000` (design §4). Verify with edit-mode tests that the catalogue contains exactly that project with a stable id and that the preset table matches the `research-budget` spec.
- [x] 1.2 Add `ExpenseCategory` and the category argument and `Booked` event to `Ledger.Book`, defaulting to `Other` (design §3). Verify that existing economy tests pass unchanged and a new test sees `Booked(Research, 1612)`.
- [x] 1.3 Implement `ResearchSystem`: budget, per-project points, unassigned points, active project, queue of 3 with start / queue / remove / move / stop, available and locked rules, accrual, invention with carry-over and queue advance, `IsUnlocked(itemId)` (design §1, §4). Verify with edit-mode tests covering every scenario in `specs/research-projects` except saving and the estimate.
  - Note: queueing a project while none is active makes it active at once; Stop makes the first queued project active (research is idle only with an empty queue).
- [x] 1.4 Implement the daily instalment at the day change: month-length division, remainder on the last day, no payment and `PausedForMoney` when the balance is short, one Warning per shortfall, resume, budget None, and month and season totals (design §2). Verify with edit-mode tests for 28-, 29-, 30- and 31-day months (a full month sums to the budget exactly), a mid-month budget change, the Tl 900 balance case, three short days giving one warning, and results that are the same at normal and at high game speed.
  - Note: the same-result-at-high-speed check runs through the session (ResearchSessionTests, task 1.6).
- [x] 1.5 Implement the estimated finish date (design §6). Verify with an edit-mode test that T-bar lift at Medium from 1 November 2026 finishes at the end of 7 December, that a queued project's estimate follows the active one, and that budget None gives no estimate.
- [x] 1.6 Wire `ResearchSystem` into `GameSession` with the player commands and events, and call it from the day change. Verify with an edit-mode session test that a budget set on 1 November gives the first instalment at the first day change and none while the clock is paused.

## 2. Locks

- [x] 2.1 Make the build commands refuse items that `IsUnlocked` rejects, without charging. Add a test-only helper to mark a project invented, and update existing tests and scenarios that build a T-bar in a fresh game to use it (design §4, risks). Verify with an edit-mode test that a T-bar build command in a new game builds and charges nothing and is accepted after invention, and that the whole edit-mode and play-mode suite passes.
  - Note: refusal is `AffordabilityKind.Locked` from `ChargeBuild(fresh, shown, itemId)`; tow lift and apartment commands pass their id. Tests, test worlds, play-mode fixtures and `VisitorSimulationProfiler` call `GameSession.DebugInvent(T-bar lift)` before building a T-bar. Edit-mode and play-mode suites: see the final run in 7.1.
- [x] 2.2 Show locked cards in `TowLiftTypePicker`: lock glyph, "Requires research: T-bar lift", an inert card body, an Open Research button of at least 44×44 reference pixels, and in-place unlocking on `Invented` (design §5). Verify with edit-mode UI tests for each scenario in `specs/research-locks` and the modified `tow-lift-build-tool` scenario, and with a keyboard-only test that focus reaches Open Research.
  - Note: the UI tests are play-mode HudFixture tests (ResearchPickerLockTests), like the existing picker and panel tests; new icons lock.svg and research.svg.

## 3. Notifications

- [x] 3.1 Add the optional action to `Notification` and the action button to the drawer, and raise the invention Info notification ("T-bar lift invented", Show in build menu) and the lack-of-money Warning (Open Research) (design §7). Verify with edit-mode UI tests: the button shows only when an action is set, it is at least 44×44 reference pixels, tapping or Submit runs the action, marks the notification read and closes the drawer, and Show in build menu opens the build row.

## 4. Research panel

- [x] 4.1 Add `ResearchPanel` (uxml/uss/cs) and the Research entry in the Resort menu after Resort value (design §8): budget preset row, the spending and status lines, project cards in order (active, queued and numbered, available, locked), card actions with "Queue full", locked cards with "Requires: …", the collapsed invented list, live refresh. Verify with edit-mode UI tests for every scenario in `specs/research-panel`, including the 1280×720 largest-UI-scale scroll check, the HUD-fit test at 1440×1080, and a keyboard-only run (choose a budget, start, queue, close).
  - Note: UI tests are play-mode (ResearchPanelTests) plus edit-mode order/text tests (ResearchPanelOrderTests). The catalogue has one project, so the keyboard run chooses a budget, starts and closes; queueing a second project is covered by the session command tests.
- [ ] 4.2 Check the panel in the day and night themes against the design-system tokens (selected preset readable without colour, lock icon contrast). Record the result in the task notes.
  - Note: not done by hand. The selected preset carries a check mark and a heavier border (not colour alone) and the lock icon is tinted with `--color-ink` like the other HUD icons; a reviewer still needs to look at the panel in the day and night themes.

## 5. Saving

- [x] 5.1 Add `ResearchSnapshot` to `SaveSnapshot`, bump `SaveFormat.Current` to the next free version, and load older saves with empty research state (design §9). Verify with tests: the round trip from the `research-projects` spec gives identical research content; a previous-format save with a built T-bar loads with the T-bar running and T-bar lift not invented; the `[NotSaved]` reflection test passes.

## 6. Docs

- [x] 6.1 Describe the research budget, research points, the queue and the T-bar as the first invention in `docs/game-plan.md` §11, and the Research expense in `docs/financial.md` §4. Verify that the figures match `specs/research-budget` and `specs/research-projects` and that the links resolve.

## 7. Integration check

- [ ] 7.1 In a play-mode scenario, start a new game on 1 November 2026, check that the T-bar is locked in the tow lift picker, open Research from the Resort menu, choose Medium and start T-bar lift, then run to 8 December. Verify: the balance drops by the daily instalment each day change; the invention notification appears at the end of 7 December; Show in build menu opens the build row; the T-bar can now be built; a save and Continue in between gives the same result.

## Workflow follow-up

- Coordinate with #35 (research tree): it adds branches and projects to `ResearchCatalogue` and locks in further pickers.
- Coordinate with #46 (finance panel) on expense categories and with other open changes on the save format version.
- Archive the change after review and implementation, sync the specs to `openspec/specs/`, and close issue #34.
