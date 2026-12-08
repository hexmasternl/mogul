# Proposal

> GitHub issue: [#95 Grow the start area uphill (z 1050 → 1350 m) and double the starting balance](https://github.com/hexmasternl/mogul/issues/95)

## Why

A new game gives the player too little room up the mountain. Both limits on a new game stop at map z = 1050 m, on the apron: the start area `foot` (x 1448–2648 m, z 150–1050 m), which decides where slopes and terrain edits may go, and the camera start bounds (focus x 1800–2200 m, z 800–1050 m). The valley side was opened up in `game-camera-start-bounds` (#32); the hill side was not, so the first drag lift and its piste cannot reach far up the hill. The starting balance of Tl 1,000,000 also leaves little room for a first lift, its pistes and a reserve. Both matter for the MVP's first-lift and piste-drawing loop (game plan §15).

## What Changes

- The start area `foot` grows **uphill only**: z 150–**1350** m (was 1050), x 1448–2648 m unchanged. Map z is north, the uphill direction in the Unity world (Y-up; the valley lies along the south edge).
- `lower-slopes` starts where the start area now ends: z **1350**–1800 m (was 1050–1800), so the two still touch without overlapping and unlocking it still opens new land.
- The camera start bounds' maximum focus z goes to **1350 m** (was 1050). Minimum z 800 m, x 1800–2200 m, heading 340°–20° and the start view stay as they are.
- A new game starts with **Tl 2,000,000** (was Tl 1,000,000). A loaded save keeps its saved balance.
- Code defaults and committed assets change together: `PlayAreaSettingsAsset.ResetToPlaceholder` + `PlayAreaSettings.asset`, `CameraBounds.Start` + `CameraSettings.asset`, `GameSession.StartingBalanceTaler` + `PlaceholderResortStatusSource.StartingBalanceTaler`.
- `docs/engine.md` and `docs/financial.md` state the new numbers.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `play-area-bounds`: the start area requirement states its default extent (x 1448–2648 m, z 150–1350 m) and that the next area uphill starts at its northern edge.
- `camera-navigation`: the start bounds' default maximum focus z becomes 1350 m.
- `build-costs`: adds a requirement that a new game starts with a balance of Tl 2,000,000.
- `game-hud`: the money pill's starting balance scenario shows `Tl 2,000,000`.

## Impact

- Code: `game/Assets/Mogul/Presentation/Camera/PlayAreaSettingsAsset.cs`, `game/Assets/Mogul/Simulation/Viewing/CameraBounds.cs`, `game/Assets/Mogul/Simulation/Session/GameSession.Economy.cs`, `game/Assets/Mogul/UI/Hud/PlaceholderResortStatusSource.cs`.
- Content: `game/Assets/Mogul/Content/Settings/PlayAreaSettings.asset`, `game/Assets/Mogul/Content/Settings/CameraSettings.asset`.
- Tests: `Simulation.Tests/Viewing/PlayAreaTests.cs`, `Simulation.Tests/Viewing/CameraBoundsTests.cs`, `PlayMode.Tests/CameraPlayAreaTests.cs` (`FootNorthEdge`), `PlayMode.Tests/CameraBoundsRigTests.cs`, `PlayMode.Tests/CameraSettingsTests.cs`, `PlayMode.Tests/CameraRigHarness.cs`; economy tests read the constant and need no new numbers.
- Docs: `docs/engine.md` (Camera ▸ Limits and the play area), `docs/financial.md` (§3 starting capital, §11 first-season example, HUD example, summary table).
- Terrain: no change. The base map and its trees and rocks already cover the newly opened ground.
- Open changes: `game-play-area-unlocks` (Lower slopes offer, "end station in Lower slopes" scenario, Tl 1,000,000 balancing note), `game-ui-map-overlays` (locked-areas overlay reads the outlines, no change needed), and examples quoting Tl 1,000,000 in `game-play-milestones`, `game-play-snowmaking`, `game-play-leisure-buildings`. None of these are edited here.
- Saves: area outlines are settings, not save data; balances are saved, so existing saves keep their money.

## Assumptions & open questions

- Assumption: "z axis / up the hill" in the issue is map z towards the north (+z), which is uphill (`BaseMapSettings`: X east, Z north, valley along the south edge). "x and y" is the horizontal width, which stays as it is.
- Assumption: the uphill extension is 300 m (1050 → 1350 m), three times the 100 m added on the valley side. It covers the rest of the apron (valley edge near z 860 m, apron about 320 m deep) and the start of the ramp, enough for a T-bar of about 500–600 m from the valley. The value lives in the settings assets.
- Assumption: Lower slopes shrinks to z 1350–1800 m rather than overlapping the start area.
- Assumption: the doubled budget applies to every new game; there are no difficulty levels yet.
- Open: is 300 m enough, or should the start area go further up (Lower slopes would get smaller still)?
- Open: with Tl 2,000,000 the first season in `docs/financial.md` §11 is much easier. Should prices or the first area-unlock price be raised to keep the early game tight?
- Open: should the open changes that quote a Tl 1,000,000 start balance in examples be revisited when they are applied?
