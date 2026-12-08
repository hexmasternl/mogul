# Design

## Context

Two limits apply in a new game, and the camera applies both:

- **Play area** (`PlayArea.Current`, from `PlayAreaSettings.asset` via `PlayAreaSettingsAsset.ToDefinition`). Only the start area `foot` (x 1448–2648, z 150–1050 m) is revealed. `GameSession.InPlayArea` uses it to refuse slopes (`SlopePlanner`, "The slope leaves the play area.") and terrain edits (`FlattenCheck`). The camera keeps its focus inside it.
- **Camera bounds** (`CameraRig.Bounds`, defaulting to `CameraSettingsAsset.StartBounds`, whose field default is `CameraBounds.Start`): focus x 1800–2200, z 800–1050 m, heading 340°–20°.

Map axes: x east, z north; the valley runs along the south edge and the mountain rises towards +z. So "uphill" is +z.

`game-camera-start-bounds` moved the camera's south edge from 900 to 800 m. The start area already reached z 150, so that change touched only the camera bounds. On the north side both limits end at 1050, so both have to move.

The starting balance is `GameSession.StartingBalanceTaler` (the `Ledger`'s opening value). `PlaceholderResortStatusSource` has its own copy for the HUD before a session exists.

## Goals / Non-Goals

**Goals:**
- Let a new game build and look 300 m further uphill: start area and camera start bounds to z 1350 m.
- Keep the areas touching without overlap.
- Double the starting balance to Tl 2,000,000.
- Keep code defaults, assets, tests and docs in step.

**Non-Goals:**
- Widening east–west, moving the start view, changing the heading arc.
- Changing other areas' outlines apart from Lower slopes' southern edge.
- Play-area checks for lift and building placement (`game-play-area-unlocks`).
- Difficulty levels or re-balancing prices.

## Decisions

### 1. Move the start area's northern edge to 1350 m, and Lower slopes' southern edge with it

`foot` becomes x 1448–2648, z 150–1350; `lower-slopes` becomes x 1248–2848, z 1350–1800. The spec allows overlaps, but an overlap would make the first unlock partly land the player already has. Moving the shared edge keeps "reveal Lower slopes" a clean gain of 450 m.
*Alternative:* leave Lower slopes at 1050–1800 and overlap. Rejected: the unlock would feel smaller and the locked-areas overlay would hatch ground that is already open.

### 2. 300 m, in settings

The valley edge is near z 860 m, the apron about 320 m deep, then the ramp starts (`BaseMapSettings`). Up to 1350 m covers the full apron and the lower ramp: a drag lift of about 500 m from the valley floor with a nursery and a blue piste beside it. The outline is in `PlayAreaSettings.asset`, so tuning after play-testing needs no code change. The start area stays far below a quarter of the map (1200 × 1200 m ≈ 8.6%).

### 3. Camera start bounds follow the start area

`FocusMax.z` goes to 1350 in `CameraBounds.Start` and in `CameraSettings.asset`, as `game-camera-start-bounds` did for `FocusMin`. Without this, the focus would stop at 1050 and the newly opened ground would be awkward to reach. x stays 1800–2200 because the reporter says the width is fine.

### 4. Starting balance in one constant, plus the HUD placeholder

`GameSession.StartingBalanceTaler` becomes 2,000,000; `PlaceholderResortStatusSource.StartingBalanceTaler` follows so the HUD shows the same number before a session exists. A saved game restores its own balance, so existing saves are untouched. The `build-costs` spec gets a requirement for the starting balance, since it is a rule of the game that so far lived only in code and `docs/financial.md`.

## Risks / Trade-offs

- [Tl 2,000,000 makes the first season easy] → Prices and unlock prices are tunable; the open question in the proposal asks the team to rebalance after play-testing.
- [Tests hard-code 1050] → Tasks list every known test (`PlayAreaTests`, `CameraBoundsTests`, `CameraPlayAreaTests.FootNorthEdge`, `CameraBoundsRigTests`, `CameraSettingsTests`, `CameraRigHarness`).
- [`game-play-area-unlocks` scenarios place an end station "in Lower slopes"] → still valid as long as the point is above z 1350; flagged in the proposal for when that change is applied.
- [Ground between 1050 and 1350 may already be steeper than a nursery slope] → slope difficulty follows steepness anyway; the first drag lift still has the apron.

## Open Questions

- Is 300 m enough?
- Should prices or the first unlock price rise to balance the doubled budget?
