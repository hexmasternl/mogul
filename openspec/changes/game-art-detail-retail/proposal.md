# Proposal

> GitHub issue: [#160 3D detail: ski rentals and sports shops](https://github.com/hexmasternl/mogul/issues/160)

## Why

The four retail designs (Ski rental, Slope-side rental, Sports shop, Slope-side shop) are still prototype models: boxes with flat palette faces, shop windows painted onto the wall, no bevels and no baked shading. Next to the converted apartments they will look like placeholders. The look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) sets the target in §7.7, and its parent issue #151 converts the catalogue building type by building type. This change does it for retail, using the shared foundation (#152, `game-art-detail-foundation`) and following the apartment conversion (#153, `game-art-detail-apartments`).

## What Changes

- **All 4 retail designs rebuilt at the look-and-feel level** by `art/blender/buildings/retail/build_retail.py` with the shared detail kit: plinth with drip board, plank walls (a plaster shop ground floor on the two-storey village designs), real openings with reveals, corner boards, recessed windows with frame, sill and trim, entrance door with step, shingled roof with soffit, fascia, ridge cap, rafter ends, steel gutters and downpipes (§8.6 parts at each design's size).
- **Display windows with depth** on the village designs: wide shop windows with the glass at least 10 cm behind the wall face, a frame with mullions, and behind the glass a recessed, brightly coloured daytime display (skis on a wall rack, jackets on a rail, a shelf) built from palette geometry. The Ski rental displays rental skis and boards; the Sports shop displays jackets and skis.
- **Slope-side designs as compact timber cabins** with a **counter window**: an opening with a counter board and a propped-open shutter, and racks of rental skis (§7.7).
- **Signs, awning and props**: a brand-neutral name board on every design from the sign atlas (blue rental sign and red shop sign kept), the striped awning on the Sports shop (and kept on the Slope-side shop), ski and snowboard racks beside the entrance, a boot-drying sign on the Ski rental, and at least three props per design from the shared kit within 1.5 m of the walls (LOD0 only).
- **Heavy snow geometry** per §8.5: roof cap with drooping, uneven lip, snow rolls on sills, awning tops, the counter board and rack rails, icicles under the eaves, banks along the walls with gaps at doors, the counter window and racks. None, Light and Moderate keep their rules.
- **Finish** per the foundation: palette UV, `Detail` UV in metres, baked AO with weathering, only shared materials.
- **New triangle budgets** (§5): LOD0 10,000 (village) / 6,000 (slope-side) including props and Heavy snow, LOD1 within 30 %, impostor within 12 triangles (re-baked).
- **Retail stays dark at night** (§6.1, `building-night-lights`): every glass face carries window seed 0, the display is a daytime palette surface and never emissive, signs and lanterns stay unlit at every hour, and build thumbnails show nothing lit.
- **Review and measurement**: the foundation's review set for each design, the 4 build thumbnails re-rendered, and a village of retail buildings measured day and night.
- Footprints, sizes, entrance side, placement, catalogue data, prices and snow-level thresholds do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `retail-models`: the style requirement takes in the look-and-feel detail (shared detail materials besides the palette, baked shading); the rental/shop distinction gains the display windows, counter windows, name boards and awning; the triangle budgets rise and Heavy snow gains rolls, icicles and banks; new requirements list the LOD0 must-haves, keep props and snow decoration out of the footprint, and keep retail models dark at night.

`build-thumbnails` and `building-night-lights` need no requirement change: thumbnails are re-rendered by the existing editor command, and retail already never lights.

## Impact

- **Art scripts**: `art/blender/buildings/retail/build_retail.py` moves from the apartment kit onto the shared `art/blender/detail_kit.py`; its report and review renders follow the foundation's review set; its `BUDGET` table changes.
- **Game assets**: the 4 FBX files in `game/Assets/Mogul/Content/Models/Buildings/Retail/`, the 4 prefabs and `RetailPrefabSet.asset` (materials swapped to the detail material variants by `RetailPrefabBuilder`), `RetailImpostors.asset` and `RetailImpostors.png`, and the 4 `retail.*.png` build thumbnails.
- **Tests**: `RetailPrefabTests` (budgets, materials, snow levels, LOD0-only props), `NightLightViewTests` (retail dark), the retail build-mode and scenario play tests as regression checks.
- **Dependencies**: requires `game-art-detail-foundation` (#152) applied; follows `game-art-detail-apartments` (#153), whose conversion pattern (calibration first, snow decoration in the cap object, trimming order) it reuses. Independent of `game-art-detail-night-look` (#156), since retail stays dark.
- **Performance**: more triangles at LOD0 near the camera; frame budgets do not change, and if they are at risk the LOD0 switch distance moves closer before the model gets simpler.

## Assumptions & open questions

- **Assumption:** the shared kit, detail atlas, sign atlas, Unity detail material, AO bake and review set are delivered and specified by `game-art-detail-foundation`; this change only uses them.
- **Assumption:** §7.7's "lit interior texture" means a bright daytime display, not a light. Shops stay dark at night per `building-night-lights` and §6.1. The display is palette geometry (flat ski, board and jacket shapes on a recessed back board), which costs a few hundred triangles and needs no new texture.
- **Assumption:** "commercial ground floors in village buildings" means the village designs keep their two storeys, with a plaster shop ground floor and a timber upper storey with ordinary recessed windows (which never light either).
- **Assumption:** "an awning on village shops" means the Sports shop; the Ski rental shows a display window of rental skis without an awning, and the Slope-side shop keeps its awning, so rentals and shops stay told apart (rack and blue sign versus awning and red sign).
- **Assumption:** the boot-drying sign is a small wall sign on the Ski rental (sign atlas cell); the Slope-side rental gets a boot rack instead.
- **Assumption:** each design keeps today's layout (body size, eave height, door, sign and rack positions); only its detail changes.
- **Open:** should the display be a texture cell in the shared sign atlas ("a texture on a recessed plane", §7.7) instead of palette geometry, if the foundation's atlas has room?
- **Open:** if the frame budget is at risk with many retail buildings, the LOD0 switch distance moves closer first; should the Low quality tier be measured as well?
