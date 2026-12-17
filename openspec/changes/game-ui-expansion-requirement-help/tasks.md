# Tasks

## 1. Requirement texts

- [x] 1.1 Add `AreaRequirement.Goal` and `AreaRequirement.Hint` for every `RequirementKind` and lift family, using the building catalogue name and research item name, with correct singular/plural (design §1). Verify with edit-mode tests for every scenario of area-unlocks "Requirement goal sentence" and "Requirement hint".
- [x] 1.2 Add `RequirementProgress.Missing` (null when met) per kind (design §1). Verify with edit-mode tests for area-unlocks "Missing amount phrase" (1 more slope, reputation +9, met → none) and plural cases.

## 2. Expansion panel rows

- [x] 2.1 Rework `ExpansionPanel.Row` into a pickable row with the goal sentence, value, icon, bar, a context line and a hidden hint block; update `ExpansionPanel.uss` so the header is at least 44 px high and met/unmet still differ by icon, not colour alone (design §2). Verify the project compiles and the existing Expansion panel play-mode tests pass with the new goal text.
- [x] 2.2 Add single-row expansion: toggle on `ClickEvent` / `NavigationSubmitEvent`, collapse others, reset on `Open()`, keep the expanded index across refreshes (design §2). Verify with play-mode tests for "Expandable requirement help" (expand, collapse, one at a time, no hover).
- [x] 2.3 Show "Today: N" on the daily skiers row and "Trend: rising/steady/falling" on the reputation row, refreshing the today line at most once per second while open (design §2, §5). Verify with play-mode tests for "Live context in rows".
- [x] 2.4 Replace "Meet every requirement first" with "Still needed: …" from the missing phrases (design §4). Verify with a play-mode test for expansion-panel "Missing requirements named" and that "Missing money" still passes.

## 3. Action buttons

- [x] 3.1 Add Open Build menu / Open Statistics buttons (at least 44×44) in the hint block, none for research, raising `OpenBuildMenuRequested` / `OpenStatisticsRequested` (design §3). Verify with an edit-mode or play-mode test that each kind shows the right button or none.
- [x] 3.2 Wire the events in `GameSceneController`: close the Expansion panel and open the Build menu (choosing the matching category where `Choose` accepts it) or the Statistics panel on the matching tab (design §3). Verify with play-mode tests for "Requirement action button" (slopes → Build menu, reputation → Statistics).

## 4. Integration

- [x] 4.1 Play-mode layout test for "Panel fits with expanded rows": at 1280×720 and the largest UI scale, expanding the last row keeps the panel on screen and Buy land reachable by scrolling; touch drag on the body still scrolls without expanding a row.
- [x] 4.2 Update `docs/game-plan.md` §11 (area unlocks bullet) with one line saying the Land panel explains each requirement and links to where to act. Verify the doc renders and mentions the Land panel.
