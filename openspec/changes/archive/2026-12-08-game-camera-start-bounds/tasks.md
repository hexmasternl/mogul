# Tasks

## 1. Start bounds value

- [x] 1.1 Change `CameraBounds.Start` in `game/Assets/Mogul/Simulation/Viewing/CameraBounds.cs` to `FocusMin = (1800, 800)` and update its doc comment to "x 1800–2200, z 800–1050, heading 340°–20°"; verify it compiles (`CompilePlayerScripts` or the editor).
- [x] 1.2 Set `StartBounds.FocusMin.y` to `800` in `game/Assets/Mogul/Content/Settings/CameraSettings.asset` (leave x, `FocusMax` and the heading arc as they are); verify the asset diff touches only that value.

## 2. Tests

- [x] 2.1 Update `game/Assets/Tests/Simulation.Tests/Viewing/CameraBoundsTests.cs`: start values expect `FocusMin == (1800, 800)`, and the clamping cases use the 800 m edge (for example z 750 → 800, (0, 0) → (1800, 800), z 850 stays 850); add a test that the start view focus (1980, 1000) from the default camera settings lies inside `CameraBounds.Start`. Verify the edit-mode tests pass.
- [x] 2.2 Check `game/Assets/Tests/PlayMode.Tests/CameraBoundsRigTests.cs` (and other play-mode camera tests) for a hard-coded 900 m edge; update it to 800 m and add a play-mode check that panning south in a new game stops at focus z = 800 m. Verify the play-mode camera tests pass.

## 3. Docs and check

- [x] 3.1 Update `docs/engine.md` (Camera ▸ Limits and the play area) to "focus x 1800–2200 m and z 800–1050 m"; verify `grep -n "900–1050" docs/engine.md` finds nothing.
- [x] 3.2 In the Game scene, start a new game, pan to the southern edge and confirm in the camera read-out that the focus stops at z = 800 m and that more valley floor is in view; note in the PR whether a parking-lot-sized flat spot is reachable (input for the open question on going further).
  - Note (auto-coder session gdpk): no interactive editor in the unattended session. The stop at z = 800 m in a new game is checked by the play-mode test `CameraBoundsRigTests.PanningSouthInANewGame_StopsAt800m` against the committed settings asset. The visual check of the extra valley floor and whether a parking-lot-sized flat spot is reachable are left to the PR review.
