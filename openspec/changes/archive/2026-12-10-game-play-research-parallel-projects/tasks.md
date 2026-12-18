# Tasks

Before starting, check `development` for other changes that bumped `SaveFormat.Current` or call `StartResearch`, `QueueResearch` or `ActiveId`; take the next free save format version and update those callers too.

## 1. Simulation: switched-on set and the even split

- [x] 1.1 Replace `ActiveId`, the queue and its commands in `ResearchSystem` with the switched-on set (`IsOn`, `SwitchedOn` in catalogue order, `SetOn`), change `ResearchNodeState` to `Locked, Off, On, Invented, ComingSoon` and `Status` to Idle when nothing is on (design §1). Verify with edit-mode tests for `research-projects` "Switched-on projects" (three on, new project starts off, locked refused), `research-tree` "Prerequisites gate switching on", "Node states" and "Planned nodes".
- [x] 1.2 Replace `AddPoints` with the day-change distribution (pool with unassigned points, even split in catalogue order, inventions per round, extra points re-split, rest unassigned) and call it from `OnDayEnded` on every day change, also when nothing was paid (design §2). Verify with edit-mode tests for "Even split", "Nothing switched on", "Unassigned points spread at the next day change", "Invent the Triple chairlift", "Extra points go to the others", "Return to a project", and `research-budget` "Pause by choice".
- [x] 1.3 Make `Invent` (debug) leave the switched-on set and keep `DebugInvent`/`DebugInventAll` working. Verify the existing tests that use them still pass.
- [x] 1.4 Raise one "New research available: <names>" Info notification with Open Research after each round of inventions that makes projects available; none from loading or `GrantBuilt` (design §3). Verify with edit-mode tests for "Quad chairlift becomes available" and "Nothing new".

## 2. Estimate

- [x] 2.1 Rewrite `EstimatedFinish` to simulate the even split day by day for switched-on projects, null for switched-off projects and at budget None; delete `EstimatedFinishIfStarted` (design §4). Verify with edit-mode tests for "Estimate at Medium", "No estimate at None", "Two projects share the points" and "Switched off has no date".

## 3. Saving

- [x] 3.1 Add `On` to `ResearchSnapshot`, write `Active`/`Queue` empty, bump `SaveFormat.Current` to the next free version, and in `Restore` rebuild the switched-on set from `On` or, for older saves, from `Active` plus available queued ids; drop removed ids; make `GrantBuilt` remove what it invents from the set (design §5). Verify with tests for "Round trip", "Saves with an active project and queue", "Old save with a T-bar", `research-tree` "Switched-on node invented by a built item", "Invented T-bar node in a save", "Active T-bar node in a save", and the `[NotSaved]` reflection test.

## 4. Session commands

- [x] 4.1 Replace `StartResearch`, `QueueResearch`, `RemoveQueued`, `MoveQueued` and `StopResearch` in `GameSession.Research.cs` with `SetResearchOn(id, on)` (works while paused, stamps notifications). Update every caller and test. Verify the solution compiles (`CompilePlayerScripts`) and edit-mode tests pass.

## 5. Research panel

- [x] 5.1 Delete `ResearchTreeView`, `ResearchTreeLayout`, `ResearchTreeCamera`, their UXML/USS parts and tests, and the panel's `Tree` property.
- [x] 5.2 Replace the card list with the available-project list in catalogue order: name, description, "Unlocks: …", progress bar and percentage, estimate text ("Switched off", "No estimate" or the date) and a pill switch with "On"/"Off" text, ≥ 44×44 reference pixels, focusable and toggled by Submit; remove the Start/Queue/Stop/Move/Remove actions and locked cards (design §6). Verify with edit-mode UI tests for `research-panel` "T-bar card in a new game", "Locked and planned projects are not listed", "Progress as a percentage", "Switch two projects on" and "Switch off by keyboard".
- [x] 5.3 Add the "No research selected: points are being saved" hint, the Idle status when nothing is on, and live updates when a project is switched or becomes available. Verify with edit-mode UI tests for "Nothing switched on", "Hint appears", "Hint goes", "Quad chairlift appears" and "Day change while open".
- [x] 5.4 Check the panel at 1280×720 at the largest UI scale and with keyboard only, in Day and Night themes. Verify with the "Small window" and "Keyboard only" scenarios.

## 6. Docs and wrap-up

- [x] 6.1 Rewrite `docs/game-plan.md` §11: no visible tree, the list of available projects with switches, the even split, carry-over to the other switched-on projects, the new-research notification; drop the tree-view and queue text.
- [x] 6.2 Run all edit-mode and play-mode tests and `openspec validate game-play-research-parallel-projects`.
