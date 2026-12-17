# Design

## Context

- The HUD (`UI/Hud/HudController`) polls an `IResortStatusSource` every 0.25 s of real time. In the Game scene that is `SessionResortStatusSource`, which overlays the game's balance and weather on `PlaceholderResortStatusSource.Current`. The placeholder's visitor counts are fixed at `0, 0`, and nothing replaces them.
- The simulation already counts visitors present: `GameSession.SampleStatistics` calls `Visitors.Registry.CountPresent()` once per game minute. There is no count of visitors on the slopes yet, although the agents' states (skiing, queueing, riding) exist in the visitor system.
- `GameSession.StepWeather` adds each crossed game hour's fresh snow to `SnowDepths` (Top and Valley). Nothing ever lowers the depths.
- The Main menu button `main-menu` lives in the bottom bar of `GameHud.uxml`; `GameSceneController.ReturnToMainMenu` saves and then leaves, showing "Saving…" on the button and `MessagePanel` on a failed save. Ten panels use `Top("main-menu")` to keep their bottom edge clear of it.
- `CameraControls.uxml` is a strip with the compass (reset to north), the body (zoom, rotate, tilt) and a collapse chevron. Collapsed, the compass and chevron stay.

## Goals / Non-Goals

**Goals:** live Resort/Slopes and Top/Valley figures; a confirmed, pausing way back to the main menu from the top-left; a quieter right edge with one compass button; all touch-ready; no HUD overlap at any supported window shape.

**Non-Goals:** melting the visible snow cover; rain on snow; saving the panel state; new statistics; other HUD reorganisation.

## Decisions

1. **Visitor counts come from the session.** `SessionResortStatusSource.Current` adds `.WithVisitors(inResort, onSlopes)` (new `ResortStatus` helper) from two allocation-free session read-outs: `VisitorsInResort` = `Visitors.Registry.CountPresent()` and `VisitorsOnSlopes` = a new registry count of agents whose state is skiing, queueing for a lift, or riding a lift (including lesson groups on the snow). Counting on the HUD poll (4 × per real second) is cheap enough for the visitor counts we run; if profiling shows otherwise, keep running totals in the registry updated on state changes. The placeholder stays the source only when there is no game.
2. **Settling and melting in `SnowDepths`.** `AddHour(top, valley)` becomes `StepHour(top, valley, rates)`: per height, `depth += max(0, snow)`; then, if the air at that height is above 0 °C, `depth -= MeltCmPerDegreeHour × airC`; else if no snow fell this hour, `depth -= SettleFractionPerHour × depth`; clamped at 0. Starting rates: `MeltCmPerDegreeHour = 0.15` (≈ 3.6 cm per °C per day) and `SettleFractionPerHour = 0.0005` (≈ 1.2 % a day), held in the balance parameters so they can be tuned. Deterministic, hourly, also through the night fast-forward; a paused game crosses no hour. No new saved state: the depths are already saved.
   - Alternative rejected: a separate fresh-snow layer with its own settling. More realistic, but needs saved state and a save-format change for little visible gain.
3. **Home button in the top-left row.** A round `mogul-button hud-round-button` named `home` is the first child of `hud-top-left-row`, before `money-pill`, with a home icon from `HudIcons.uss`, `space-6` inset and the HUD gap. It counts as pickable for the camera (`hud-pill` class or equivalent). The speed controls under the money pill keep aligning to the money pill.
4. **Confirmation reuses `MessagePanel`.** `GameSceneController` handles `home.clicked`: remember `GameSpeedControl.Current`, select Paused, and show `MessagePanel` with title "Return to the main menu?", text "Your resort will be saved.", primary **Main menu** → today's `ReturnToMainMenu`, secondary **Cancel** → restore the remembered speed. `MessagePanel` already maps Esc to the secondary answer; a tap on its scrim also answers secondary (add this if the scrim does not yet). While saving, the dialog's buttons are disabled and the primary shows "Saving…" (replaces the bottom-button text swap). After a failed save, **Stay** restores the remembered speed. A second Home tap while the dialog is open does nothing.
5. **Remove `main-menu`.** The element and `.game-hud__main-menu` go; `GameSceneController.Saving.MainMenuButton` is replaced by the Home button; the ten panels drop `Top("main-menu")` from their bottom-edge minimum.
6. **Compass toggle.** `CameraControls.uxml` gets a round toggle button `camera-toggle` (compass icon, always visible, at the right edge inside the safe area); the strip becomes the panel it opens, holding a `camera-north` "Turn to north" button plus zoom, rotate and tilt. The collapse chevron goes. `CameraControlsPanel.IsCollapsed` starts `true` each time the Game scene starts. The toggle's compass icon rotates with the heading (existing `Refresh`); `camera-north` calls `ResetHeading()`. Tooltips: "Show camera controls" / "Hide camera controls".
7. **Layout.** `HudLayoutTests` include the Home button and the compass toggle in the no-overlap and inside-safe-area checks across sizes, aspect ratios and UI scales; the notification pill's centre slot shrinks by the Home button's width plus a gap, and the existing wrap/compact logic handles narrow windows.

## Risks / Trade-offs

- **Balance:** melting lowers the Valley depth on warm days, which feeds the snow depth overlay and the snow-at-height used by slopes. Rates are deliberately mild and tunable; the snow-depth tests get new expected values.
- **Snowmaking interplay:** the open `game-play-snowmaking` change assumes nothing melts; whichever lands second aligns with the melt rule.
- **Reset north one tap further away:** accepted for a quieter screen; the rotation still shows on the compass button.
- **Slope count cost:** a full registry scan per poll; mitigated by Decision 1's fallback.
