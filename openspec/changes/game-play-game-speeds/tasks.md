## 1. Calendar rate and exact steps

- [ ] 1.1 Add a sub-second remainder (tenths of a game second) to `GameCalendar` and make `AdvanceSeconds` exact: add `rate × step × 10` tenths per step, roll whole seconds into `GameSeconds`, keep the 21:00 / 08:00 boundary split exact in tenths, and clear the remainder when the morning lands on 08:00:00; unit-test a 1.5 s day step, a boundary-crossing step and 10 000 steps from 08:00 ending at 12:10:00.
- [ ] 1.2 Set `GameClockSettings.DayRate` to 15 and update its doc comment; check `VisitorSystem.Step`, `MechanicPresenter` and every other `DayRate` user still derive correctly.
- [ ] 1.3 Add the remainder to `CalendarSnapshot` (optional, default 0) in `SaveSnapshot.cs` and save/restore it in `GameSession.Saving.cs`, following the existing format-version convention; test a save-mid-second round trip and loading an older save.

## 2. Speeds

- [ ] 2.1 Change `GameSpeed` to `Paused, Play, Fast, Faster, Fastest` and `GameSpeedControl.DefaultFactors` to `{ 0, 1, 4, 8, 20 }` (five factors, tunable); update `GameSession`, `SimulationRunner` (hitch-cap comment) and the dev sandboxes under `Tools/Dev/`.
- [ ] 2.2 Switch `VisitorSimulationProfiler` and other profiler scenarios from `Hyper` to `Fastest`.
- [ ] 2.3 Update tests that reference the old speeds or the 60× rate (clock times after N real seconds, speed scenarios) to the new values.

## 3. HUD and shortcuts

- [ ] 3.1 Add the fifth button to the speed control group (UXML/USS and `SpeedControlsController.Order`, labels, icons), keeping ≥ 44×44 reference pixels and `space-2` spacing and theme tokens.
- [ ] 3.2 Show each running speed's factor (`factor × DayRate` + `×`) as visible text on its button; set accessible labels to name plus factor; Pause shows only its icon.
- [ ] 3.3 Map keys 1–4 (and the numpad) to Play, Fast, Faster and Fastest in `SpeedShortcuts`, still ignored while a text field has focus; Space keeps toggling Pause and the last running speed.
- [ ] 3.4 Check the HUD fit at 1280×720, 1440×1080 (largest UI scale), 2560×1080 and 3840×2160 in Day and Night; move the factor text under the icon if the group doesn't fit.

## 4. Verification

- [ ] 4.1 Determinism test: the same resort with visitors runs 10 game hours at Play and at Fastest and ends with identical game time, balance, visitor positions and states, lift carrier positions and per-visitor run counts.
- [ ] 4.2 Run the 500-visitor profiler at Fastest on the reference machine and confirm the `docs/engine.md` §10 budget with no skipped steps; record the result, and raise the open question in the change if it fails.
- [ ] 4.3 Manually play a day at each speed with mouse and with touch (or touch simulation): the clock rates, night fast-forward, factor labels and selection marking match the specs.

## 5. Docs

- [ ] 5.1 Update `docs/seasons.md` §2 (speed table, day lengths, two-clocks examples, controls and shortcuts) and `docs/simulator.md` (time bases: 1.5 game seconds per step by day).
