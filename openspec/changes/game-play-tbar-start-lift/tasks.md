# Tasks

## 1. Research tree data

- [x] 1.1 In `Content/Resources/Research/research-tree.json`:
  - add `lift.tow.tbar` to `startSet` and remove the `research.lifts.tbar` node
  - give `research.lifts.triple-chair` no prerequisites, `costMonths` 1 and `costPoints` 60
  - make `research.lifts.gondola` and `research.lifts.cable-car` real nodes (drop `planned`) that unlock `lift.gondola.8`/`lift.gondola.10` and `lift.cablecar.80`/`100`/`150`, with `unlocksText` set (design §2, §3)

  Verify with the `ShippedResearchTreeTests` scenarios "Triple chairlift is the first research", "No T-bar node" and "Shipped tree passes the check".
- [x] 1.2 Add the gondola and cable car type ids to `ResearchItems.CatalogueIds()` (design §3). Verify with an edit-mode test for "Gondolas and cable cars are checked" (a test tree without `lift.gondola.10` is reported as not reachable), and check that the shipped tree still passes.

## 2. Catalogue constants and dev tools

- [ ] 2.1 Remove `ResearchCatalogue.TBarLiftId` and `TBarLift`, and add a `TripleChairLiftId` constant if tests need one. Remove the T-bar `DebugInvent` in `VisitorSimulationProfiler` (design §5). Verify that the project compiles with no references to `research.lifts.tbar` outside the save-compatibility tests (search the code).
- [ ] 2.2 Update the edit-mode and play-mode tests that invent the T-bar, or that use it as the first node, to use the T-bar without research or to use `research.lifts.triple-chair`. Tests that build gondolas or cable cars in a new game must invent their node or call `DebugInventAll`. Verify that both test suites pass.

## 3. Locks

- [ ] 3.1 Check that gondola and cable car types are locked through `Research.IsUnlocked` / `GameSession.IsLiftUnlocked`, and that the tow lift build tool hands the picker a session-backed `ILiftUnlocks` and re-applies it when a node is invented (design §3). Fix any gap. Verify with edit-mode tests for the `research-tree` scenarios "New game availability", "Gondola locked in a new game" and "Gondola unlocked by invention", and the `gondola-catalogue` and `cable-car-catalogue` "Research node unlocks the type" scenarios.
- [ ] 3.2 Verify the picker with play-mode tests for the `tow-lift-build-tool` scenarios "New game line-up", "Locked cable car", "Locked gondola" and "Gondola unlocked while the choice is open".

## 4. Saves

- [ ] 4.1 In `ResearchSystem.Restore`, drop invented, active, queued and points entries whose id is not a node of the catalogue (design §4). Verify with edit-mode tests for "Invented T-bar node in a save" (including the next save not listing it) and "Active T-bar node in a save".
- [ ] 4.2 In `GameSession.Saving`, call `Research.GrantBuilt(BuiltItemIds(snapshot))` on every load (design §4). Verify with edit-mode tests for "Save with a gondola built before gondolas were gated", "Old save with a detachable" and "Old save keeps locks for unbuilt types", and check that a save with no built gondola keeps `research.lifts.gondola` uninvented.

## 5. Research panel

- [ ] 5.1 Update the research panel, notification and lock tests that use the T-bar lift project (`ResearchPanelTests`, `ResearchPickerLockTests`, `NotificationActionTests`, `ResearchProjectsTests`, `ResearchEstimateTests`, `ResearchNotificationTests`) to use the Triple chairlift or Cable car 80, following the modified `research-locks`, `research-projects`, `research-panel` and `player-notifications` scenarios. Verify those tests pass.
- [ ] 5.2 Check the research tree view with the new Lifts branch: Triple chair is the root, the Gondola and Cable car nodes are no longer "Coming soon", and the node layout keeps every node to the right of its prerequisites. Update the play-mode tests (`ResearchTreePanelTests`, `ResearchPanelTests`) for the modified `research-tree-view` scenarios. Verify those tests pass, and check the panel in the editor in the day and night themes.

## 6. Docs

- [ ] 6.1 Update `docs/game-plan.md` and `docs/lifts.md` §2 (design §2):
  - game plan §6: "At the start, only the small drag lift…"
  - game plan §11: start set, Lifts chain, "the T-bar keeps 60 RP", "The first invention is the T-bar"
  - game plan §15: "one research item (for example the T-bar lift)"
  - the gondola and cable car nodes are no longer planned

  Verify that the docs name the Button lift, T-bar and Double chairlift as the start lifts and the Triple chairlift as the first lift research.

## Workflow follow-up

- Both this change and `game-ui-build-cards` modify `tow-lift-build-tool` "Start from the build menu". Whichever is archived second merges the two: the build-card wording, plus this change's "T-bar not invented" scenario, which expects an unlocked T-bar.
- Archive the change after review, close issue #98 and move it to Done on the board.
