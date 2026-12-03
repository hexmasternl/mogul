# Design

## Context

The Unity 6.6 project from `game-engine-scaffolding` has a `Game` scene that holds only UI, and the assemblies `Mogul.Simulation` (plain C#, Unity.Mathematics, Collections and Burst only), `Mogul.Presentation`, `Mogul.UI`, `Mogul.Tools` and `Mogul.Editor`. URP 17.6, Splines 2.9.2 and the Terrain module are installed. Shader Graph comes with URP. `.gitattributes` puts images, FBX and `.blend` files in LFS, but not `*.asset` or `*.bytes`.

Constraints from `docs/engine.md`: the simulation must not depend on Unity scene objects (§6), it must be deterministic and use seeded randomness, terrain uses Unity Terrain split into tiles (§7), and terrain, trees and buildings get a budget of 4 ms per frame (§10). Art direction (`design-system/mogul-design.md`): low-to-mid poly, a shared palette, snow shaded from white to `sky`, and LODs with impostors in the distance.

The user's choices for this change: heights are measured from the valley (valley floor at 1,200 m, summit at 2,800 m, treeline at 2,200 m), the map is made by a seeded editor generator whose output is committed, and the map is 4 × 4 km. The requirements are in `specs/base-terrain`, `specs/terrain-cover` and `specs/snow-cover`.

## Goals / Non-Goals

**Goals:**
- A generator whose output is checked by tests against the spec numbers, so that tuning the look can never quietly break a rule.
- A height field that the simulation can read without Unity Terrain, because slopes, piste colours and weather by altitude will need it.
- One snow-coverage formula, shared by the terrain shader, the building shader and the tests.

**Non-Goals:**
- Runtime terrain editing tools (the slope creator), or saving terrain edits.
- A per-cell snowpack simulation. This change keeps a single global "new snow" value. The weather change replaces the placeholder that drives it.
- Streaming or more than one map.

## Decisions

### 1. Coordinates and tiles

The world's X and Z run from 0 to 4,096 m, with south at Z = 0. The valley lies along the south side and the mountain rises to the north. The summit is at roughly (2,300, 3,300). **Altitude = world Y + 1,200 m**, so the valley floor sits near Y = 0. The `MapAltitude` constants in `Mogul.Simulation` hold this offset, and nothing else hard-codes 1,200.

The map is **2 × 2 Unity Terrain tiles** of 2,048 m each. Each tile has a 1,025² heightmap (2 m spacing), a 1,024² alphamap and a height range of 1,700 m. The tile base is at Y = −50, which covers altitudes 1,150–2,850 m. The tiles are set as neighbours and use instanced drawing.
*Why:* 2 m spacing is fine enough for 30 m steepness checks and road cuts. Four tiles keep each `TerrainData` small enough to load and clone quickly, as engine.md §7 asks.
*Alternative:* one 4,097² tile. Rejected, because it is one 32 MB heightmap, culls poorly, and goes against engine.md.

### 2. Generation is pure C#, written to assets by an editor window

`Mogul.Simulation/Terrain/Generation/` holds the generator as plain C#: float grids, Unity.Mathematics noise and `Random`, and ordered loops, with no UnityEngine objects. It takes a `BaseMapSettings` (seed and parameters) and returns a `GeneratedMap`: the height grid, the masks, the object lists, and the road and path polylines. Grids can use Burst jobs where speed matters. Every job writes to its own cells, so the result does not depend on thread order.

`Mogul.Editor/Maps/BaseMapGeneratorWindow` (**Mogul ▸ Generate base terrain**) runs the generator. It shows the audit report (decision 8) and writes the assets (decision 6). It refuses to write if the audit fails, unless the developer overrides that explicitly.
*Why:* the same code can then run in edit-mode tests at low resolution, the rules are checked outside Unity, and it obeys the assembly boundaries.
*Alternative:* sculpting by hand, or generating in Blender. Rejected by the user's choice, and neither can be tested against the spec.

### 3. Generation pipeline

The generator runs these passes in order, each on the 2,049² global grid:

1. **Macro shape.** A flat valley band along the south edge, about 560 m deep (its edge wobbles gently), between 300 m side margins. Then the apron, a 5° ramp that levels off after about 350 m. Then the mountain: a smooth union of three cone-shaped elements (the main peak, an east arm and a west arm) that enclose bowls. The profile `(1 − t)^e` is concave: gentle at the foot and steep near the top. Side ridges, 700 m wide, rise along the east, west and north edges above the apron, so the map does not end in a cut.
2. **Detail.** Domain-warped ridged fBm noise plus broad rolling noise. Its amplitude is scaled by height above the valley: none on the valley floor, little on the apron, the most near the summit.
3. **Rock bands.** A cliff mask (thresholded noise, starting at about 1,950 m and full above 2,150 m) applies a terrace step function, which creates rock walls with drops of at least 80 m.
4. **Thermal erosion.** A few passes settle slopes steeper than about 38° outside the cliff mask, so the slopes look settled.
5. **Summit normalisation.** The rise above the valley is rescaled so the highest point is exactly 2,800 m. It runs before the fix-ups, so it cannot tilt the apron or the corridor.
6. **Valley and apron fix-up.** The valley is set to 1,200 m with no more than ±1 m of undulation. The first 320 m of the apron are set to the pure ramp, then blended back into the mountain over the next 320 m. Both are feathered into the side margins.
7. **Easy corridor.** A least-cost search runs from the apron to the first mountain cell at 2,245 m or higher. It uses Dijkstra over an 8 m planning grid with 16 headings and a turn penalty, so it prefers long traverses to tight zig-zags. The route is simplified, smoothed, and given a profile of at most 19°. Hairpins get near-level landings, so the two legs of a hairpin never sit at very different heights side by side. The route is then carved as a bench that is level across, 72 m wide, blending back over 55 m. This makes "An easy way down exists" true by construction, not by luck.
8. **Service road.** The same heading-aware Dijkstra runs on a 24 m planning grid, from the valley edge at x = 2,650 m to the first mountain cell at 2,240 m or higher that is 12° or flatter. The road may cross ground up to 50° (it cuts its own bench) but never rock bands or the easy corridor. Steps are costed by gradient (10% soft, 35% hard), with a turn penalty and at most 90° of turn per step, so every hairpin takes a full sideways step. The route is resampled, smoothed, and profiled to at most 11.5% with near-level hairpin landings. It is then carved level across its 5.5 m width (wider at coarse test resolutions so the centre line stays on the level part), with 6 m embankments, while keeping the corridor locked. On the default seed it is about 13.5 km long and reaches 2,246 m, with no 20 m stretch steeper than 11.8% at 8 m.
9. **Shack sites and the branch.** These sites are on an 8 m grid. A mountain hut stands beside the top of the road. A mid-mountain hut (1,650–2,150 m, 60–350 m from the road) is reached by a road branch. The branch joins the road only on a straight stretch with no other leg within 40 m and no hairpin within 60 m. Elsewhere it keeps clear of the road and its embankments. It is profiled at 85% of the road limit, and only the road's level surface is locked, so the branch cuts through the embankment where it joins. A branch that still comes out steeper than 12% is undone, and the next site is tried. Two forest shacks (1,450–2,200 m, at least 80 m from the road and 400 m apart) are reached by paths. Shacks below 1,800 m are hay barns. Every shack gets a levelled pad (9 m level, 12 m blend) once the road and branch are carved, and the pads leave the road surface untouched.
10. **Paths.** Dijkstra on the 8 m grid with a soft limit of 25% and a hard limit of 70%, plus a turn penalty that favours long legs. Paths run from the apron to the first forest shack, from the nearest road to the second, and from the road top to a viewpoint at 2,350 m or higher. They are 2 m wide, lightly smoothed, and stop 9 m short of a shack door. Paths are not carved; they only mark the ground for the `Packed` layer.
11. **Steepness grid.** Fall-line steepness over 30 m for every height sample (`GeneratedMap.Steepness`, read bilinearly with `GeneratedMap.SteepnessAt`). It drives the splat and the object densities. The exclusion checks for objects use the exact `HeightField.SteepnessAt` instead, which is the same measure the runtime query and the audit use, so a coarse grid cannot let an object onto ground steeper than 40°.
12. **Masks and splat.** There are four terrain layers, which fit one splat texture and so one shader pass. Each height sample stores four weights that sum to 255:
    - `Snow`: whatever the other layers leave.
    - `Rock`: mixed in from 35°, full at 40°.
    - `Meadow`: frozen grass and earth. Full on the valley floor, fading out over the apron. The patchy valley snow is drawn on top of it by the snow shader (§9).
    - `Packed`: the road's level surface, plus paths drawn at least one sample wide.
13. **Objects.** Each kind is placed on its own jittered grid. Jitter is kept to ±35–40% of a cell, so the spacing is never less than about 30% of a cell, like a Poisson disc but cheaper and fully deterministic. The points are then thinned by density and by the exclusions. Every object stays off the valley, the apron, roads, paths and ground steeper than 38°, and off the area around shacks (11 m from their centre: a 5 m half-size plus the spec's 6 m).
    - **Trees:** a 9.5 m grid. Stand noise is thresholded at the quantile that puts 70% of the map in stands; the rest are clearings. Density is 85% inside stands. It fades from 1,900 m to a noisy treeline 0–90 m below 2,200 m, so the edge is ragged and nothing stands above 2,200 m. Kinds depend on altitude, with patch noise so they cluster: mostly spruce low down, pine in the middle, larch near the treeline. The default seed gives about 51,500 trees: 51% spruce, 34% pine, 15% larch.
    - **Boulders:** an 18 m grid. Density is 4% below 2,000 m, rising to 30% above 2,400 m, and higher on steep ground. Boulders keep 3 m from trees. About 1,900 on the default seed.
    - **Outcrops:** a 30 m grid. They stand on ground of 38° or less that has a rock wall (≥ 48°) within 15 m, so they sit along cliff edges and feet. About 70 on the default seed.

### 4. Trees and rocks are terrain tree instances; shacks are prefabs

Trees, boulders and outcrops are all **terrain tree prototypes**: LODGroup prefabs, instanced by Terrain, with random Y rotation and scale. Shacks (fewer than 10) are prefab instances under the map root. Roads and paths exist only as splat and heights, and their polylines are stored for later systems.
*Why:* Terrain already draws, culls and LODs tree instances. Removing an object by index is exactly what the slope creator needs for rocks as well as trees (slopes.md §2).
*Alternative:* a custom GPU-instanced renderer for rocks, which engine.md §7 lists. It is deferred: rocks count only a few thousand, and Terrain trees are cheaper to build now. engine.md §7 is updated to match.
*Changed during profiling (task 9.1):* the instances stay in the terrain, but Terrain no longer **draws** them. Unity's terrain tree renderer handles LODGroup prototypes one instance at a time, which cost about 19 ms of CPU and 9 ms of GPU per frame for the base map's 54,644 trees and rocks. `TerrainTreeRenderer` (created by the loader) turns `drawTreesAndFoliage` off, buckets the instances in 256 m cells for frustum culling, picks each instance's LOD from its prefab's LODGroup the way Unity does, and draws every prototype, LOD and sub-mesh with `Graphics.RenderMeshInstanced`. It rebuilds its draw lists only when the camera moves or after `Refresh()`, which the slope creator will call after it removes instances. Only LOD0 and LOD1 cast shadows.

### 5. The height field the simulation can read

The generator also writes `BaseHeights.bytes`: the 2,049² grid as raw little-endian `ushort` values, scaled to 1,150–2,850 m (resolution about 2.6 cm), with a small header holding the size, spacing, altitude range and generator version. `Mogul.Simulation/Terrain/HeightField` loads it from a `byte[]` and offers `AltitudeAt(x, z)` (bilinear) and `SteepnessAt(x, z)` (30 m fall line). The presentation passes it the bytes from a `TextAsset`.
*Why:* the simulation must not touch `TerrainData`. engine.md §7 already says terrain edits are saved on top of "the map's original heightmap", and this file is that heightmap.
*Alternative:* reading heights from the cloned `TerrainData` at runtime. Rejected, because it ties the simulation to the scene.

### 6. Committed assets and LFS

Everything goes under `game/Assets/Mogul/Content/Maps/Base/`:
- `BaseMapSettings.asset`: the seed and parameters, small, in text.
- `BaseMap.asset`: a `BaseMapDefinition` ScriptableObject with the settings hash, generator version, tile references, valley, apron and corridor polygons, road and path polylines, shack placements and audit results.
- `Tile_0_0.asset` … `Tile_1_1.asset`: the `TerrainData` tiles.
- `BaseHeights.bytes`.
- `SnowMask.png`: 1,024², R = snow susceptibility, G = base cover, B = rock blocker. See decision 9.
- `Backdrop.asset`: a low-poly ring of distant ridges, 8 km out, with no collider.

`.gitattributes` gets `game/Assets/Mogul/Content/Maps/**/Tile_*.asset`, `*.bytes` and `Backdrop.asset` as LFS (binary, no merge). Regenerating replaces them all together. Expected size is 30–60 MB.

### 7. Loading: every game gets a clone

`Mogul.Presentation/Terrain/BaseMapLoader` sits in the `Game` scene and references `BaseMap.asset`. On `Awake` it does the following:
1. It clones each tile with `Object.Instantiate(terrainData)` and creates the `Terrain` objects from the clones.
2. It sets the neighbours.
3. It instantiates the shacks and the backdrop.
4. It builds the `HeightField`.
5. It sets the snow globals (decision 9).

The committed assets are never handed to a live `Terrain`.
*Why:* in the editor, a `Terrain` that uses the asset directly writes edits back to disk during Play mode. Cloning makes the spec's "Play never changes the committed map" true in the editor too. A play-mode test checks it with a hash of the asset before and after.
*Trade-off:* cloning four tiles takes memory and some load time. The target is under 1.5 s on the reference laptop. It is measured in the profiling task.

### 8. One audit, used by the window and by the tests

`Mogul.Simulation/Terrain/Generation/MapAudit` computes every number the specs state from a `GeneratedMap` or a `HeightField` with its object lists:
- summit altitude
- valley area and flatness
- apron run
- the steepness band shares
- the steepness share above and below the treeline
- the largest cliff drop
- the corridor route
- forest share and density by band
- the share of each tree kind
- exclusion violations
- rock density by band
- road gradient and highest altitude
- path count and endpoints
- shack count and placement

As built, the object lists travel as one `MapCover` (tracks, shacks, viewpoints, trees and rocks). `GeneratedMap` owns one, and `BaseMap.asset` will store the same data. `MapAudit.Run(AuditSamples, MapCover)` returns all 23 checks: 10 for the landform and 13 for the cover. `RunLandform` runs the landform checks alone. Three rules are measured more precisely than listed above:
- A sample counts as forest when a tree stands within 10 m of it.
- "Within 6 m of a shack" means within 11 m of the shack's centre, which allows 5 m for the building itself.
- The road check also covers its width, its start at the valley edge, a cross-fall of 3° or less, and a branch that ends at a shack.

The generator window shows the report. An edit-mode test runs the audit on the **committed** map (bytes plus `BaseMap.asset` data), so a committed map that breaks the spec fails CI. A second set of tests runs the generator at 8 m resolution, to check determinism and the rules quickly.

### 9. One snow-coverage formula

Snow is shown where `coverage(p) > 0.5`, with a soft edge. Coverage is defined as:

```
c(p)  = saturate(base(p) + (1 − base(p)) · newSnowCm / 10)   // 10 cm → fully covered
cov   = smoothstep(s(p) − e, s(p) + e, c(p)) · (1 − rock(p))
```

- `s` is a **susceptibility** noise, histogram-equalised over the valley so that it is spread evenly. Because of that, the share of the valley showing snow equals `c`. Patches grow and join smoothly as `newSnowCm` rises, with no jumps.
- `base` is 0.45 on the valley floor (a standing share of 30–60%, inside the spec's limits), 1.0 on the mountain, and in between on the apron.
- `rock` is 1 where the ground is steeper than 40°.
- Road and path splat is covered by fresh snow by the same `c`.
- As built, `s` and the object noise are remapped from 0–1 into [e, 1 − e] (e = 0.05), so a level of 1 covers everything fully. The standing valley share is then 44%. `rock` has a 1° soft edge below 40°.

For objects, the shader `Mogul/SnowLit` uses `roof = smoothstep(0.55, 0.75, normalWS.y)` together with `c_obj = saturate(_BaseSnow + (1 − _BaseSnow) · newSnowCm / 5)` and a world-space noise threshold. Roofs therefore fill up by 5 cm, and walls (normal.y ≈ 0) never get snow. Shacks use `_BaseSnow` = 0.5.

The formula lives in one HLSL include, `MogulSnow.hlsl`, used by both shaders, and in `Mogul.Simulation/Snow/SnowCoverage` (C#). Edit-mode tests check the spec's thresholds against the C# version. A play-mode test renders a small patch with known inputs and reads back the pixels to confirm that the HLSL matches.

Global shader properties: `_MogulNewSnowCm`, `_MogulSnowMask` (texture) and `_MogulSnowMaskBounds`. The snow colours (`snow` white, `sky` shade) are taken from the design tokens and are not hard-coded.

`Mogul/SnowLit` as built is the URP Lit graph with two properties, `_BaseColor` (main colour) and `_BaseSnow` (default 0.5, the shack value). The `MogulObjectSnow` Custom Function sits in front of BaseColor. Its world-space noise is a hash per 1/3 m cell, so it is spread evenly and the covered share of a roof follows `SnowCoverage` exactly. A play-mode test confirms that share within 5% at 0, 2, 5 and 10 cm, and that walls stay clear.

As built: the colours are globals, `_MogulSnowColour` and `_MogulSnowShadeColour`, so that the terrain and every `SnowLit` material share them. The snow presenter sets them from the tokens. Until a colour is set (alpha 0), the include falls back to the token values. Without a mask (bounds of zero size), the whole map counts as snowed-in mountain. In `Mogul/Terrain`, the `MogulTerrainSnow` Custom Function sits between the template's blended base colour and the BaseColor output. It takes the absolute world position and the world normal. The albedo moves from `snow` towards `sky` with less sunlight and on north-facing (+Z) slopes, and URP's lighting then shades the result as usual.

### 10. Terrain shader: try Shader Graph first, fall back to HLSL

The terrain needs URP's terrain lighting with four layers plus the snow overlay. The first task is a spike: build it with Shader Graph's terrain material support in URP 17.6 (if it is available). If that cannot sample the four layers plus the snow mask while keeping instancing, the fallback is to copy URP's `TerrainLit` shader into `Mogul/Presentation/Shaders/` and add the `MogulSnow.hlsl` call in the albedo step. `Mogul/SnowLit` is a Shader Graph Lit graph with a Custom Function node that calls the same include.
*Why:* Shader Graph is easier to maintain, and the HLSL copy is a known way that works. Deciding it in a spike avoids guessing.

**Spike outcome: Shader Graph.** URP 17.6 has a Terrain Lit sub-target (`UniversalTerrainLitSubTarget`) and ships the graph template "Terrain Standard 4 Layers URP". `Mogul/Presentation/Shaders/Terrain.shadergraph` is that template with its path set to `Mogul`, so the shader is named `Mogul/Terrain`. It imports cleanly. A play-mode test (`TerrainShaderTests`) renders a test terrain with `drawInstanced` on and one layer per quadrant, and all four layers come through. The template already contains a Custom Function node (its normal fix-up), which shows that the terrain target takes file-based custom functions. The snow overlay therefore goes in as a Custom Function that calls `MogulSnow.hlsl`, and the snow mask is a global texture sampled inside that include. The HLSL fallback is not needed.

### 11. Snowfall input, placeholder and accumulation

`Mogul.Simulation/Snow/`:
- `ISnowfallSource { float RateCmPerHour { get; } }`
- `SnowAccumulator`: holds `NewSnowCm`, with `Advance(gameHours, rate)` and `Reset()`.
- `PlaceholderSnowfallSource`: a settable rate, 0 at the start.

`Mogul.Presentation/Weather/SnowPresenter` advances the accumulator each frame by placeholder game time, at **1 game hour per 6 real seconds**, so that 2 cm/h makes the valley white in about 30 s of testing. It then pushes `_MogulNewSnowCm` and drives the falling-snow particles. The clock change will replace the placeholder time with simulation steps. The accumulator does not change.

Falling snow is one `ParticleSystem` that follows the camera. It fills a 60 × 40 × 60 m box in world simulation space. Its emission scales with the rate, from 0 up to about 4,000 particles per second at 4 cm/h. Each particle lives at most 4 s, so the snow has fully faded within 5 s after the emission stops.

### 12. Overview view and lighting

The `Game` scene gets a `World` root holding the following:
- `BaseMapLoader`.
- One directional light: a fixed afternoon sun from the south-west at 25° elevation, warm white, with three shadow cascades and a shadow distance of 1,500 m on Medium.
- A procedural gradient sky.
- Linear distance fog in `sky` blue.
- A **fixed overview camera** at about (2,048, Y for 1,450 m, −300), looking north, so the valley is in front and the summit is in view.

The camera-rig change replaces this camera. No new code depends on it.

### 13. Blender assets via the Blender MCP server

Models are made in Blender through the MCP server (`execute_blender_code`, checked with `look`). The scale is 1 unit = 1 m, with real sizes.

| Asset | Variants | Triangles (LOD0 / LOD1 / impostor) |
| --- | --- | --- |
| Spruce, snow-laden | 3 | ≤ 1,500 / ≤ 500 / 4 (crossed quads) |
| Pine, snow-laden | 3 | ≤ 1,500 / ≤ 500 / 4 |
| Larch, bare with snow | 2 | ≤ 1,200 / ≤ 400 / 4 |
| Boulder | 4 | ≤ 400 / ≤ 120 |
| Rock outcrop | 2 | ≤ 1,500 / ≤ 400 |
| Mountain hut, hay barn | 1 each | ≤ 3,000 / ≤ 800 |

- **Materials:** all models share one 256² palette atlas, `MogulPalette.png`, with swatches for snow, pine, bark, rock, timber and slate. The snow on trees is baked into the model's palette UVs. Hut and barn roofs use `Mogul/SnowLit`.
- **Palette as built:** 8 × 8 swatches of 32 px, filled from the bottom-left. Unused cells are magenta, so that a wrong UV shows up. `snow` (#ffffff) and `snow-shade` (#9cc8ee) are the design tokens `snow` and `sky`. The other swatches are art colours chosen to sit with the tokens: `pine` #2e4a3a, `pine-light` #3f6b4f, `bark` #5a3d2b, `larch-twig` #7a6550, `rock` #6e6a68, `rock-dark` #4a4746, `timber` #8a5a32, `timber-dark` #5e3b1e, `slate` #3d4a57, `steel` #8a96a3, `hay` #c8a45a, `window` #f5b942 (token `gold`), `lichen` #8e9a6a, `earth` #6b5a44, `pine-dark` #1f3329 and `bark-red` #9a5a3a (the last two were added with the trees). `mogul_blender.write_palette()` writes the PNG from the `COLOURS` table. The user reviews these together with the first model renders.
- **Conventions as built:** `art/blender/mogul_blender.py` holds the swatch table and the helpers `paint` (UVs to a swatch), `palette_material` and `export_fbx`. Its docstring states the rules: metres, pivot at ground level, `<Asset>_LOD<n>` meshes under an empty, and FBX with Y up and -Z forward. `Mogul.Editor/Import/ModelImport` imports everything under `Content/Models/` at scale 1 with no cameras or lights, and remaps the `MogulPalette` material to the shared `Content/Materials/MogulPalette.mat` (URP Lit). It also keeps the palette texture point-filtered and uncompressed. An edit-mode test imports `Models/Test/PaletteCube.fbx` and checks that it is 1 m on every axis, stands on its pivot and uses the shared material.
- **Trees as built:** `art/blender/trees.py` builds every tree from a fixed seed and a few shape settings, so the set can be rebuilt exactly. The first set of 2/2/1 looked too much alike. At the user's request it became 3/3/2 with more detail:
  - Spruce_A is tall and slender with heavy snow, Spruce_B is broad and full to the ground, and Spruce_C is young and dense. Each is 15 tiers of drooping fronds around a dark core, with snow pillows on top and green tips and undersides.
  - Pine_A is a tall Scots pine with an umbrella crown, Pine_B has a fuller crown lower down, and Pine_C is bent by the wind at the treeline. Each has a bent trunk that turns red-brown higher up, and limbs ending in snow-topped cushions of needles.
  - Larch_A is tall and narrow, and Larch_B is old, broad and crooked. Each has drooping branches with side twigs, and a stripe of snow on the upper faces.
  - LOD0 is 950–1,180 triangles and LOD1 is 170–440. `art/blender/nature/trees_review.png` is the review render. The generator still places a species only. Presentation picks the variant per tree from a hash of its position, so the variants mix evenly.
- **Rocks as built:** `art/blender/rocks.py` builds each rock from faceted blocks. A block is the convex hull of points on a noisy superellipsoid, cut by 2–5 cleavage planes. Upward faces carry snow, and the sides show rock, dark rock and a little lichen in noise patches.
  - Boulder_A is rounded granite (2.6 m), Boulder_B a split block (2.2 m), Boulder_C a flat tilted slab (3.4 × 1 m), and Boulder_D one stone with two smaller ones. Each is 350–380 / 80–120 triangles.
  - Outcrop_A is a crag of five standing blocks (6.9 m), and Outcrop_B a ledge of six stepped slabs (12 m wide). Each is 1,140–1,350 / 320–330 triangles.
  - Boulders sink 0.15–0.25 m and outcrops 0.7–0.9 m below the pivot (1.5–1.8 m at the lowest block), so they sit on slopes without a gap.
  - Rocks have no impostor: `ModelImport` gives two-LOD models the hand-overs 5% and 0.2% of the screen height.
  - The sources are `art/blender/nature/rocks.blend` and the review render `rocks_review.png`. The prefabs sit with the trees in `Content/Prefabs/Nature/`.
- **Shacks as built:** `art/blender/buildings.py` builds the two shacks, with the source in `art/blender/buildings/shacks.blend` and the review render `shacks_review.png`. The front (door side) faces Blender −Y.
  - The MountainHut is 8.4 × 6.6 m of walls: a stone ground floor, and a log upper floor with crossed log ends. It has a slate roof at 24° with 1.1 m eaves, a front balcony, shuttered lit windows, a chimney, a bench and a stack of firewood. It is 1,828 / 160 triangles.
  - The HayBarn is 6.4 × 5.2 m of plank walls with battens, on stone piers. It has a timber roof at 30°, hay showing under the gables, and a braced double door with a ramp. It is 1,012 / 112 triangles.
  - Roof faces use a second material slot, `MogulRoofSlate` or `MogulRoofTimber`. `ModelImport` remaps these to `Content/Materials/MogulRoof*.mat`: `Mogul/SnowLit` with the palette colour as `_BaseColor` and `_BaseSnow` 0.5. The walls stay on the palette, so they never show snow.
  - Buildings hand over LODs at 6% and 0.2% of the screen height. `Mogul > Build model prefabs` builds the nature and building prefabs. A play-mode test checks that the roofs are patchy at the start and white at 5 cm, and that the walls stay clear.
- **Impostors as built:** `trees.render_impostors()` renders each LOD0 from the side, orthographic and transparent, into a 256 × 512 tile. `build_impostors()` packs the tiles into `Content/Textures/TreeImpostors.png`, 8 slots in `TREES` order, and adds a crossed-quad `<Tree>_LOD2` that uses the `MogulImpostor` material. In Unity that material is URP Unlit, alpha-clipped at 0.5 and double-sided. `ModelImport` sets the LOD hand-overs for `Models/Nature` to 15%, 2.5% and 0.2% of the screen height. `Mogul > Build nature prefabs` saves one LODGroup prefab per tree in `Content/Prefabs/Nature/`.
- **Files:** the sources go to `art/blender/` at the repository root, outside `game/` so Unity does not try to import them. They are in LFS. The FBX exports go to `game/Assets/Mogul/Content/Models/{Nature,Buildings}/`.
- **Reuse:** if Poly Haven or Poly Pizza (`search_assets`) has a CC0 model that fits the rules, it can be imported and reworked. `generate_3d` is not used, because it costs the user credits and its results do not fit the palette.

### 14. Debug snowfall controls

Development builds and the editor (`UNITY_EDITOR || DEVELOPMENT_BUILD`) get a small "Snow (debug)" panel in `Mogul.UI`, with these buttons:
- Light snow (1 cm/h)
- Heavy snow (4 cm/h)
- Stop
- Reset

All buttons are at least 44 × 44, click or tap. If `game-player-hud` has landed by then, they go into its Debug panel as a section. Otherwise they sit in a separate bottom-right toggle that later moves into that panel.

### 15. Measured performance (task 9.1)

Measured on 2 December 2026 from the fixed overview camera, at 1920 × 1080, Medium quality and vSync off.
- **Build:** made with **Mogul ▸ Build ▸ Windows profiling player** and run with `-mogulProfileOverview`. It is a Mono development build, because this machine has no IL2CPP module.
- **Machine:** Lenovo laptop, Intel Core i7-14700HX, NVIDIA RTX 1000 Ada Laptop GPU, Direct3D 12. This is not the reference laptop's integrated GPU, so the GPU numbers are a lower bound for it.

| Phase (300 frames each) | CPU frame, median / p95 | GPU frame, median / p95 |
| --- | --- | --- |
| Everything, heavy snow (14,000 flakes) | 3.38 / 4.26 ms | 2.49 / 3.45 ms |
| Snow off | 2.87 / 3.98 ms | 2.32 / 3.17 ms |
| Snow off, no trees or rocks | 1.34 / 2.28 ms | 1.27 / 2.09 ms |
| Sky and UI only (no terrain, shacks or backdrop) | 0.64 / 1.04 ms | 0.38 / 0.43 ms |

- **Terrain, trees, rocks and shacks:** about 1.9 ms GPU (snow off minus sky and UI only), within the 4 ms budget. Trees and rocks take about 1.0 ms of that. From the overview, 1,402 instances draw at LOD1, 47,522 draw as impostors, and the rest are culled.
- **Falling snow:** at 4 cm/h it costs about 0.2 ms GPU and 0.5 ms CPU.
- **Map loading:** `BaseMapLoader` takes 0.13 s. That covers cloning the four tiles, placing the shacks and the backdrop, building the 2 m height field and filling the tree renderer's cells. The whole Game scene loads in 0.23 s, against a 1.5 s budget.
- **Before the tree renderer:** with Unity's own terrain tree drawing, the same overview took 21 ms CPU and 10.1 ms GPU per frame.

## Risks / Trade-offs

- [Shader Graph terrain support in URP 17.6 may not support four layers plus a custom mask] → Spike first (decision 10). The HLSL copy of `TerrainLit` is a proven fallback. Its cost is merging changes when URP updates, so keep the change to one include call.
- [About 50,000 tree instances may exceed the 4 ms budget on integrated GPUs] → Use impostors beyond 400 m, a tree distance of 4 km, and the overview profiled in the integration task. The audit's forest minimum (40%) allows lowering density before area. If that is still not enough, lower the target number in `BaseMapSettings` and regenerate.
- [`TerrainData` in Force Text serialisation is huge and diffs badly] → LFS plus binary for the tile assets (decision 6). Nobody hand-merges them, because they are always regenerated.
- [Floating-point results may differ between CPUs, so a regenerated map may differ slightly] → The committed output is what counts. The determinism test compares two runs on the same machine. The committed-map audit checks rules, not bytes.
- [Snow-covered valley with patches may look like noise rather than drifts] → The susceptibility noise is biased by local hollows and sheltered (north-facing) spots before equalisation. This is tuned visually in the generator window's preview.
- [Blender MCP results may need several passes to look right] → Each asset has a fixed triangle budget and palette, is reviewed with `look`, and the user gets a short visual review before export.
- [The placeholder time scale (1 h per 6 s) may be taken for the real pace] → It lives in `SnowPresenter` only and is named as a placeholder there. The clock change removes it.

## Migration Plan

No existing data or saves are affected. To roll back, remove the `World` root from `Game.unity` and delete `Content/Maps/Base/`, the models, and the snow shaders. Regenerating the map later invalidates any terrain edits saved on top of it. That is not a concern until saving exists, and from then on the generator version in `BaseMap.asset` lets save loading detect it.

## Open Questions

- Exact seed and tuning values. These are picked in the generator window by look, within the audit's limits.
- Whether the backdrop ring should show the neighbouring mountains of later map expansions. It is cosmetic for now.
