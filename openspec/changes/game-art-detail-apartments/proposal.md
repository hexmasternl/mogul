# Proposal

> GitHub issue: [#153 3D detail: apartments at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/153)

## Why

The 8 holiday apartment designs are the first accommodation in a new game and the building the player sees most in the village, yet they are still prototype models: plain boxes with one flat palette colour per face, painted-on windows, no bevels and no baked shading. The look-and-feel standard (`docs/look-and-feel.md`) was approved on 2026-12-18 after a pilot of the Medium Regular apartment, and its parent issue #151 converts the catalogue to that level. The apartments come first after the shared foundation (#152, change `game-art-detail-foundation`), because the pilot proved the recipe on them and the night look (#156) needs their recessed glazing.

## What Changes

- **All 8 apartment designs rebuilt at the look-and-feel level** by the apartment Blender scripts with the shared detail kit of `game-art-detail-foundation`: plinth with drip board (grey roughcast, cut stone on Luxurious), timber plank walls with real openings and reveals, corner boards, vertical-board gables, recessed windows with frame, mullion, transom, trim and sill, louvre shutters (Regular) or larger glazing (Luxurious), flower boxes, panelled doors, entrance with step, lantern, house number and mat, a shingled roof with soffit, fascia, ridge cap, rafter and purlin ends, steel gutters and downpipes, a chimney, balconies or veranda with braces and board railings (carved on Luxurious), panelled garage doors on the Luxurious garage level (look-and-feel §7.3, §8.6).
- **Props** from the shared kit on LOD0 only, at least three per design within 1.5 m of the walls: ski rack with skis and poles, bench, sledge, firewood stack, wheelie bins; Luxurious adds lanterns and a name board (§8.7, §6).
- **Heavy snow geometry**: roof cap with a drooping, uneven lip, snow rolls on rails, sills, flower boxes and chimney cap, icicles under the eaves and banks at the drip line with gaps at doors and steps (§8.5). None, Light and Moderate keep their rules.
- **Finish** per the foundation: palette UV, `Detail` UV in metres, baked AO with weathering, only the shared materials.
- **New triangle budgets** (§5): LOD0 10,000 / 12,000 / 16,000 / 22,000 for Small / Medium / Double / Large including the Heavy cap, LOD1 within 30 %, impostor within 12 triangles (re-baked from the new models).
- **Night lights keep working**: every pane keeps its window seed so lit glazing glows inside the recessed frame and impostors glow; previews stay dark. Interiors, window warmth, lantern light and light pools are left to `game-art-detail-night-look` (#156).
- **Review and measurement**: the foundation's review set per design, the 8 build thumbnails re-rendered with the existing editor command, and the 200-apartment village measured day and night against today's numbers.
- Layout, sizes, levels, footprints, placement, poles, catalogue data and snow-level thresholds do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `apartment-models`: the style requirement takes in the look-and-feel detail (shared detail materials besides the palette), a new requirement lists the LOD0 must-haves and the Regular/Luxurious differences, the triangle budgets rise, Heavy snow gains rolls, icicles and banks, and a new requirement keeps props and snow decoration out of the footprint.

`build-thumbnails` needs no requirement change: its pictures are already rendered from the models by one editor command, and only the pictures are re-rendered.

## Impact

- **Art scripts**: `art/blender/buildings/apartments/build_apartments.py` and `apartment_kit.py` move onto the shared `art/blender/detail_kit.py`; their report and review renders follow the foundation's review set.
- **Game assets**: the 8 FBX files in `game/Assets/Mogul/Content/Models/Buildings/Apartments/`, their prefabs (materials swapped to the detail material variants), `ApartmentImpostors.asset` and its textures, and the 8 `apartment.*.png` build thumbnails.
- **Tests**: apartment model tests (budgets, materials, snow levels), the `NightLightVillageTests` 200-apartment run re-measured day and night.
- **Dependencies**: requires `game-art-detail-foundation` (#152) to be applied first. Unblocks `game-art-detail-night-look` (#156), which uses the recessed apartment glazing as its first building.
- **Performance**: more triangles at LOD0 near the camera; the frame budgets of the game do not change, and if they are at risk the LOD0 switch distance moves closer before the model gets simpler.

## Assumptions & open questions

- **Assumption:** the pilot script was a temporary proof of concept and has been removed; the Medium Regular is rebuilt from the recipe (look-and-feel §8.6) and checked against the reference pictures in `docs/look-and-feel/`.
- **Assumption:** the shared kit, detail atlas, Unity detail material, AO bake and review set are delivered and specified by `game-art-detail-foundation`; this change only uses them.
- **Assumption:** lanterns are modelled with their glass now but stay unlit until `game-art-detail-night-look` makes them light up and adds their light pool.
- **Assumption:** the Heavy snow lip, icicles, banks and props are decoration; they do not count as roof overhang and do not change the placement footprint or what blocks other buildings.
- **Assumption:** each design keeps today's layout (window positions, veranda, balconies, side stairs, cross gable); only its detail changes.
- **Assumption:** Luxurious differs from Regular in spending, not detail: cut-stone plinth and garage level, larger glazing instead of shutters, carved balcony boards, extra lanterns and a name board.
- **Assumption:** banks against the walls of an apartment on poles would hang in the air, so a side whose floor stands more than 0.5 m above the terrain shows no bank.
- **Open:** do banks or the snow lip look wrong next to a closely placed neighbour?
- **Open:** if the 200-apartment test shows a regression, the LOD0 switch distance moves closer first; should the Low quality tier be measured as well?
