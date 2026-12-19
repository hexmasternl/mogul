# Design

## Context

The lodging group (spec `lodging-catalogue`: 9 designs, footprints 10 × 8 m to 24 × 12 m, 2 to 4 levels) is built by `art/blender/buildings/lodging/build_lodging.py` with its own `lodging_kit.py` on top of the older shared building helpers. Today's models (report.txt): LOD0 2,244–6,788 triangles, LOD1 620–2,008, roof pitch 40° (chalet), 28° (guesthouse), 18° (hostel), eave overhang 1.0 m, walls 0.2 m inside the footprint at the sides and back and 1.3–2.8 m back at the front (deck or entrance zone). In Unity `LodgingPrefabBuilder` assembles the prefabs with the plain `MogulPalette` material and the snow-collecting roof materials, `NightLightMaskBaker` writes the window seeds (UV2), and `BuildThumbnailBaker` renders the build cards.

The standard is [look-and-feel.md](../../../docs/look-and-feel.md): §7.4 (types), §7.3 and §8.6 (building details), §8.2–8.5 and §8.7 (kit, detail kinds, AO, snow, props), §5 (budgets), §6.1 (night), §8.10 (review set). Three changes triaged at the same time deliver the shared parts this one uses:

- `game-art-detail-foundation` (#152): `art/blender/detail_kit.py`, the finish step (UV0 swatch, UV1 `Detail` in metres, `AO` corner colour), the AO bake, the detail atlas and its Unity material, the review-set helpers.
- `game-art-detail-apartments` (#153): the building parts at full detail (plinth, cladding, windows, shutters, door, lantern, roof, chimney, veranda, props) used on the first converted building.
- `game-art-detail-night-look` (#156): interior atlas, warmth per window, emissive entrance lights with their own seed, light pools on the snow.

### What was merged (task 1.1)

All three are applied (foundation, apartments, night look; food-and-drink too). Differences from look-and-feel §8 that this change follows:

- The building parts live in `art/blender/buildings/building_parts.py` (imported as `k`), on `detail_kit` (`dk`): `Build(lod)`, `plinth_ring`, `storey` (walls with real openings), `corners`, `band`, `window` (glass 11 cm in, frame, mullion, transom, trim, head board, sill, louvre shutters, optional flower box), `door` (step, canopy, lantern with light pool, house number, mat, bank gap), `railing` / `balcony` (carved boards on Luxurious), `veranda`, `roof` (shingles, soffit, fascia, rafter and purlin ends, ridge cap, gutters, downpipes, Heavy cap, icicles, bank lines), `gable`, `chimney`, `prop`, `firewood`, `snow`. `apartment_kit.py` stays for the unconverted buildings.
- Tags are `(swatch, kind[, roof])`; there is no `stone` detail kind: cut stone is `("stone", "shingle")` (coursed rows), roughcast `("concrete", "plaster")`. No standing-seam kind either: the hostel roof uses `slate` shingle.
- Night parts come from the kit: `dk.window` / `dk.door` tag their glass as windows (kind 1), `dk.lantern` returns the entrance-light seed (kind 2), `dk.light_pool` lays the LOD0 pool; export lean per model via `mb.export_fbx(..., night_lean=mb.NIGHT_LEAN[...])` (chalets warm, guesthouses default, hostels neutral).
- Budgets `lodging-small/medium/large` (10,000 / 14,000 / 20,000) are already in `mogul_blender.BUDGETS`.
- The pipeline follows `build_apartments.py`: build with the front at -Y, turn 180° about Z, `mb.finish`, `mb.split_snow` (cap `<Name>_SnowCap_LODn`), `roof_first`, `mb.bake_ao`, banks as `<Name>_SnowCap_Bank<Side>_LOD0`; export merges the detail slots.
- Today's `build_lodging.py` still runs and rewrites `report.txt` unchanged (all 9 designs ok on the old budgets).

## Goals / Non-Goals

**Goals:**
- All 9 lodging models at the look-and-feel level, built only from the shared kit and parts, within the new budgets.
- Each type keeps and sharpens its identity from the default camera.
- Lodging models carry the parts the night look lights up.

**Non-Goals:**
- No new kit helpers, materials, shaders or atlases (those belong to the foundation and night-look changes). If a lodging feature needs a helper the kit lacks (hanging sign, hot tub, noticeboard, metal balcony), it is built in `lodging_kit.py` from the kit primitives (`cbox`, `beam`, `tube`, `loft`), not as a new shared helper.
- No change to footprints, level counts, capacities, placement, options or guests.
- Booked options (hot tub, sauna) do not change the model.

## Decisions

### 1. Rebuild on the shared kit, keep the lodging script

`build_lodging.py` keeps its role (one function per type, `TABLE`, `MAKERS`, the report, exports, renders) but every face is written through `detail_kit` with a tag of swatch and detail kind, and the finish step, AO bake and review set come from the foundation. `lodging_kit.py` keeps only the lodging-specific parts. *Alternative:* a fresh script per type. Rejected: the current layout (walls, front setback, roof axis, pitch per type) is already reviewed and fits the specs; only the finish changes.

### 2. Per-type finish (§6 spending rule applied per type)

| Type | Finish | Plinth | Walls | Windows | Roof | Own features |
| --- | --- | --- | --- | --- | --- | --- |
| Chalet | Luxurious | Cut `stone` 0.9 m | `timber` `planks_h`, `timber-light` vertical boards in the gables | Large gable glazing (full-height glazed front under the ridge, mullions every 1.1 m), no shutters on the gable | `slate` shingle, 40°, rafter ends, purlin ends on the gable | Stone chimney, carved balcony boards, extra lantern on the terrace, terrace deck, hot tub on Large |
| Guesthouse | Regular | Grey roughcast 0.5 m | Ground floor light off-white `plaster`, `timber` `planks_h` above | Painted surrounds (coloured trim band 12 cm around each ground-floor window), `motor-green` louvre shutters on all levels except gables | `slate` shingle, 28° | Flower boxes with fir sprigs under front windows, hanging sign on a bracket by the entrance, bench by the door |
| Hostel | Regular | Grey roughcast 0.5 m | `plaster` with painted panels (two palette colours, panel joints as `metal` strips) | Rows of identical 0.9 × 1.0 m windows, no shutters | Standing-seam `metal` or shingle, 18° | Simple metal balconies (steel `metal` slab and rail) on the upper floors of the front, bike-and-ski rack, noticeboard by the door, 3.2 m double entrance with a canopy |

The colour choices follow §8.3's proven set (grey plinths, `steel` gutters, `motor-green` shutters, `slate` roofs). The guesthouse's ground floor is a light off-white, never `snow`, so it does not vanish in Heavy snow; the painted surrounds and the grey plinth give it an edge. Exact swatches are settled in the first review render and recorded in the script.

### 3. Chalet terrace and hot tub

The existing front deck becomes the terrace: `deck-timber` boards, posts and carved-board railing; the front balcony stays above it (spec: chalets are told apart by the balcony and deck). On the Large chalet a round hot tub (about 2.0 m across, 0.9 m high, timber staves with a dark lid; no water surface) sits on the terrace beside the door, within the footprint. Under Heavy snow its lid gets a snow roll. The hot tub is a prop of LOD0 only.

### 4. Night parts

- Glazing stays on the tag the night lights read, so `NightLightMaskBaker` keeps finding every window and writing its seed; the recessed glass changes only the geometry.
- Every entrance lantern (and the chalet's terrace lantern and the guesthouse's sign lamp) is modelled as a separate emissive glass part following the convention set by `game-art-detail-night-look`. Accommodation entrance lights stay on all night (§6.1).
- A light pool (a flat soft disc, about 2.5 m across, 1 cm above the ground snow, LOD0 only) sits under each entrance lantern and canopy lamp. No pools under windows.
- Warmth class: hostels neutral, guesthouses medium, chalets warm, if the night look exposes a per-building setting; otherwise the window seed alone decides.

Until the night-look change is applied these parts render unlit, like today's lanterns.

### 5. Budgets and LOD1

Budgets: 10,000 / 14,000 / 20,000 at LOD0 including the Heavy cap; LOD1 within 30 % (spec). The pilot (12 × 9 m apartment, 11,587 at LOD0) suggests the Medium chalet (same footprint) lands near 12,000 and the Large hostel (24 × 12 m, 4 levels, 128 windows) is the tightest. Order of cuts when over budget (§8.6, §8.9): no bevel on trim and shutters, coarser wall grid on back faces, fewer icicles, shutters only on front and sides. LOD1 follows §7.3: plinth, cladding, recessed windows with a sill, balconies as slabs with flat railings, roof with overhang, no props, no bevels, no grid; the snow cap as one loft.

### 6. Overhang with the snow lip

`lodging-models` limits the roof to 1.2 m past the footprint. With the 1.0 m eave overhang, walls 0.2 m inside the footprint and the §8.5 lip reaching 0.31 m past the eave, the Heavy cap reaches 1.11 m past the footprint at the sides. The report checks the reach including the cap; if a design exceeds 1.2 m, its overhang shrinks before the lip does.

### 7. Verification

- Script report per design: footprint fit, overhang reach with Heavy cap, level heights, triangles per object and LOD against the budget, materials used, features present (as `report.txt` today).
- The §8.10 review set for the three Medium designs, plus the 150 m side-by-side of all three types (they must be told apart) and the night render.
- Unity: the existing lodging and night-light tests; a new 200-lodging frame-time test (mixed types and sizes, day and night) compared with today's numbers on the Medium tier.

## Risks / Trade-offs

- **The Large hostel may not fit in 20,000 triangles** with 128 recessed windows → windows share one frame part with mullion only (no transom), and back-face windows drop the sill bevel; the report shows the margin.
- **Dependency order**: if the foundation or apartments change lands differently from look-and-feel §8 (helper names, tag format), this change follows what was merged. The tasks start by reading the merged kit.
- **Night parts before the night look**: modelling lanterns and pools before the shader exists can mean rework if the night-look convention changes. Mitigated by applying this change after the night look, or by limiting the night task to the geometry and a tag.
- **Guesthouse plaster against snow**: even off-white may read weak in Heavy snow from 150 m; the surrounds and plinth are the fallback.

## Open Questions

- Should booked options (hot tub on any chalet, sauna) show on the model? Proposed as a later change.
- A closer inspection zoom (look-and-feel §10) would show the LOD0 detail better; not part of this change.

## Results

- Triangles (report.txt, LOD0 with the Heavy cap and banks / LOD1): Chalet 9,714 / 1,456, 10,924 / 1,530, 15,584 / 2,468; Guesthouse 9,798 / 1,188, 13,978 / 1,864, 17,918 / 2,364; Hostel 8,976 / 1,904, 13,454 / 3,498, 19,670 / 5,734 (budgets 10,000 / 14,000 / 20,000; LOD1 12-29 % of LOD0). Roof reach past the footprint 0.83-0.87 m bare, 1.14-1.16 m with the Heavy cap.
- Cuts applied (§5): lean windows (frame ring, sill, head trim) on the backs and sides of chalets and guesthouses and on every hostel window; icicles on half the eave length and a 1.5 m wall grid on all designs; carved boards 0.28 m apart (0.32 m on the Small chalet); no flower boxes under the eave windows of the 3-level guesthouses; hostel balconies on every 3rd (Small) or 4th bay and none over the canopy.
- Frame time (task 5.3, `LodgingVillageBenchmarkTests`, Slow; 200 mixed lodging buildings, Light snow, Medium tier, 1280 × 720, RTX 1000 Ada laptop): GPU-synced 2.00 ms at 12:00, 1.55 ms at 21:00 (1.52 ms with the lights off), draw calls 1,179 / 447 / 447, set-pass 23 / 19 / 19, no lights added: within the 4 ms buildings budget, and the night look adds no draw calls.
