# Design

## Context

- **One height grid, two copies.**
  - The running game's ground is a `HeightField`: 2,049 × 2,049 samples, 2 m apart, altitudes in metres. `BaseMapLoader` loads it from the committed map.
  - The same instance is passed to `GameSession.FromMap`, so the camera (`CameraRig.GroundY`), the tow-line solver (`MapTowTerrain`) and steepness checks all read it.
  - What is drawn is four cloned `TerrainData` tiles, each 1,025 × 1,025. Their sample grid is exactly the height field's grid, so one height-field sample is one terrain sample. Tiles share their border samples.
  - Edits go to the clones only (base-terrain: "Play never changes the committed map").
- **Build tools.**
  - `BuildMenu` takes any `IBuildTool`, adds an entry for it and gives it a full-screen layer. `TowLiftBuildTool` is the pattern to follow:
    - a `BuildStepBar` with Confirm / Cancel
    - previews kept outside the session
    - pointer reading that tells taps from drags
    - `BuildPointer.Claimed`, so the camera leaves a drag alone
  - The camera zooms on the wheel in `CameraInput`, and nothing can claim the wheel yet.
- **Removing cover.** `BaseMapLoader.RemoveTrees` removes trees by cover index but skips boulders and outcrops. `GameSession` keeps the removed-tree set that the tow solver reads.
- **What can block a flatten.**
  - Built lifts live in `GameSession.Lifts`; each lift knows its stations and towers.
  - The only buildings in a game today are the map's shacks (`MapCover.Shacks`).
  - The play area is `PlayArea.Current`.

## Goals / Non-Goals

**Goals:**
- Put the flatten maths in plain C# in `Mogul.Simulation`, tested in edit mode without a scene.
- Use one apply path that updates the height field, the terrain tiles and the cover together, so they can never disagree.
- Shape the terrain editor so that later options (raise, lower, smooth, regrade) plug into the same tool, mask and preview.
- Keep the preview cheap enough to refresh while the mask follows the pointer.

**Non-Goals:**
- Undo or history of edits. Confirm-before-apply is the safety net.
- Repainting the terrain textures (splat) on flattened ground. The ground keeps its layers; a "graded ground" layer can follow with the slope creator.
- Saving edits. There was no save system when this change was made; game-save-game now saves edits as height differences (see Decision 8).
- Pricing (proposal: free for now) and any change to the `game-player-hud` build row.
- Rotated masks. The camera heading is limited to north ± 20° at the start, so an axis-aligned square already reads as square on screen.

## Decisions

### 1. Pure `TerrainFlatten` in `Mogul.Simulation.Terrain.Editing`

`TerrainFlatten.Plan(HeightField field, float2 centre, float side, FlattenLimits limits)` returns a `FlattenPlan`:
- the grid rectangle it touches (square plus band, in sample indices)
- the new heights for that rectangle
- the flat height
- the cut and fill volumes
- the deepest change

It never writes to the field. `FlattenPlan.ApplyTo(HeightField)` writes the rectangle.

- **Snapping.** The centre snaps to the nearest sample and the side to whole 2 m cells. The square is then exactly whole samples, and "inside the square" has a crisp meaning for the flatness check.
- **Flat height.** The flat height *h* is the mean of the original samples inside the square.
- **Blend band.** For a sample at distance *d* outside the square, the new height is `lerp(h, original, smoothstep(0, w, d))`.
  - *d* is the Euclidean distance to the square, so the band's outer corners are rounded and corner ridges are avoided.
  - The band width is `w = clamp(max(side / 2, 6 m, 2.5 × deepest change), 6, 30)`.
  - Scaling with the depth keeps the band no steeper than about atan(1.5 / 2.5) ≈ 31° on top of the original slope. This is what the spec's "≤ 30° on a 15° slope" scenario checks.
  - `smoothstep` has zero slope at both ends, so there is no crease at the square's edge or the band's edge.
- **Volume.** The volume is Σ |new − original| × 4 m² over the rectangle, reported as cut and fill separately and shown as their sum.
- **Alternatives considered:**
  - A Gaussian blur of the edited region: its edges are not exact, so ground outside the band would move.
  - A linear ramp: it leaves visible creases at both ends.

### 2. Validation as a separate, injectable check

`FlattenCheck.Issues(plan, IFlattenObstacles obstacles, Func<float2, bool> inPlayArea)` returns the reasons from the spec in a fixed order: map/play area, lift, building, depth.

- `IFlattenObstacles` is implemented for the session from `LiftRegistry` (station and tower footprints, plus the line corridor as a capsule of the lift's corridor half-width) and `MapCover.Shacks` (radius `MapTowTerrain.ShackRadius`).
- Play area: every corner of the band's bounding box and the square's centre must be inside `PlayArea.Current`. The areas are rectangles or near-convex polygons, so the corners are enough. A finer test can replace this without a spec change.
- The depth limit (8 m) and the size range sit in a `FlattenLimits` struct with defaults. A `TerrainEditorSettings` asset holds them, so they can be tuned like the camera settings.

### 3. Applying: `GameSession.Flatten` plus one presenter

`GameSession.Flatten(FlattenPlan plan)`:
1. checks the plan again
2. writes the height field
3. adds the trees and rocks in the affected area to the removed sets
4. raises `TerrainEdited(RectInt region)` and `TreesCleared(int[])`, plus a new `RocksCleared(int[])`

A `TerrainEditPresenter` in `Mogul.Presentation` listens and does the drawing side:
- For each tile the region overlaps, it converts the rectangle to tile-local samples. Shared border samples are written in both tiles, which is what keeps the seam closed.
- It calls `TerrainData.SetHeightsDelayLOD` with normalised heights, then `SyncHeightmap()` once per tile.
- It calls `BaseMapLoader.RemoveTrees` and a new `RemoveRocks`. Both grow out of one cover-removal method over all tree instances, so rocks can be removed too.

Keeping the presenter separate from the tool means anything that later edits terrain (the slope creator, scripted events) uses the same path.

- **Alternative considered:** the tool writing the tiles itself. It would duplicate the work for the next editing tool.

### 4. Preview: one deformable mesh, not the terrain

The preview is a small mesh (`FlattenPreview`) built from the plan's new heights over the affected rectangle: at most (80 + 2 × 30) / 2 + 1 = 71 samples per side. It is drawn slightly above the terrain with a translucent "graded" material and an outline for the square and the band.

- **Valid and invalid styles.** A valid mask has a solid outline; an invalid one has a dashed outline and a hatch pattern. Colour is not the only signal.
- **Trees and rocks that will go** are drawn by `TerrainTreeRenderer` with a highlight tint and a small marker. The renderer gets a "highlight these cover indices" hook.
- **The unpinned mask** draws only the outline: the square and band, draped on the current ground. It costs no `Plan`, so following the pointer stays cheap. The full plan is computed only when the mask is pinned, resized while pinned, or moved while pinned.
- **Alternative considered:** temporarily writing the terrain and reverting on Cancel. A crash or a missed revert would leave the world edited, and it breaks the tow tool's "previews never touch the session" rule.

### 5. Tool: `TerrainEditorTool` with options

`TerrainEditorTool : MonoBehaviour, IBuildTool` (id `terrain`, label "Terrain") lives in `Mogul.Tools.Terrain`. It owns:
- the options bar (UXML, a radio-style row: one entry, Flatten surface, selected)
- the Close button
- the size control (Smaller / size label / Larger)
- the step bar

Each option is an `ITerrainEditOption` with `Begin`, `End`, `OnPointer…`, `OnResize` and `Confirm`. Flatten surface is the first implementation, so the next option is a new class plus an options-bar entry.

- **States:** `Idle → Following` (unpinned) `→ Pinned`.
  - Confirm: Pinned → Following.
  - Cancel and Escape: Pinned → Following.
  - Escape when Following: closes the tool.
  - Close in any state: closes the tool.
- **Pointer handling** copies the tow tool: tap slop of 10 reference px, a press over UI is ignored, a drag that starts on the pinned square moves it and sets `BuildPointer.Claimed`, and any other drag is left to the camera.
- **Staying open after Confirm** fits the spec's "keep the editor open". The build-menu rule that the Build button returns when a tool ends still holds, because the tool ends on Close.

### 6. Claiming the wheel

`CameraInput` gets `ScrollClaimed` (static, reset on domain reload, like `PointerClaimed`), exposed as `BuildPointer.ScrollClaimed`.

- When it is set, `CameraInput` skips its wheel zoom but leaves pinch and the on-screen buttons alone.
- The flatten option sets it in `Begin` and clears it in `End`, so the wheel is never left claimed after the tool closes.
- The tool reads the wheel from the same input action (`camera.Zoom`), so platform delta handling (±1 or ±120 per notch) stays in one place.
- **Alternative considered:** Ctrl+wheel for the mask. It is hard to discover and not what was asked.

### 7. Size steps

The size list is 4, 6 … 20 (2 m steps), then 24, 28 … 80 (4 m steps): 24 sizes in all. A wheel notch moves one entry. Accumulated deltas are used, so a high-resolution wheel needs a full notch before it steps. `[` / `]` and the buttons move one entry as well.

### 8. Edits are recorded as operations

`GameSession` keeps a list of applied `FlattenOperation` (centre, side). The planned heights are not stored.

**Superseded by game-save-game (design §4): saves store height differences.** The save system stores the ground as the 64 × 64-sample blocks that differ from the base map, as int16 centimetre differences, and loading applies those blocks instead of replaying the list. Simulator.md asks for the full state, and an operation list would grow without limit as the player keeps reshaping. To make the differences exact, `GameSession.Flatten` rounds the edited samples to whole centimetres from the base map after `FlattenPlan.ApplyTo`. The operation list is still kept and saved, for the record.

## Risks / Trade-offs

- **[`SyncHeightmap` cost on large edits]** The largest edit is 141 × 141 samples, roughly 20,000 heights, across up to four tiles. `SetHeightsDelayLOD` plus one `SyncHeightmap` per tile should stay in the low milliseconds. → Measure the largest flatten across a four-tile corner in the profiling task. If it is over 8 ms, move `SyncHeightmap` to the next frame.
- **[Height precision]** The tiles store 16-bit heights over 1,700 m (about 0.026 m per step). → The spec's flatness tolerance is 0.05 m, and edit-mode tests check the height field while play-mode tests check the tiles with that tolerance.
- **[Snow and shader readings of steepness]** Snow and rock textures come from the terrain material, which reads the drawn normals, so they follow the new ground by themselves. Splat layers do not change. → A flattened rock face keeps a rock texture until the graded-ground layer arrives (Non-Goals).
- **[Lifts on edited ground]** A flatten is blocked when it touches a lift, so existing lifts never need re-seating. → The obstacle check uses the lift's full corridor, not only its stations.
- **[Build row in `game-player-hud`]** That change fixes the categories. → The proposal flags the coordination. Until it is applied, the Terrain entry comes from `BuildMenu.Register` like Lifts.
- **[Play-area check by corners]** A strongly concave area could let a band corner pass while an edge pokes out. → The placeholder areas are rectangles. A sampled-outline check can replace it later without a spec change.

## Open Questions

- Should the "graded ground" texture be painted under flattened ground now or with the slope creator? This doesn't affect this change's specs or tasks; it is a later visual pass.
