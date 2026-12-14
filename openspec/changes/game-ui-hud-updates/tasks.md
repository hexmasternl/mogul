# Tasks

## 1. Live visitor counts

- [x] 1.1 Add an allocation-free count of visitors on the slopes (skiing, queueing for or riding a lift, lesson groups on the snow included) to the visitor registry, next to `CountPresent()`, and expose `VisitorsInResort` / `VisitorsOnSlopes` read-outs on `GameSession` (design §1). Add an edit-mode test that puts agents in each state and checks both counts.
- [x] 1.2 Add `ResortStatus.WithVisitors(inResort, onSlopes)` and use it in `SessionResortStatusSource.Current` so a running game's visitor figures come from the session, not the placeholder; update the class summaries of `SessionResortStatusSource` and `HudSession` (design §1). Verify the project compiles.
- [x] 1.3 Play-mode test: with a running game whose visitors arrive and start skiing, the visitors pill's Resort and Slopes texts match the session counts within 0.5 s of real time at Play and at Fastest, and Slopes reaches `0` during the night fast-forward (spec game-hud "Visitors pill shows resort and slope counts").

## 2. Snow depths settle and melt

- [x] 2.1 Add `MeltCmPerDegreeHour` (0.15) and `SettleFractionPerHour` (0.0005) to the balance parameters and their catalogue (design §2).
- [ ] 2.2 Replace `SnowDepths.AddHour` with an hourly step that adds fresh snow, then melts above 0 °C or settles on dry cold hours, clamped at 0; call it from `GameSession.StepWeather` with the Top and Village samples and the balance rates; update the summaries of `SnowDepths` and `GameSession.Weather` (design §2, spec weather-service "Snow depths at Top and Valley", "Snow depths settle and melt").
- [ ] 2.3 Edit-mode tests for every scenario of "Snow depths at Top and Valley" and "Snow depths settle and melt" (snowfall, rain at +2 °C, warm valley hour 64 → 63.4 cm, 24 dry cold hours, clamp at 0, paused game); update existing snow-depth, overlay and save round-trip tests whose expected depths change.
- [ ] 2.4 Play-mode test: a melt or snowfall hour changes the weather pill's Top/Valley text within 0.5 s, and the weather panel shows the same value (spec game-hud "HUD values stay current").

## 3. Home button and confirmation

- [ ] 3.1 Add a round `home` button with a home icon as the first child of `hud-top-left-row` in `GameHud.uxml`, before `money-pill`, with its USS (round, at least 44 × 44, HUD gap, pickable so the camera ignores presses) and a home icon in `HudIcons.uss`; tooltip "Main menu" (design §3). Verify the speed controls still align under the money pill.
- [ ] 3.2 In `GameSceneController`, wire `home.clicked`: remember the current speed, pause, and open `MessagePanel` with "Return to the main menu?" / "Your resort will be saved.", primary Main menu → the existing save-then-leave flow, secondary Cancel → restore the remembered speed; ignore Home while the dialog is open; restore the speed when the player chooses Stay after a failed save; show "Saving…" with the dialog buttons disabled while saving (design §4).
- [ ] 3.3 Make a tap on `MessagePanel`'s scrim answer the secondary button when there is one (design §4); check that Esc already does. Verify the other uses of `MessagePanel` still behave (one-answer messages keep closing as before).
- [ ] 3.4 Remove the `main-menu` button and `.game-hud__main-menu`; replace `GameSceneController.Saving.MainMenuButton` with the Home button; drop `Top("main-menu")` from `DetailsPanel`, `BankPanel`, `FinancePanel`, `GuestReviewsPanel`, `MilestonesPanel`, `ResearchPanel`, `ResortValuePanel`, `StatisticsPanel`, `VisitorFeedPanel` and `WeatherPanel` (design §5). Verify a grep for `main-menu` under `game/Assets/Mogul/UI` finds no in-game references.
- [ ] 3.5 Play-mode tests for every scenario of "Home button asks before leaving" and "Answering the leave dialog" (confirm, cancel at Fast, Esc, scrim tap, clock paused, failed save then Stay, hover opens nothing); update the save-on-leave tests to go through the Home dialog.

## 4. Compass button for the navigation panel

- [ ] 4.1 Restructure `CameraControls.uxml`/`.uss`: an always-visible round `camera-toggle` compass button at the right edge inside the safe area, and the panel with `camera-north` ("Turn to north"), zoom, rotate and tilt; remove the collapse chevron (design §6).
- [ ] 4.2 Update `CameraControlsPanel`: the toggle shows/hides the panel (tooltips "Show camera controls" / "Hide camera controls"), the panel starts hidden on every game entry, the toggle's compass icon follows the heading, `camera-north` calls `ResetHeading()`; update the class summary and `DetailsPanel`'s use of `camera-controls-strip` (design §6).
- [ ] 4.3 Play-mode tests for the "On-screen camera controls", "Compass button toggles the camera controls" and "Compass shows north and resets the heading" scenarios (collapsed on entry, toggle open/close with the button always visible, buttons work by tap, held repeat, compass follows heading while hidden, Turn to north within one second).

## 5. Layout and docs

- [ ] 5.1 Extend `HudLayoutTests` with the Home button and the compass button: inside the safe area, at least 44 × 44, no overlap with any HUD element, at every window size, aspect ratio and UI scale; check the notification pill still fits between the money pill and the Resort pill (spec game-hud "HUD placement", "HUD fits every supported window shape"; spec camera-navigation "Compass button toggles the camera controls").
- [ ] 5.2 Update docs that describe the bottom-left Main menu button, the camera control strip or "snow depths only grow" (grep `docs/` for them) to the new behaviour.
