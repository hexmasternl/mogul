# Proposal

> GitHub issue: [#133 [Game] - HUD updates: live visitor and snow figures, Home button with confirmation, compass button for the navigation panel](https://github.com/hexmasternl/mogul/issues/133)

## Why

Two HUD figures look frozen during play. The visitors pill always shows `0` / `0`: `SessionResortStatusSource` takes the balance and weather from the running game but still takes the visitor counts from `PlaceholderResortStatusSource`. The Top and Valley snow depths are read live, but they only ever change by fresh snow once per game hour (settling and melting are "not in this version" in `weather-service`), so on dry days they never move. Both break `game-hud` "HUD values stay current".

The HUD also carries more always-visible controls than it needs. The Main menu button in the bottom-left corner leaves (and saves) on a single tap with no confirmation, and the camera navigation strip on the right is open by default although most players pan, zoom and rotate with gestures or the mouse.

## What Changes

- **Visitors pill is live.** Resort = visitors present (including guests in their accommodation), Slopes = visitors skiing, queueing for or riding a lift, both read from the running `GameSession` on every HUD poll.
- **Snow depths follow the weather.** The Top and Valley depths gain simple, tunable **settling** (slow compaction on dry hours) and **melting** (above 0 °C at that height), stepped every game hour as fresh snow is now. The HUD, the weather panel and the snow depth overlay keep reading the same `SnowDepths`.
- **Home button.** A round 44 × 44 button with a home icon sits in the top-left corner, directly left of the money pill. It opens a confirmation dialog ("Return to the main menu?" / "Your resort will be saved.", **Cancel** / **Main menu**). The game is paused while the dialog is open; Cancel, Esc or a tap outside restore the previous speed; Main menu runs today's save-then-leave flow.
- **BREAKING (UI):** the bottom-left Main menu button is removed.
- **Compass button for the navigation panel.** The camera controls start collapsed. A round compass button at the right edge (always visible, points to map north) shows and hides the panel. Reset-to-north moves to a **Turn to north** button inside the open panel.
- Specs: `game-hud` (placement, Home button, confirmation, live visitor and snow scenarios), `camera-navigation` (collapsed by default, compass toggle, reset-to-north control), `weather-service` (settling and melting).

## Assumptions & open questions

- **Assumption:** the round compass button only shows and hides the panel; reset-to-north becomes a "Turn to north" button inside the open panel (the reporter's suggestion). **Open:** is one extra tap to reset north acceptable on touch?
- **Assumption:** the panel always starts collapsed when a game is entered; its state is not saved. **Open:** should it be remembered between sessions?
- **Assumption:** "snow depths follow the snow cover" means the Top/Valley depths get settling and melting here, with rates in the balance parameters, rather than in a separate weather change. **Open:** split this out if the team prefers; the visitors fix stands on its own.
- **Assumption:** the visible snow cover on the ground and buildings does not melt yet; only the two depth figures (and what reads them: weather panel, snow depth overlay) change.
- **Assumption:** the game pauses while the Home dialog is open and returns to the speed it had on Cancel, or when the player chooses Stay after a failed save.
- **Open:** the open `game-play-snowmaking` change assumes "nothing melts yet"; its made-snow base will need to follow the melt rule when both land.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `game-hud`: the money pill moves right of a new Home button; Home opens a pausing confirmation dialog; the visitors and snow figures get scenarios that pin them to the simulation.
- `camera-navigation`: the on-screen controls start collapsed behind an always-visible compass toggle; reset-to-north moves into the open panel.
- `weather-service`: the Top and Valley snow depths settle and melt as well as grow.

## Impact

- Code: `UI/Hud/SessionResortStatusSource.cs`, `HudSession.cs`, `HudController.cs`, a new `HomeButton`/confirmation wiring in `UI/Game/GameSceneController.Saving.cs`; `UI/Game/GameHud.uxml`/`.uss` (Home button in `hud-top-left-row`, `main-menu` removed); `UI/Game/CameraControls.uxml`/`.uss` and `CameraControlsPanel.cs`; `Simulation/Weather/SnowDepths.cs`, `Simulation/Session/GameSession.Weather.cs`, balance parameters; a visitor slope count on the visitor registry.
- Panels that keep clear of `main-menu` (`DetailsPanel`, `BankPanel`, `FinancePanel`, `GuestReviewsPanel`, `MilestonesPanel`, `ResearchPanel`, `ResortValuePanel`, `StatisticsPanel`, `VisitorFeedPanel`, `WeatherPanel`) drop that reference.
- Tests: HUD layout, visitors/weather pill, camera controls, save-on-leave, snow depth tests.
- No save-format change: the depths are already saved; the panel state is not saved.
