# Tasks

## 1. Nudge amount

- [ ] 1.1 Change `HudDebugPanel.Nudge` from `5_000` to `500_000` in `game/Assets/Mogul/UI/Game/HudDebugPanel.cs` and update its doc comment if needed (design D1). Verify: `tools/unity/compile.ps1` passes.

## 2. Tests

- [ ] 2.1 Update `Nudges_MoveTheBalance_AndAnIncreaseFlashes` in `game/Assets/Tests/PlayMode.Tests/HudDebugPanelTests.cs` to derive the expected balances from the starting balance and `HudDebugPanel.Nudge`, and add label assertions including the literal `+Tl 500,000` and `−Tl 500,000` (design D2). Covers *Labels*, *Subtract by click*, *Add by tap* and *Flash on increase only* (`hud-debug-panel`). Verify: `tools/unity/test.ps1` on `HudDebugPanelTests` passes.
- [ ] 2.2 Extend the panel layout test to open the debug panel at 1920×1080 and at a mobile-scale resolution, asserting both money buttons are at least 44×44 px, show their full labels and lie inside the panel; if the row overflows at mobile scale, let the money row wrap (design D3). Covers *Fits at mobile scale*. Verify: `HudDebugPanelTests` passes and the captured `hud-debug-panel` screenshot shows both labels in full.
- [ ] 2.3 Add a test for *Into overdraft*: from a balance below Tl 500,000, a minus click leaves a negative balance shown as negative by the money pill. Verify: `HudDebugPanelTests` passes.

## 3. Check

- [ ] 3.1 Confirm `ReleaseBuildContentTests` still passes (*Not in release builds*) and run the PlayMode suite once. Verify: all tests green.
