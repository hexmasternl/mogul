# Design

## Context

See proposal.md for the why. Today `CameraRig.ConfineTarget` runs after every target change unless `IgnoreLimits` is on: it first moves the target focus to `PlayArea.Current.ClosestPointInside`, then clamps it to `Bounds.ClampFocus` and the target heading to `Bounds.ClampHeading`. `Bounds` defaults to `CameraSettingsAsset.StartBounds` (`CameraBounds.Start`: x 1800–2200, z 800–1350, heading 340°–20°). The two-finger gesture rotate also clamps against the heading arc. The reveal fly-over and Show on map (`AreaUnlockPresenter`) turn `IgnoreLimits` on to look outside the play area and call `FocusOn` afterwards to come back in. Building tools check the play area on their own, through `PlayArea` point queries, so they are independent of the camera.

## Goals / Non-Goals

**Goals:** a camera that roams the whole map from the first frame of a game, stops at the map edge with the same slide feel as today, and keeps every other limit.

**Non-Goals:** changing building rules, adding camera controls, haze or other visual treatment of locked land.

## Decisions

### 1. Remove `CameraBounds` instead of making it unbounded

`CameraBounds`, `CameraRig.Bounds` and `CameraSettingsAsset.StartBounds` are deleted. Keeping the type with an "unbounded" default would leave a hook that a later progression change could use to box the camera in again without a spec change. *Alternative:* keep it and default to `CameraBounds.Unbounded` — rejected, dead weight with a trap in it.

### 2. Map-edge clamp: rectangle inset by a margin

`ConfineTarget` becomes: unless `IgnoreLimits`, clamp the target focus to `[margin, mapSize − margin]` on both axes. `mapSize` comes from the loaded base map (`BaseMapLoader`, `MapAltitude.MapSize` as fallback), `margin` from the new `CameraSettingsAsset.MapEdgeMargin` (default 100 m, `[Min(0)]`). A per-axis clamp of an axis-aligned rectangle gives the slide along the edge for free: the component of the move along the edge is kept. The same clamp is applied in `MoveFocusDirectly` for drag pans and in the zoom-towards-pointer path, as the old confinement was. The heading is never clamped; the gesture rotate loses its arc clamp. *Alternative:* clamp the camera position instead of the focus so the map edge is never on screen — rejected: at the maximum distance (1,800 m) that would keep the focus up to about 1 km from the edge and stop the player looking at the outer parts of the map; the backdrop ring already hides the map edge.

### 3. Ignore limits

Unchanged in code apart from what it skips: with the play area and the bounds gone it lifts the zoom and tilt limits and the map-edge clamp. Turning it off runs `ApplyLimitsToTarget`, which eases the focus back onto the map like any target change.

### 4. Show on map, fly-over and Reset areas

`AreaUnlockPresenter` stops toggling `IgnoreLimits` and no longer calls `FocusOn(View.Focus)` at the end to come back inside: every area lies on the map, so the normal clamp never interferes. `CameraDebugPanel`'s Reset areas no longer moves the camera. `PlayArea.ClosestPointInside` stays: `LandLockMarker` uses it to place the lock marker. `CameraOverview` and `OverviewProfiler` keep using Ignore limits for their own views.

### 5. Settings migration

Removing a serialized field from `CameraSettingsAsset` drops the stored `StartBounds` from the asset on the next save; no migration code is needed. The start view (1980, 1000) is well inside the margin.

## Risks / Trade-offs

- [Players lose the resort after roaming far] → Every "Show me" path and the compass still work; a dedicated "back to resort" control is listed as an open question.
- [Performance: the camera can now see the whole map with all trees and buildings] → The camera could already zoom out to 1,800 m over the play area; the visible footprint is the same size, only its position changes. Task 3.2 profiles a view over the dense forest at the map edge.
- [Tests that relied on start bounds to keep the camera in a known region] → They are updated in task 4.1; harnesses that need a fixed view set it explicitly.
