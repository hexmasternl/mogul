# Tasks

## 1. Blender kit and finish

- [x] 1.1 Add `art/blender/detail_kit.py` with the §8.2 helpers (`gbox`, `cbox`, `beam`, `tube`, `loft`, `wall` with openings and 18 cm reveals, `window`, `door`, `lantern`, `snow_roll`, `roof_cap`, `icicles`, `bank`) writing a per-face `(swatch, kind)` tag, ported from the pilot with its measures as defaults (design D6); verify by running it headless in Blender 5.2 on a test bmesh and checking every face carries a valid swatch and kind.
- [x] 1.2 Add the `props` submodule (ski rack with skis and poles, bench, sledge, firewood stack, wheelie bins, house number, door mat, flower box with fir sprigs) with the §8.7 measures; verify each prop's bounding box against §8.7 in a headless script.
- [x] 1.3 Add `finish`, `split_snow` and the kind table to `art/blender/mogul_blender.py`: UV0 on the swatch, UV1 `Detail` planar in metres by dominant axis, the `AO` colour (R = 1, G = kind index) and one `MogulDetail_<kind>` material per kind with the §8.3 procedural nodes (design D1, D2); verify on a cube that UV1 spans its size in metres and G holds the right index per face.
- [x] 1.4 Add `bake_ao` (Cycles AO to vertex colour, 96 samples, distance 1.2 m, body without cap and cap with body, remap, snow-on-snow 1.0, weathering below 0.6 m to 84 %) restoring the user's render settings (§8.4); verify on the pilot-sized test hut that AO lies in 0.3–1.0 and the pre-remap mean is 0.55–0.6.
- [x] 1.5 Update `export_fbx` to export colour attributes linear and both UV sets, keep appending the night layer after `Detail` (design D1), and warn on untagged faces; verify an exported FBX re-imported into Blender has `UVMap`, `Detail`, `NightLight` and `AO` with unchanged values.
- [x] 1.6 Add the §5 budget table (`BUDGETS`) and the triangle report per object and LOD, flagging over-budget objects with the excess; verify with one model inside and one over its budget.

## 2. Detail atlas

- [x] 2.1 Add `art/blender/detail_atlas.py` baking the 11 kinds of design D3 into a 2048 × 2048 tint+smoothness sheet and a normal sheet (4 × 4 cells of 512 px, whole pattern periods per cell, torus-wrapped noise, cells 11–15 `plain`) and writing the kind table with tile sizes; verify by tiling every cell 3 × 3 in a review image with no visible seam.
- [x] 2.2 Import the sheets into `game/Assets/Mogul/Content/Textures/` as two 16-slice `Texture2DArray` assets (tint+smoothness linear, normal map) plus `DetailKinds.asset`, via an editor import step; verify slice count, size and mipmaps in an edit-mode test.

## 3. Unity detail materials

- [x] 3.1 Add `Mogul/PaletteDetail` (design D4): palette × detail tint at `uv2 / tileSize[kind]`, smoothness, vertex AO, planar tangent frame, the snow colour of D5, the night glazing term with the seed from UV2.x, every pass of `Mogul/Palette`, instancing and SRP batcher compatible; create `MogulPaletteDetail.mat` with a menu item like `Create palette material`; verify the project compiles and the shader has no errors on DX11, Metal and Vulkan targets.
- [x] 3.2 Add the `_MOGUL_DETAIL_LOW` global keyword, switched by the quality tier, skipping the normal and smoothness samples; verify in a PlayMode test that the Low tier renders without the normal map and the material asset is unchanged.
- [x] 3.3 Add the detail roof variant: detail and AO on the `Mogul/SnowLit` base colour before the `MogulSnow.hlsl` coverage, as `BuildingRoofDetail_<level>` materials in `BuildingContent`, swapped by snow level like `BuildingRoof_<level>`; verify in a PlayMode test that Moderate snow covers a shingle roof and bare patches show the shingles.
- [x] 3.4 Update `ModelImport.cs`: remap every `MogulDetail_<kind>` to `MogulPaletteDetail.mat` and `MogulDetailRoof` to the Moderate roof variant, keep UV sets and vertex colours, import tangents None for models with detail materials; verify the existing models import unchanged (material and mesh channel counts) in an edit-mode test.

## 4. Test model and review set

- [x] 4.1 Add `art/blender/review_kit.py` (design D7): stage, game camera at 40 / 150 / 350 m from the `CameraSettings.asset` values, true-pixel crop enlarged 4 ×, close views old/new, bare/Heavy, front/back, 512 × 512 thumbnail, night stage at 21:00 and the triangle report, restoring the scene afterwards; verify running it twice gives identical images.
- [x] 4.2 Add `art/blender/test/detail_sample.py` building `DetailSample` (design D9) at LOD0 and LOD1 with a Heavy snow cap, banks and icicles, baking AO, running the review and exporting `Models/Test/DetailSample.fbx`; verify the review images against the reference pictures in `docs/look-and-feel/` (same materials, AO, snow lip).
- [x] 4.3 PlayMode tests on `DetailSample` (spec: channels, kinds, AO, snow on snow): the mesh has UV0, UV1 in metres, the night UV set and vertex colours with the Blender values; a known AO value reads back linear; an unknown kind renders as `plain`; verify the tests pass.
- [x] 4.4 PlayMode tests (spec: night glazing and dark previews, mixed village): `DetailSample` with an accommodation light class glows `gold` at 20:30 and shows glass at noon, a face without glazing never glows, its build thumbnail stays dark, and an unconverted apartment next to it renders the same pixels as before; verify the tests pass.

## 5. Frame cost and docs

- [ ] 5.1 Generalise `NightLightVillageTests` into the reusable `ModelVillageBenchmark` (design D8) and keep the night-light test on it; verify the night-light numbers match the table in `docs/engine.md`.
- [ ] 5.2 Run the benchmark on `DetailSample` with `MogulPaletteDetail` and with `MogulPalette`, day and night; verify the detail version draws no more batches and record CPU/GPU frame times; if the Medium-tier cost breaks the 4 ms buildings budget, put the normal map behind the quality switch on Medium too (design Risks).
- [ ] 5.3 Update `docs/engine.md` ("Few texture atlases", a new "Detail material" section with the channel layout of D1 and the measurements of 5.2, a channel note in "Night lights") and `docs/look-and-feel.md` §8.1 (kind in the `AO` colour's G, night data on UV set 2 and up, atlas as texture array); verify the links and tables render.

## Workflow follow-up

- Coordinate the landing order with `game-art-detail-night-look` (#156): its night channel move and re-export of the unconverted night-lit models must be compatible with design D1.
- Archive the change after review, close #152 and move it to Done on the board.
