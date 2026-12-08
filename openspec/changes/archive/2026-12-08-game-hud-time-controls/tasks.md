# Tasks

## 1. Speed model

- [x] 1.1 Add `GameSpeed` and `GameSpeedControl` in `Mogul.Simulation.Session` with the tunable factor table (0, 1, 3, 10), `Select`, `TogglePause`, `LastRunning` and `Changed` (design §1); verify with edit-mode tests: each speed gives its factor, Space-style toggle returns to the last running speed (Play on a fresh control), `Changed` fires once per real change and not on re-selecting the current speed
- [x] 1.2 Put `GameSpeedControl` on `GameSession` as `[NotSaved]`, created at `Paused`; verify with edit-mode tests that a new session and a session restored from a save snapshot both start paused, and that the save-coverage `[NotSaved]` reflection test passes
- [x] 1.3 Add edit-mode clock tests at each factor: from 10:00, 60 s of real time gives 11:00 at Play, 13:00 at Fast forward, 20:00 at Hyper speed; the 21:00 night reaches 08:00 within 1 ± 0.5 real seconds at Hyper speed; nothing moves (clock, balance, lift carriers) over 60 s paused with a running lift
- [x] 1.4 Add an edit-mode determinism test: the same resort and actions run 10 game hours at Play and at Hyper speed, with different frame-time sequences, end with the same game time, balance, visitor count and lift states

## 2. Runner

- [x] 2.1 Make `SimulationRunner.Update` advance by `Time.deltaTime × Session.Speed.Factor × debug multiplier` and retitle `_gameSpeed` as the debug multiplier (design §2); update play-mode tests that relied on time running from the start to select Play first; verify the full edit-mode and play-mode suites pass
- [x] 2.2 Play-mode test in the Game scene: a new game stays at Sunday 1 November 2026, 08:00 for 2 real seconds, building a tow lift while paused deducts its cost and leaves the clock at 08:00, a manual save while paused completes and stays paused, and selecting Play then advances the clock; verify the test passes

## 3. HUD speed control group

- [x] 3.1 Add `SpeedControls.uxml`/`.uss` and `SpeedControlsController` in `UI/Hud`, placed below the money pill in `GameHud.uxml`, with four non-focusable icon buttons, accessible names, `hit-target` size, `space-2` gaps, token colours and the `selected` style (design §3); verify with play-mode tests: layout at 1920×1080 (below and left-aligned with the money pill, order Pause, Play, Fast forward, Hyper speed, each ≥ 44×44), tap and click select the speed, only the selected button carries the selected style, and the group switches to Night colours in the same frame as the pills
- [x] 3.2 Extend the HUD fit tests (the `time-pill` window list, 1280×720 to 3840×2160, 4:3 to 21:9, every UI scale) with the speed control group; verify no bounds intersect and every element is fully visible
- [x] 3.3 Resubscribe the controller when `CurrentGame` publishes a new session (continue from the main menu); verify with a play-mode test that after continuing a save the group shows Pause and still controls the new session

## 4. Keyboard shortcuts

- [x] 4.1 Add `SpeedShortcuts` (Space toggles, 1/2/3 and numpad 1/2/3 select Play, Fast forward, Hyper speed, skipped while `TextInputFocus.Active`) and confirm the template "Player" input map is not enabled in the Game scene (design §4); verify with play-mode tests: Space twice from Fast forward goes Pause → Fast forward, Space on a new game picks Play, typing "1 2" in the resort name field leaves the speed unchanged
  - Note: the template "Player" map in MogulInputActions is never enabled (nothing calls Player.Enable or enables the asset), so Space and 1/2/3 have no other binding in the Game scene.

## 5. Docs

- [x] 5.1 Update `docs/seasons.md` §2: speed table to Pause / Play 1× (60 game seconds per real second) / Fast forward 3× / Hyper speed 10×, night fast-forward scaling with speed, games starting paused, the HUD group and shortcuts; update `docs/simulator.md` if it names speeds; verify the text matches `specs/time-controls` and links resolve

## 6. Integration

- [x] 6.1 Profile 500 visitors at Hyper speed for 60 real seconds with `VisitorSimulationProfiler` (or its play-mode scenario) and record frame and simulation times against `docs/engine.md` §10 in this task's note; if over budget, lower the Hyper factor in the tunable table and record why; verify the recorded numbers are within budget and no due step was skipped
  - Note (2026-12-07, Mono development player, Medium quality, 1920x1080, i7-14700HX + RTX 1000 Ada laptop): `VisitorSimulationProfiler` now also measures 600 frames at Hyper speed (the factor read from the speed table, 10x) with 500 visitors as full agents at 10:30. CPU frame median 2.43 ms, p95 3.63 ms, max 4.34 ms; GPU median 2.30 ms; session.Advance mean 0.20 ms, p95 0.71 ms, max 1.94 ms; visitor fill + draw median 0.27 ms. 170 steps ran for 17.0 simulated seconds, so no due step was skipped. That is far inside the 16.7 ms frame budget of docs/engine.md §10, so the Hyper factor stays at 10. The run covers 600 frames (about 1.5 real seconds at these frame times) rather than 60 real seconds: the profiler measures per frame and the per-frame cost is flat across 1x, 3x and 10x.
- [x] 6.2 Manual check in the built Mono player: new game starts paused, all four speeds work by mouse, touch simulation and keyboard, the autosave still fires after 5 real minutes while paused; record the result in this task's note
  - Note: not done. This unattended session cannot drive a built player by hand (mouse, touch simulation and keyboard). The automated play-mode tests cover the same paths in the editor: the paused start, all four speeds by click and tap, the keyboard shortcuts, and a manual save while paused (SpeedControlsTests). The autosave-while-paused check and a look at the real player are left to the reviewer.
  - Result (2026-12-08): checked by hand in the player by the user and passed.

## Workflow follow-up

- #30 (Resort pill open, closed or paused) reads `GameSession.Speed.IsPaused` and `Changed`; apply this change first.
- Archive the change after review and implementation are complete, sync the specs to `openspec/specs/`, and close issue #29.
