# Design

## Context

The camera rig clamps its focus twice: to the revealed play area (`PlayArea.Current`, start area `foot` = x 1448–2648, z 150–1050 m) and to the rig's `Bounds` (`CameraBounds`), a rectangle plus heading arc. A new game sets `Bounds` from `CameraSettingsAsset.StartBounds`, whose field default is `CameraBounds.Start`. The committed asset `CameraSettings.asset` holds a copy of the same numbers. `CameraBoundsTests` assert `CameraBounds.Start` directly, including clamping cases at z = 900 m.

## Goals / Non-Goals

**Goals:**
- Lower the start bounds' minimum focus z to 800 m in the one place the game reads (the asset) and in the code default, keeping both in step.
- Make the start bounds part of the `camera-navigation` spec.

**Non-Goals:**
- Moving the start view, widening x or the heading arc, changing play-area outlines.
- Progression that widens the bounds later.
- The parking lot itself (`game-play-visitor-spawning`).

## Decisions

### 1. Change the code default and the asset together

`CameraBounds.Start` is the asset's field default and what the tests check; the asset is what the game reads. Changing only the asset would leave tests asserting stale numbers and a newly created asset (Mogul ▸ Create camera and play-area settings) at 900 m. Both get `FocusMin = (1800, 800)`.
*Alternative:* tests read the asset instead of the code default. Rejected: simulation tests run without asset loading.

### 2. A small spec requirement, values in it

The start bounds are a player-visible limit, so `camera-navigation` gets a requirement "Start bounds of a new game" with the concrete numbers, like the start view requirement. The values stay tunable in the camera settings; the requirement states the defaults.

### 3. No change to the play area

The start area already reaches z = 150 m, so the new edge at 800 m comes from the camera bounds alone.

## Risks / Trade-offs

- [800 m may still not show a whole parking lot with space around it] → The value is in the settings asset; tune it after the parking lot exists (open question in the proposal).
- [A play-mode test may depend on the 900 m edge] → Task 2.2 checks `CameraBoundsRigTests` and updates any hard-coded edge.

## Open Questions

- Is 800 m enough, or should the minimum go further towards the valley?
- Should the start view move towards the valley so the new space is visible without panning?
