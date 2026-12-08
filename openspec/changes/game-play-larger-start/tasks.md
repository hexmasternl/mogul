# Tasks

## 1. Start area uphill

- [x] 1.1 In `game/Assets/Mogul/Presentation/Camera/PlayAreaSettingsAsset.cs` (`ResetToPlaceholder`), set `foot` to x 1448–2648, z 150–1350 and `lower-slopes` to x 1248–2848, z 1350–1800. Verify it compiles (`CompilePlayerScripts` or the editor).
- [x] 1.2 In `game/Assets/Mogul/Content/Settings/PlayAreaSettings.asset`, change the two `y: 1050` points of `foot` and the two `y: 1050` points of `lower-slopes` to `1350`. Verify the asset diff touches only those four values.
- [x] 1.3 Update `game/Assets/Tests/Simulation.Tests/Viewing/PlayAreaTests.cs` to the new outlines and add cases: in a new game (2000, 1300) is inside and (2000, 1400) is outside; after revealing Lower slopes (2000, 1400) is inside; Foot and Lower slopes touch along z 1350 without overlapping. Verify the edit-mode tests pass.

## 2. Camera start bounds uphill

- [x] 2.1 Change `CameraBounds.Start` in `game/Assets/Mogul/Simulation/Viewing/CameraBounds.cs` to `FocusMax = (2200, 1350)` and its doc comment to "x 1800–2200, z 800–1350, heading 340°–20°".
- [x] 2.2 Set `StartBounds.FocusMax.y` to `1350` in `game/Assets/Mogul/Content/Settings/CameraSettings.asset`. Verify the asset diff touches only that value.
- [x] 2.3 Update `game/Assets/Tests/Simulation.Tests/Viewing/CameraBoundsTests.cs` (start values, clamping cases such as z 1200 stays 1200 and z 1500 → 1350, (4000, 4000) → (2200, 1350)). Verify the edit-mode tests pass.
- [x] 2.4 Check the play-mode camera tests (`CameraPlayAreaTests.FootNorthEdge`, `CameraBoundsRigTests`, `CameraSettingsTests`, `CameraRigHarness`) for the 1050 m edge, update it to 1350 m, and add a check that panning north in a new game stops at focus z = 1350 m while panning south still stops at 800 m. Verify the play-mode camera tests pass.

## 3. Starting balance

- [x] 3.1 Set `GameSession.StartingBalanceTaler` (`game/Assets/Mogul/Simulation/Session/GameSession.Economy.cs`) and `PlaceholderResortStatusSource.StartingBalanceTaler` (`game/Assets/Mogul/UI/Hud/PlaceholderResortStatusSource.cs`) to `2_000_000`.
- [x] 3.2 Add an edit-mode test that a new `GameSession` has a balance of 2,000,000 Taler, and check that `BuildCostTests` and `RunningCostTests` still pass (they read the constant). Add a `HudFormatTests` case for `Tl 2,000,000`. Verify the tests pass.
- [x] 3.3 Check that loading a save keeps the saved balance (existing save round-trip tests). Verify they pass.

## 4. Docs and check

- [x] 4.1 Update `docs/engine.md` (Camera ▸ Limits and the play area) to "focus x 1800–2200 m and z 800–1350 m" and mention the start area x 1448–2648 m, z 150–1350 m; verify `grep -n "800–1050" docs/engine.md` finds nothing.
- [x] 4.2 Update `docs/financial.md`: starting capital Tl 2,000,000 (§3), the HUD example, and the §11 first-season table (starting capital and "Left after building"). Verify `grep -n "1,000,000" docs/financial.md` only finds prices, not the starting capital.
- [ ] 4.3 In the Game scene, start a new game: confirm the money pill shows `Tl 2,000,000`, pan north and confirm in the camera read-out that the focus stops at z = 1350 m, and draw a slope ending near z 1300 m without the "leaves the play area" issue. Note in the PR how far up the ramp the new edge lies (input for the open question on 300 m).
  - Note: not done by hand. This unattended session cannot drive the Game scene. Automated coverage instead: HudSessionTests and HudDebugPanelTests (play mode) see `Tl 2,000,000` in a new game; CameraBoundsRigTests.PanningNorthInANewGame_StopsAt1350m and CameraPlayAreaTests stop the focus at z 1350 m; PlayAreaTests has (2000, 1300) inside the new game's play area. Drawing a slope near z 1300 m and judging how far up the ramp the edge lies are left to the reviewer.
