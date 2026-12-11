# Tasks

## 1. Simulation side

- [x] 1.1 Add a map-edge clamp to `CameraRigMath` (focus clamped per axis to `[margin, mapSize − margin]`) and delete `CameraBounds` and its uses (design §1, §2). Replace `Simulation.Tests/Viewing/CameraBoundsTests.cs` with edit-mode tests: a point inside is unchanged; a point south of the margin moves to z = margin with x unchanged (slide); a corner point moves to the inset corner; margin 0 clamps to the map rectangle itself.
  - Notes: `CameraRigMath.ClampToMap(focus, mapSize, margin)` added; `MapEdgeClampTests` replaces `CameraBoundsTests`. `CameraBounds` itself is deleted in 2.2 together with `CameraRig.Bounds`, so every commit compiles. Tests written, run in final session pass.

## 2. Camera rig and settings

- [x] 2.1 In `CameraSettingsAsset` remove `StartBounds` and add `MapEdgeMargin` (default 100 m, `[Min(0)]`, with a tooltip); update `Editor/Viewing/CameraContent.cs` and `Editor/Scenes/GameSceneSetup.cs` where they write the start bounds (design §2, §5). Verify with `CameraSettingsTests`: the asset has no start bounds, the margin defaults to 100 m, and the default start view lies inside the start area and inside the margin.
  - Notes: `CameraContent.cs` and `GameSceneSetup.cs` never wrote the start bounds, so they needed no change; the stored `StartBounds` was removed from `CameraSettings.asset` by hand. Until 2.2 the rig's `Bounds` falls back to `CameraBounds.Unbounded`. `GameCameraTests` checks the margin instead of the start bounds. Tests written, run in final session pass.
- [ ] 2.2 In `CameraRig` remove `Bounds`, replace `ConfineTarget` with the map-edge clamp (map size from the loaded base map, fallback `MapAltitude.MapSize`), apply it to drag pans and zoom-towards-pointer as before, and drop the heading-arc clamp from the gesture rotate (design §2, §3). Verify with PlayMode tests (rework `CameraBoundsRigTests` and `CameraPlayAreaTests`) for the `camera-navigation` scenarios *Pan into locked land*, *Pan towards the valley*, *Full turn from the start*, *Same with every input* (left-drag, arrow keys, one-finger touch drag, zoom towards a point), *Stop at the south edge*, *Slide along the edge*, *Zoom towards a point beyond the edge* and *Margin from the settings*, plus a check that zoom limits, tilt limits, pitch following zoom and terrain clearance tests still pass unchanged.
- [ ] 2.3 Keep Ignore limits working with the map edge (design §3). Verify with `CameraDebugPanelTests` for *Look beyond the map edge* and *Zoom past the limits*, and that `CameraOverview` still frames the whole map.

## 3. Progression and debug panel

- [ ] 3.1 In `AreaUnlockPresenter` stop toggling Ignore limits around Show on map and the fly-over and stop moving the focus back into the play area on close; in `CameraDebugPanel` make Reset areas leave the camera alone (design §4). Verify with `AreaUnlockPlayTests`: *Show on map*, *Camera stays on close*, the fly-over *Skip* scenario still ends inside the new area, and `play-area-bounds` *Test expansion* leaves the view unchanged.
- [ ] 3.2 Check the cost of roaming: profile a view at the maximum distance over the densest forest near the north map edge and over the summit, compare frame time with today's maximum-distance view over the start area, and record both in the task notes. If it is more than 10% slower, note it as a follow-up rather than adding limits back.

## 4. Building limits and regression

- [ ] 4.1 Verify that building is still confined: PlayMode tests for *Looking does not allow building* (tow lift end station in Lower slopes in a new game is invalid with "Outside your land", by mouse and by touch alone) and for `play-area-bounds` *Round trip* (after save and continue with Lower slopes revealed, the same end station is not refused for leaving the play area). Update any other PlayMode test that relied on the start bounds to keep the camera in a known region so it sets its view explicitly.
- [ ] 4.2 Verify *No empty space at the edge*: a PlayMode test that puts the focus at each map corner at the maximum distance and minimum pitch, looking outward, and raycasts a grid of screen points below the horizon against the terrain and the backdrop, all of which must hit; add a screenshot of one corner view to the task notes.
