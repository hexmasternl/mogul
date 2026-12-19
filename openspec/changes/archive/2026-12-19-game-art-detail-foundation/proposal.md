# Proposal

> GitHub issue: [#152 3D detail foundation: shared Blender detail kit, detail atlas material, baked AO and review set](https://github.com/hexmasternl/mogul/issues/152)

## Why

The approved look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18 after the apartment and visitor pilots) raises every 3D model from flat palette boxes to "grounded realism with a soft edge": bevels, real openings, real-scale surface texture, baked ambient occlusion and modelled snow. The pilots proved the look in Blender only. Before any element type can be converted (#153–#171, all sub-issues of #151), the game needs the shared pieces they all build on: one Blender kit so every model gets the same finish, one shared detail atlas with a Unity material that shows it, baked AO in vertex colour, and one review set so every conversion is judged the same way. Without this foundation each conversion would invent its own helpers and materials, the finish would drift, and per-object materials would break batching.

## What Changes

- **Shared Blender detail kit** `art/blender/detail_kit.py`: the helpers of look-and-feel §8.2 (`gbox`, `cbox`, `beam`, `tube`, `loft`, `wall` with real openings and reveals, `window`, `door`, `lantern`, `snow_roll`, `roof_cap`, `icicles`, `bank`, and the `props` kit), writing faces tagged with a palette swatch and a detail kind.
- **Finish step** (§8.1): UV0 on the palette swatch, UV1 `Detail` planar in metres along the face normal's dominant axis, an `AO` corner colour that also carries the face's detail kind; the snow cap split into `<Name>_SnowCap_LODn`; one Blender material per detail kind for the Blender renders, all importing as one shared Unity material.
- **AO bake** (§8.4): Cycles AO into vertex colour, distance 1.2 m, 96 samples, body baked without the snow cap and cap with the body, remap `0.3 + 0.7 × ao^0.85`, snow-on-snow kept at 1.0, weathering on non-snow faces below 0.6 m down to 84 % at the ground.
- **Detail atlas**: the detail kinds of §8.3 (plain, planks horizontal and vertical, louvre, plaster, shingle, log ends, metal, glass, snow, fabric) baked from the pilot's procedural patterns into one shared 2048 × 2048 greyscale atlas (4 × 4 cells, each seamlessly tiling) with a subtle normal map and a smoothness map; free cells reserved for the kinds later sub-issues add (stone, standing seam, concrete, asphalt, lattice).
- **Unity detail materials**: a variant of the shared `Mogul/Palette` material and of the snow-collecting building roof material (`Mogul/SnowLit`) that multiply the palette colour with the detail atlas on UV1 and the vertex AO, keep the night-light glazing working, keep "previews stay dark", batch and instance as today, and leave unconverted models on today's materials. A quality switch drops the normal map on the Low tier.
- **UV channel layout**, fixed for every converted model: UV0 palette, UV1 `Detail` (metres), night data on the next free channels (UV2 and up), owned by `game-art-detail-night-look` (#156). The foundation's detail shader reads the window seed from UV2.
- **Import settings**: `ModelImport` remaps the detail materials, keeps UV1, the night channels and the `AO` colour, and skips imported tangents (the shader derives them from the planar projection).
- **Review set** (§8.10) as a reusable Blender module: the stage, the game camera at 40 / 150 / 350 m with the true-pixel crop enlarged 4 ×, close views (old and new, bare and Heavy, front and back), the 512 × 512 thumbnail, the night render, and a triangle report against the §5 budgets. A reusable Unity 200-copy village frame-time test, day and night.
- **A detail sample model** (`Models/Test/DetailSample.fbx`) that exercises every kit helper and every detail kind, proving the whole pipeline end to end without converting a catalogue model (that starts with #153 apartments and #154 visitors).
- Docs: `docs/engine.md` ("Few texture atlases", "Night lights" channel note, a new "Detail material" section with measurements) and a note in `docs/look-and-feel.md` §8.1 on the channel layout and the kind in the `AO` colour.

## Capabilities

### New Capabilities

- `model-detail-standard`: the shared 3D detail standard every converted model follows: the detail atlas and its kinds at real-world scale, baked AO and weathering, the shared detail materials (palette and snow-collecting roof) that keep batching, night glazing and dark previews, coexistence with unconverted models, the UV channel layout, the Low-tier fallback, and the review set and triangle report that every converted model must pass.

### Modified Capabilities

None. Night-light behaviour (`building-night-lights`) is unchanged; its channel move and new night data belong to `game-art-detail-night-look`. Each element type's model spec is changed by its own conversion change.

## Assumptions & open questions

- **Assumption:** the detail kind of a face travels in the `AO` vertex colour (R = AO with weathering, G = detail kind index), because UV1 holds the `Detail` coordinates and UV2 and up belong to the night data. One shared Unity material then serves every kind, so converted models still batch and instance.
- **Assumption:** the atlas is authored as one 2048 × 2048 sheet of 4 × 4 cells of 512 px and imported into Unity as a 16-slice texture array, so each kind wraps and mipmaps cleanly without bleeding into its neighbours; memory equals the 2048 × 2048 atlas the standard asks for.
- **Assumption:** each cell carries its own real-world tile size (for example 1.92 m for 12 horizontal boards), held in a small table next to the atlas, so planks and slates have the same size on every building.
- **Assumption:** the foundation converts no catalogue model; it proves itself on a test model. The apartment and visitor pilots are re-built for the game in #153 and #154.
- **Assumption:** fabric is a faint optional texture (§8.3 says the pilot's fabric detail comes from the shape); the foundation provides a subtle down-quilting and soft-shell cell that the visitor change (#154) may use or leave on `plain`.
- **Assumption:** the Low quality tier keeps the tint atlas and the AO but drops the normal and smoothness maps (look-and-feel §10 "Detail atlas size on tablets").
- **Assumption:** the review renders are written next to each model's script (`art/blender/<area>/review/`) and not committed by default; the reference pictures stay in `docs/look-and-feel/`.
- **Assumption:** the snow kind's AO-driven blue-to-white colour is reproduced in the detail shader, so the Heavy snow cap looks as in the pilot without its own material.
- **Open:** the Medium-tier GPU cost of the detail material is still to measure; if the 200-copy village shows a material cost over the "Terrain, trees, buildings" 4 ms budget, the normal map moves behind the quality switch on Medium too.
- **Open:** look-and-feel §10 "Closer inspection zoom" (20 m) is not decided here; the review set renders at 40 m, the current closest zoom.
- **Open:** until `game-art-detail-night-look` moves today's night seed off UV1 and re-exports the night-lit models, unconverted models keep their seed in UV1 and the old `Mogul/Palette` shader; only models on the detail material read the seed from UV2. The two changes must land in a compatible order (foundation first, or together).

## Impact

- Blender: new `art/blender/detail_kit.py`, `art/blender/detail_atlas.py`, `art/blender/review_kit.py`, `art/blender/test/detail_sample.py`; `art/blender/mogul_blender.py` (finish step, `AO` colour and UV1 in `export_fbx`, FBX colour export, budget table).
- Unity: new detail atlas textures under `game/Assets/Mogul/Content/Textures/`, new `Mogul/PaletteDetail` shader and material, a detail variant of the building roof snow material (`MogulSnow.hlsl` / the `Mogul/SnowLit` graph), `Editor/Import/ModelImport.cs` and `Editor/Buildings/BuildingContent.cs` remaps, quality-tier keyword, `Models/Test/DetailSample.fbx`.
- Tests: PlayMode tests for the detail material (channels, kinds, AO, night glazing, dark previews, batching) and a reusable 200-copy village frame-time test.
- Docs: `docs/engine.md`, `docs/look-and-feel.md` §8.1.
- No simulation, save format or balance changes. Outside MVP scope (§15) as an art pass; part of the approved look-and-feel programme (#151).
- Every other sub-issue of #151 depends on this change.
