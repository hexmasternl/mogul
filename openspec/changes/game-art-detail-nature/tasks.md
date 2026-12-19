## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (`detail_kit.py`, finish step, AO bake, detail atlas with free cells, `Mogul/PaletteDetail` and the snow-collecting detail variant, review set, triangle report); stop if it is not
- [x] 1.2 Add a forest frame-time test on the full base map (default camera at 40, 150, 350 m and the overview, Medium tier, day and night) recording `TerrainTreeRenderer` CPU time (rebuild and draw), GPU frame time, draw calls and triangles; run it on the current models and write the baseline to `Builds/TestResults/`
- [x] 1.3 Check whether `game-play-forest-management` has landed; if it has, include planted saplings in the frame-time test

## 2. Atlas cells and nature material

- [x] 2.1 Add the `needles`, `twigs`, `bark`, `strata` and `lichen` cells to `art/blender/detail_atlas.py` in the foundation's free cells, with alpha cutouts for needles and twigs and their real-world tile sizes in the atlas table (fold `lichen` into `strata` if the free cells run out)
- [x] 2.2 Add an alpha-clip keyword to `Mogul/PaletteDetail` (cutoff 0.5, both faces, alpha clip in the shadow pass) and the shared snow coverage from `MogulSnow.hlsl` on upward faces, plus the shrub sink offset driven by vertex colour B and `_MogulNewSnowCm`
- [x] 2.3 Create the `MogulNatureDetail` material (instanced, `_BaseColor` kept) in `ModelImport` and remap nature models to it; move rocks to the foundation's snow-collecting detail variant with no standing snow and remove `SplitRockBySwatch` and the `MogulRockSnow_*` materials once nothing uses them
- [x] 2.4 Add palette swatches the nature models need (for example `lichen-green`, `lichen-yellow`, `bark-red`) without moving existing swatches

## 3. Trees

- [x] 3.1 Rebuild spruce in `art/blender/trees.py` on `detail_kit`: branch cards per whorl on the existing `_frond` placement and seeds, `needles` mapped along each card, snow strips on the upper side, `bark` trunk; LOD1 with about a third of the cards and no strips
- [x] 3.2 Rebuild pine the same way with card clusters at the limb ends and the long-needle variant
- [x] 3.3 Rebuild larch bare: tube branches, `twigs` cards at the ends, snow strips on the main branches, `bark` trunk; no needles
- [x] 3.4 Finish and bake AO per §8.4 for every tree and LOD; set `BUDGETS` to 2,500 / 750 (spruce, pine) and 2,000 / 600 (larch) and trim cards until the report shows every tree OK
- [x] 3.5 Re-render the impostor tiles from the new LOD0s and rebuild `TreeImpostors.png` and the LOD2 quads (8 slots, same order, 4 triangles each)
- [x] 3.6 Export the 8 tree FBX files over the existing ones and check the UVs, `AO` colour, LOD heights and material remap after import

## 4. Rocks

- [x] 4.1 Rebuild the 4 boulders and 2 outcrops in `art/blender/rocks.py` with the same layouts and seeds, more cleavage cuts at LOD0 and 3–6 cm bevels on fracture edges
- [x] 4.2 Tag faces with `strata` along each rock's bedding plane, `lichen` patches on 10–25 % of side faces, keep the dark-rock patches; finish and bake AO with ground weathering
- [x] 4.3 Set budgets to 800 / 240 (boulder) and 2,500 / 750 (outcrop), trim to fit, export over the existing FBX files

## 5. Small cover

- [x] 5.1 Write `art/blender/nature/small_cover.py`: shrubs (dwarf mountain pine, juniper, alpine rose) from `twigs` and `needles` cards with vertex colour B marking shrub vertices for the sink, and 2 fallen logs (bark tube with `logends` caps, a broken branch stub, snow on top); LOD0 / LOD1 within 300 / 90 and 400 / 120; export to `Content/Models/Nature/`
- [x] 5.2 Add the small-cover LOD heights (culled at a screen height of about 0.01) and prefabs in `ModelImport` / the nature prefab build
- [x] 5.3 Add `ObjectPasses.SmallCover` on its own RNG channel: items at forest edges and in clearings bound to a host tree or rock index, shrubs among boulders above the treeline, logs only below 2,000 m, excluded from the valley floor, apron, roads, paths and 6 m around shacks
- [x] 5.4 Write and load the committed small-cover list (`SmallCover.bytes` next to `BaseHeights.bytes`) through `BaseMapWriter`, `BaseMapDefinition` and `BaseMapLoader`; regenerate the base map and check with `MapAudit` that trees and rocks are unchanged
- [x] 5.5 Draw small cover in `TerrainTreeRenderer` as extra prototypes in the same cells; hide items whose host was removed or that lie in slope outlines, building footprints, lift corridors or flattened areas, recomputed on load and on each cover-removal event only; tint items with a highlighted host

## 6. Tests and measurement

- [x] 6.1 Model tests: every nature model and LOD within its budget, nature uses only the shared nature, rock-detail and impostor materials, impostor 4 triangles per tree
- [x] 6.2 Base-map tests: trees and rocks identical with and without the small-cover pass; small cover never on excluded ground; same small cover in two new games
- [x] 6.3 Small-cover tests: placement validity and quotes unchanged by small cover; after building a slope, a building, a lift and a flatten over small cover none shows inside them or next to a removed host, also after save and load
- [x] 6.4 Snow tests: tree branch tops gain coverage at 5 cm of new snow and return to standing snow on reset; shrubs hidden at 30 cm; logs and rocks collect snow on top
- [x] 6.5 Check the clearing highlight still tints trees, rocks and their small cover in the terrain editor, lift and slope previews
- [x] 6.6 Run the forest frame-time test day and night, compare with the 1.2 baseline, and apply design Decision 7's levers in order if the 4 ms budget breaks; record the numbers

## 7. Review and docs

- [x] 7.1 Render the §8.10 review set: each tree, rock and small-cover model close up (old and new, standing and Heavy new snow), a forest edge and a rock field from the game camera at 40 / 150 / 350 m with the true-pixel crop, the LOD0 → impostor transition, and a night view at 21:00 with nothing lit
- [ ] 7.2 Update `docs/engine.md` "Trees and rocks" (nature material, alpha clip, small cover, measurements) and `docs/look-and-feel.md` §5 and §7.12 (rock, shrub and log budgets, small-cover kinds)
- [ ] 7.3 Run the terrain editor, slope creator, lift build and snow play tests and fix regressions
