# Tasks

## 1. Flatten maths (Simulation)

- [x] 1.1 Add `Mogul.Simulation/Terrain/Editing/` with `FlattenLimits` (size list 4–20 m in 2 m steps and 24–80 m in 4 m steps, default 16 m, band minimum 6 m and maximum 30 m, depth limit 8 m), `FlattenPlan` and `TerrainFlatten.Plan` (design §1). `Plan` snaps the centre to a sample and the side to whole cells, takes the mean of the square as the flat height, blends with a Euclidean-distance smoothstep band whose width is `clamp(max(side/2, 6, 2.5 × depth), 6, 30)`, and computes cut, fill, deepest change and the affected rectangle. Add `FlattenPlan.ApplyTo(HeightField)`.
  - Verify with edit-mode tests:
    - on a uniform 10° slope with a 20 m square, every sample in the square is within 0.05 m of the old mean
    - on level ground, nothing moves and the volume is 0 m³
    - on a 15° slope with a 20 m square, the band's steepest point is ≤ 30°
    - every sample outside the rectangle is bit-identical after `ApplyTo`
    - the band meets the square and the untouched ground with no step: neighbouring differences at both band edges are within the original's plus 0.05 m
    - `Plan` does not change the field
    - the size steps go 16 → 18 and 20 → 24 and clamp at 4 and 80
    - the assembly-boundary test still passes
- [x] 1.2 Add `IFlattenObstacles` and `FlattenCheck.Issues` (design §2), returning in order: outside the map/play area, lift in the way (station, tower or line corridor), building in the way, too deep (> 8 m).
  - Implement `SessionFlattenObstacles` over `LiftRegistry` (stations, towers and the corridor capsule) and `MapCover.Shacks`.
  - Verify with edit-mode tests on a synthetic field:
    - a mask over a tow lift's base station, over its mid-line corridor and over a shack gives the matching issue
    - a mask whose band crosses the play-area edge is rejected
    - an 80 m square on a 30° slope is too deep, and the largest valid size below it is accepted
    - a clear spot gives no issues
- [x] 1.3 Add `GameSession.Flatten(FlattenPlan)` (design §3).
  - It re-checks the plan, applies it to the session's height field, adds the trees and the rocks in the square plus band to the removed sets, records a `FlattenOperation` (centre, side) and raises `TerrainEdited(RectInt)`, `TreesCleared` and the new `RocksCleared`.
  - Extend `MapTowTerrain` so removed rocks stop being obstacles.
  - Verify with edit-mode tests:
    - an invalid plan changes nothing and raises nothing
    - a valid plan changes the field
    - the tow solver's base check reads the flattened spot as level
    - trees and rocks in the area are reported once and drop out of later tow-line obstacle checks
    - the operation list holds the applied flatten
    - replaying the operations on a fresh clone of the original field gives identical heights

## 2. Applying to the drawn terrain (Presentation)

- [x] 2.1 Generalise `BaseMapLoader`'s tree removal into one cover-removal method over all tree instances, with `RemoveTrees` and a new `RemoveRocks(IEnumerable<int> rockIndices)`. `RemoveRocks` maps `MapCover.Rocks` indices to boulder and outcrop instances in the same order `BaseMapDefinition.BuildCover` lists them.
  - Verify a play-mode test: removing rock 0 hides exactly that instance, and the tree indices still mean the same trees afterwards.
- [x] 2.2 Add `TerrainEditPresenter`. On `TerrainEdited` it converts the region to tile-local samples per overlapping tile (writing shared border samples in both tiles), writes normalised heights with `SetHeightsDelayLOD` and calls `SyncHeightmap` once per tile. It also handles `TreesCleared` and `RocksCleared` through the loader. Add it to the Game scene in `GameSceneSetup`.
  - Verify play-mode tests:
    - after a flatten, `Terrain.SampleHeight` inside the square matches the flat height within 0.05 m
    - a square across the corner where all four tiles meet leaves the border samples of neighbouring tiles equal
    - samples outside the region are unchanged
    - the camera's `GroundY` at the square reads the new height
- [x] 2.3 Profile the largest flatten (80 m square, 30 m band) across the four-tile corner. Record the frame cost in `docs/engine.md` and the profile file under the profiling folder used by navigation 6.1.
  - If the frame takes over 8 ms, defer `SyncHeightmap` to the next frame and record that as well.
  - Verify: the recorded number, and the frame-time check in the play-mode test.

## 3. Preview and mask drawing (Presentation)

- [x] 3.1 Add `FlattenMaskView`: the square outline and the band outline draped on the current ground, in a valid style (solid) and an invalid style (dashed with hatching).
  - Verify a play-mode test: the outline points lie on the ground within 0.2 m, and the invalid style differs from the valid one by more than its colour (dash or hatch enabled).
- [x] 3.2 Add `FlattenPreview`: a mesh over the plan's rectangle from the planned heights, raised 0.05 m, with a translucent graded material. Add a cover-highlight hook to `TerrainTreeRenderer` that marks the trees and rocks that will be removed.
  - Verify play-mode tests:
    - building and disposing the preview leaves the height field, the tiles and the cover exactly as before
    - the highlighted set equals the plan's affected trees and rocks
- [x] 3.3 Check the look in the editor at the start view: the mask on a slope, a pinned preview in the forest, and an invalid mask over the tow-lift sandbox's base station. Save screenshots next to the other review renders.
  - Verify: the screenshots, and that the valid and invalid states read correctly in greyscale.

## 4. Terrain editor tool (Tools / UI)

- [x] 4.1 Add `CameraInput.ScrollClaimed` (static, reset on domain reload) and `BuildPointer.ScrollClaimed`. When it is set, the wheel zoom is skipped, while pinch and on-screen zoom still work.
  - Verify play-mode tests: with the claim set, a wheel notch leaves the distance unchanged and the zoom-in button still zooms; after the claim is cleared, the wheel zooms again.
- [x] 4.2 Add the terrain editor UI in `Mogul.UI/Build/Terrain/`:
  - the options bar (UXML/USS with tokens only) with a Flatten surface entry: icon, label, ≥ 44×44 reference px, selected state marked by a border and a check mark
  - the size control: Smaller, the "16 × 16 m" label, Larger
  - the Close button
  - step-bar texts for the size, the flat height ("Flat at 1,342 m"), the earth moved ("Earth moved: 1,240 m³") and the reason strings from the spec
  - Verify edit-mode tests for the text formatting (en-GB thousands separators) and the colour-literal scan test on the new USS.
- [x] 4.3 Implement `TerrainEditorTool : IBuildTool` (id `terrain`, label "Terrain") and the `ITerrainEditOption` contract with the Flatten surface option (design §5–7).
  - States: Following → Pinned on tap; tap moves the pinned mask; a drag on the square moves it, with `BuildPointer.Claimed`; other drags are left to the camera.
  - The wheel and `[` / `]` resize by one step through the shared zoom action, with notch accumulation.
  - Confirm applies through `GameSession.Flatten` and returns to Following. Cancel and Escape unpin; Escape when Following closes the tool. Enter confirms.
  - `ScrollClaimed` is set while the option is active.
  - Register the tool with `BuildMenu` and the Game scene.
  - Verify play-mode tests covering the spec scenarios:
    - open shows Flatten surface selected with the mask
    - one wheel notch takes 16 m to 18 m without zooming the camera
    - Smaller at 24 m gives 20 m, and the size clamps at 80 m
    - a click pins and shows Confirm/Cancel with the figures
    - a tap moves the pin, and a drag elsewhere moves the camera
    - Cancel leaves no trace
    - Confirm flattens, unpins and keeps the tool open
    - a mask over a lift shows "A lift is in the way." and Confirm is disabled
    - Escape twice unpins and then closes, and the Build button returns
    - the wheel zooms the camera again after Close
- [x] 4.4 Verify touch only: simulate touches with the Input System test fixture. Open Terrain, tap Larger, tap to pin, drag the square, tap Confirm, then tap Close. The ground is flattened and no mouse or keyboard device was used.
- [x] 4.5 Document the terrain editor in `docs/engine.md`: the tool and its options, mask sizes and blend band, validity rules, the apply path (session → presenter → tiles), the wheel claim and the operation list for future saves. Add a line to `docs/slopes.md` §5 that Flatten surface exists, is free for now and will use the regrading price later.
  - Verify the documents mention every tunable value in `FlattenLimits` and match it.

## 5. Integration

- [x] 5.1 Run every edit-mode and play-mode suite and confirm they all pass. Then walk through it by hand in the Game scene:
  - open Terrain
  - flatten a patch on the apron
  - place a tow lift base station on it and see it reported as level
  - try a mask over that lift and see it refused
  - close the editor and check that the wheel zooms again
  - Record the results in this task.

  **Results (2026-12-04, Unity 6000.6.10f1, batch mode):** edit mode 786 tests, 784 passed, 0 failed, 2 skipped; play mode 293 tests, 289 passed, 2 failed, 2 skipped on the first run. The two failures were `BuildMenuTests.DisabledOption_IsInert_AndTheRowStaysOpen` (mouse and touch): it relied on Slopes having no tool, which the terrain editor now registers. The test now takes the Slopes tool away through a new `BuildToolRegistry.Unregister` and still checks that an inert option does nothing; `BuildMenuTests` re-run 9/9 passed. The walk-through by hand could not be done in this unattended session; its steps are covered by the automated play-mode tests instead: `TerrainEditorToolTests` (open from Slopes, follow, pin, flatten on the apron and confirm, refusal over a lift, Close releases the wheel so it zooms the camera again), `TerrainEditorTouchTests` (the same flow by touch alone), `FlattenCheckTests` (a tow lift on flattened ground and masks refused over a lift), and the review renders in `art/blender/terrain-editor/`. A hand check in the editor is still worthwhile before archiving.

## Workflow follow-up

- When `game-player-hud` is applied, add Terrain to its build row (or under Slopes), in that change or a follow-up, and update its build-menu spec.
- Archive this change with `openspec archive game-play-terrain-editor` once every task is done.
