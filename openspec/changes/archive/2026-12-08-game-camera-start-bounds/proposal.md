# Proposal

> GitHub issue: [#32 [Game] - Camera start bounds: lower the minimum focus to 800 m so the valley (and a parking lot) is in reach](https://github.com/hexmasternl/mogul/issues/32)

## Why

A new game keeps the camera focus inside the start bounds: x 1800–2200 m, z 900–1050 m, heading 340°–20° (`docs/engine.md`, `CameraBounds.Start`). The southern edge at z = 900 m stops the player just short of the valley floor, so there is little room in reach for the village's first buildings, such as the parking lot that `game-play-visitor-spawning` adds (40 × 25 m, valley only). Moving that edge 100 m towards the valley gives the player room to build there from the first minute, which fits the MVP's "one mountain + village" (game plan §15).

## What Changes

- The start bounds' minimum focus z goes from **900 m to 800 m**. The x range (1800–2200 m), the maximum z (1050 m) and the heading arc (340°–20°) do not change.
- The code default `CameraBounds.Start` and the committed `CameraSettings.asset` both get the new value, so they stay the same.
- The start view (focus x 1980, z 1000) does not move.
- `camera-navigation` gets a requirement for the start bounds, which so far were only documented in `docs/engine.md` and code.
- `docs/engine.md` states the new start bounds.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `camera-navigation`: adds a requirement that a new game keeps the focus within the start bounds x 1800–2200 m, z 800–1050 m and the heading within 340°–20°, set in the camera settings, until progression widens them.

## Impact

- Code: `game/Assets/Mogul/Simulation/Viewing/CameraBounds.cs` (`Start` and its doc comment).
- Content: `game/Assets/Mogul/Content/Settings/CameraSettings.asset` (`StartBounds.FocusMin.y`).
- Tests: `game/Assets/Tests/Simulation.Tests/Viewing/CameraBoundsTests.cs` (start values and clamping cases); `game/Assets/Tests/PlayMode.Tests/CameraBoundsRigTests.cs` if it relies on the 900 m edge.
- Docs: `docs/engine.md` (Camera ▸ Limits and the play area).
- No change to the play area: the start area `foot` already covers z 150–1050 m.

## Assumptions & open questions

- Assumption: "900 on the Y axis" in the issue is world z (the asset's `Vector2.y`).
- Assumption: the code default changes too, so a newly created settings asset matches the committed one.
- Assumption: the start view stays where it is; the valley side is reached by panning.
- Open: is 800 m enough to show a whole parking lot with room around it, or should the minimum go further (the start area allows down to z 150 m)?
- Open: should the start view move slightly towards the valley so the new space is visible without panning?
