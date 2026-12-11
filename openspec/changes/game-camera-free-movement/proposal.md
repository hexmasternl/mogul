# Proposal

> GitHub issue: [#122 [Game] - Free camera movement: pan over the whole map instead of only within the start or play-area bounds](https://github.com/hexmasternl/mogul/issues/122)

## Why

The camera is boxed in twice. A new game keeps the focus inside the start bounds (x 1800–2200 m, z 800–1350 m) and the heading inside 340°–20° (`camera-navigation` "Start bounds of a new game"), and on top of that the focus never leaves the play area (`play-area-bounds` "The camera's focus point stays in the play area"). The play area already decides where the player may build ("Building only inside the play area"), so the camera limits add nothing: they only stop the player looking around the mountain, previewing the land they can buy later and viewing the resort from the side they want. Game plan §14 asks for a free 3D camera.

## What Changes

- **BREAKING (camera-navigation):** the start bounds, the progression bounds and the heading arc are removed. The heading turns a full 360° from the start of a game.
- **New (camera-navigation):** the focus stays on the map: inside the map rectangle inset by an edge margin from the camera settings (default 100 m). Pushing against the edge stops there and slides along it. The backdrop around the map fills the view beyond the edge.
- **BREAKING (play-area-bounds):** the focus is no longer kept in the play area, and the camera clauses of "Revealed areas open to the camera at once", "Reveal the next area for development" and "Revealed areas are saved" go away. Building is still confined to the play area exactly as before.
- **camera-navigation "Ignore limits while tuning"** (replaced by "Ignore limits for tuning"): lifts the zoom and tilt limits and the map edge; there is no play-area limit left to lift. Terrain clearance still applies.
- **expansion-panel "Outline of the offered area"** (replaced by "Offered area outline and Show on map"): Show on map moves the focus to the offered area as before, but closing the panel no longer moves the camera back into the play area.
- Unchanged: zoom and tilt limits, pitch following zoom, terrain clearance, the start view, following a target, every input path (mouse, keyboard, touch, on-screen controls).

Out of scope: where building is allowed, the locked-areas overlay, area purchase, new camera controls, a "back to resort" control, and maps of other sizes (the clamp reads the loaded map's size, so it works for them as well).

## Assumptions & open questions

- "Stop at the map edge" is read as: the focus is clamped to the map rectangle inset by a map-edge margin (camera settings, default 100 m), so the terrain's own edge is never under the screen centre. The backdrop ring (`BackdropBuilder`, ridges up to about 9.8 km from the map centre) fills everything beyond the map, so the view never looks out over nothing. The margin is tuned at apply time.
- Ignore limits also lifts the map edge so developers can look at the backdrop; turning it off brings the focus back onto the map smoothly.
- Closing the Expansion panel after Show on map leaves the camera where it is, and the reveal fly-over no longer needs Ignore limits.
- `CameraBounds` and `CameraSettingsAsset.StartBounds` are removed rather than set to unbounded, so nothing can confine the camera again by accident. No progression code sets camera bounds today.
- The start view stays at focus (1980, 1000), heading 0°, inside the start area.
- The `play-area-bounds` Purpose ("the part of the map the player can look at and use") is reworded to "the part the player can build on" when the change is archived; a delta spec cannot change it.
- **Open:** with no limit, a player can lose sight of the resort. Should there be a "back to resort" control (for example a Home button that returns to the start view)? Not part of this change.
- **Open:** should land not yet bought look different from the camera (a light haze outside the play area) now that the player can roam over it? Today the Locked areas overlay shows this on demand.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `camera-navigation`: removes the start bounds and heading arc, adds the map-edge clamp, replaces "Ignore limits while tuning" with "Ignore limits for tuning", and rewords the start view.
- `play-area-bounds`: removes the camera confinement and the camera clauses; building limits stay.
- `expansion-panel`: "Outline of the offered area" is replaced by "Offered area outline and Show on map": Show on map no longer moves the camera back when the panel closes.

## Impact

- Simulation: `Simulation/Viewing/CameraBounds.cs` removed (and its uses); `CameraRigMath` gains a map-edge clamp (rectangle inset by the margin); `PlayArea` keeps its point queries but no camera use.
- Presentation: `Presentation/Camera/CameraRig.cs` (`Bounds`, `ConfineTarget` and the gesture-rotate heading clamp replaced by the map-edge clamp; map size from the loaded base map), `CameraSettingsAsset.cs` (`StartBounds` removed, `MapEdgeMargin` added), `Presentation/Progression/AreaUnlockPresenter.cs` (no move back into the play area, no Ignore limits around the fly-over).
- Presentation also: `CameraOverview.cs` and `Diagnostics/OverviewProfiler.cs` checked (they keep using Ignore limits).
- UI: `UI/Game/CameraDebugPanel.cs` (Reset areas no longer moves the camera; Ignore limits text unchanged).
- Editor: `Editor/Viewing/CameraContent.cs` and `Editor/Scenes/GameSceneSetup.cs` where they write the start bounds.
- Tests: `Simulation.Tests/Viewing/CameraBoundsTests.cs` replaced by map-edge tests; PlayMode `CameraBoundsRigTests`, `CameraPlayAreaTests`, `AreaUnlockPlayTests`, `CameraDebugPanelTests`, `CameraSettingsTests` updated.
- Saves: no format change; saves never held camera bounds.
