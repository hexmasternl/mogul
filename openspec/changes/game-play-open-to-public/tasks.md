# Tasks

## 1. Player-controlled opening in the simulation

- [x] 1.1 Add `VisitorSystem.OpenToPublic` (false for a new game) and `GameSession.SetOpenToPublic(bool)` with a `ResortOpenChanged` event, and gate `Generate` on the flag (design §1, §4). Verify with edit-mode tests on the fake world: a new game is closed; a closed resort with a tow lift, a slope loop and an apartment gets no groups through November and December; closing on 9 November keeps a group booked until 12 November, and it departs on the morning of 12 November.
- [x] 1.2 Replace the automatic opening: remove the readiness trigger and the first-Saturday fallback from `UpdateOpening` / `CheckOpening`, and record the season's opening (opening day, guarantee, announcement) on the first step where the flag is on and the season has no opening yet. Keep `IsReady` as a query (design §2, §5). Verify with edit-mode tests: opening on 3 November makes 3 November the opening day, and 15 November gives the early-season demand; reopening on 10 November after closing on 6 November keeps 3 November; a resort left open on 30 April is still open on 1 November and records its opening that day; the old automatic-opening tests in `ResortOpeningTests` are rewritten to open through `SetOpenToPublic`.
- [x] 1.3 Add `LastGeneratedDay` and allow at most one generation run per day: at 06:00 when open, otherwise a same-day run on opening before 20:00 (design §3). Verify with edit-mode tests: opening at 11:00 with a 6-bed apartment gives a group arriving between 11:00 and 20:00 and no day visitors; opening at 21:00 gives nothing until the next 06:00; closing at 12:00 and reopening at 13:00 gives no second run; two runs with the same commands give the same visitors.
- [x] 1.4 Base the first-week guarantee on `today − OpeningDay` and raise the opening notification only after the first opening of a season (design §4). Verify with edit-mode tests: a quiet first day gets one group; an apartment at four times its nightly value gets none, and a refusal is counted; day 8 adds nothing; days closed in the first week get no group and don't extend the week; reopening in the same season raises no second notification.
- [x] 1.5 Update `docs/seasons.md` §6 (the player opens the resort with the Open to public switch; no automatic opening) and `docs/visitors.md` (arrivals only while open, opening-day arrivals, guarantee, one run per day). Verify that the text matches `specs/resort-opening` and that the links resolve (no links left to the removed `game-play-resort-opening` spec).

## 2. Saving

- [x] 2.1 Save `OpenToPublic` and `LastGeneratedDay` in `VisitorsSnapshot`, bump `SaveFormat.Current` to the next free version, and migrate older saves as design §6 describes. Remove `_migrateOpening`. Verify with tests: a round trip (opened 3 November, saved 5 November, loads open with the guarantee until 9 November); a format-11 save with an open record loads open; one with a closed record, dated 20 November, loads closed; a format-10 save dated 10 December loads open, and one dated 10 November loads closed; the `[NotSaved]` reflection test passes.

## 3. Settings panel switch

- [ ] 3.1 Add the Open to public row to `ResortSettingsPanel` (label, switch-style `Toggle`, "Open" / "Closed" text, 44 px row) that calls `SetOpenToPublic` at once. Keep Apply / Cancel for the name only, and stop Enter on the switch from applying (design §8). Verify with edit-mode UI tests: the switch shows the current state when the panel opens; tapping it opens the resort without Apply; Cancel afterwards leaves it open; Space on the focused switch toggles it and leaves the name unchanged; it works while the simulation speed is 0; the row is at least 44×44 reference pixels.
- [ ] 3.2 Show the not-ready hint under the switch while the resort is open and `IsReady` is false. Refresh it when the panel opens and on network rebuilds. Verify with edit-mode UI tests: with a lift and an apartment but no slope, opening shows the hint; with a ski loop and an apartment no hint is shown; a closed resort shows no hint.

## 4. Resort pill status

- [ ] 4.1 Compute `ResortStatus` (Closed / Open / Paused, paused winning) in `ResortMenuController` from `OpenToPublic` and the simulation speed. Tint the pill icon with `resort-pill__icon--closed|open|paused` classes using the `invalid`, `valid` and `ember` tokens, and update on `ResortOpenChanged`, speed changes and the HUD refresh (design §7). Verify with edit-mode UI tests: a new game at normal speed is red; open and running is green; speed 0 is orange whether open or closed; turning the switch on turns the icon green before the panel closes. Check the tint contrast on the pill body in the day and night themes, and record the result in the task notes.
  - Note (contrast of the icon tint on the pill body, surface-200, WCAG non-text 3:1): day theme invalid 5.05, valid 4.12, ember 2.69; night theme invalid 5.46, valid 6.70, ember 6.18. The day-theme ember (paused) is below 3:1. The design names the ember token, so it is kept; the menu status line (" · Paused") and the selected Pause button in the speed group also show the paused state. A darker day ember token is a follow-up for the design system.
- [ ] 4.2 Add the status line at the top of the Resort menu ("Closed to public" / "Open to public", plus " · Paused"), not focusable and not an entry. Verify with edit-mode UI tests: open and paused reads "Open to public · Paused"; Settings is still the first entry; the HUD-fit test at 1440×1080 at the largest UI scale still passes.

## 5. Integration check

- [ ] 5.1 In a play-mode scenario, start a new game on 1 November 2026, build a tow lift, a slope loop and an apartment, run to 11:00 with the resort closed, then open it through the settings panel and run to the next evening. Verify: no guests before opening; the pill goes from red to green; the opening notification appears; guests arrive the same day and go skiing the next morning; closing and reopening the same afternoon adds no extra arrivals. Rewrite `ResortOpeningPlayTests` and `ResortOpeningScenarioTests` to this flow.

## Workflow follow-up

- Coordinate with #29 (time controls): it provides the paused state, and the two changes may both bump the save format.
- Coordinate with `game-play-first-season-demand`: whichever lands second removes the remaining `OpeningDay` / `OpeningEarliestDecemberDay` use.
- Archive or drop the leftover `openspec/changes/game-play-resort-opening/tasks.md` together with this change, because its behaviour is replaced here.
- Archive the change after review and implementation, and sync the specs to `openspec/specs/`.
