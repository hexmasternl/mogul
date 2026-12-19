# Design

## Context

- Today `build_amenities.py` and `build_services.py` build the six buildings from the old `apartment_kit.py` parts. Each building is an empty with `_LOD0`, `_LOD1`, `_SnowCap_LOD0` and `_SnowCap_LOD1` children, exported so that the front faces Unity +Z. The impostors are baked in Unity by `AmenityPrefabBuilder` and `ServicePrefabBuilder`. Current LOD0 counts are 776–1,700 for the amenities, 1,376 for the garage, 1,564 for the rescue station and 2,384 for the medical centre.
- Footprints come from `AmenityCatalogue.cs` and `ServiceBuildingCatalogue.cs`: Pass office 10 × 8, Locker room 8 × 6, Toilet block 6 × 4, Maintenance garage 16 × 26, Rescue station 12 × 16, Medical centre 20 × 16 (m, forecourt included). None of them change.
- `docs/look-and-feel.md` is the standard: §7.8 and §7.9 for the must-haves, §8.2–8.5 for the kit, detail kinds, AO and Heavy snow, §8.6 for the worked example measures, §8.7 for props, §5 for budgets, §8.10 for the review set. §6.1 and `building-night-lights` keep amenities and service buildings dark.
- `game-art-detail-foundation` (#152) delivers `detail_kit.py`, the finish step, the AO bake, the Unity detail material variants and the review set. `game-art-detail-apartments` (#153) is the first building conversion and shows the pattern: the layout stays in the building script, and the parts move to the kit.
- Vehicles: groomers and snowmobiles parked at the garage are game vehicles placed by the simulation. The vehicle models themselves are converted by their own issues (#168, #169).

## Goals / Non-Goals

**Goals:**
- The six buildings at the §7.8 / §7.9 level within the §5 budgets, still easy to tell apart at the default game camera.
- Keep everything the game relies on: object names and hierarchy, footprints, entrances, door clearances, forecourts, snow-level switching, impostors and thumbnails.
- No light at night on any of them.

**Non-Goals:**
- No changes to the kit, the detail atlas, the shader or the AO bake.
- No night look (interiors, warmth, lit lanterns, light pools): these buildings stay dark.
- No vehicle models, no ski school or ski garden (#162), and no catalogue, placement, coverage or staff changes.

## Decisions

1. **One script per group stays, rebuilt on the shared kit.** `build_amenities.py` and `build_services.py` keep their footprints, body layout, object names and review neighbours. Walls, openings, windows, doors, roofs, gutters, posts and Heavy snow come from `detail_kit`. Building-specific parts (ticket window with counter ledge, queue barrier lane, ticket machine, locker wall, wash basin, sectional door, fuel pump, parts stack and drums, floodlight, ambulance canopy, sled rack, antenna mast) stay as small local helpers built from `cbox`, `beam` and `tube`. *Alternative:* one shared "service kit" module. Rejected because the six share little beyond the kit itself.
2. **Materials per building.** Pass office and Locker room: `timber` `planks_h` on a grey roughcast plinth. Toilet block: painted panels (`planks_v` in a light timber or panel swatch). Maintenance garage: steel cladding (`metal` on a mid-grey swatch; light grey disappears against snow, §8.9) on a concrete plinth, with sectional doors in `metal` with panel lines as geometry grooves. Medical centre: white `plaster` above a mid-grey roughcast plinth, so the wall does not blend into the snow at its foot. Rescue station: `timber` with a red-and-white sign band.
3. **Things seen through an opening are shallow geometry, not interiors.** The locker rows sit 0.4–0.6 m behind the glazing. The wash basin is visible through a toilet door that stands open on one side. The open rescue garage has a back wall, a floor and the parked snowmobile with sled about 1 m inside. These are LOD0 only. LOD1 shows the opening with a dark back face.
4. **Rescue snowmobile is a static prop.** It is built from the vehicle script's snowmobile and sled parts at LOD0 detail, inside the open bay. Until the rescue simulation parks a real vehicle there, the prop is the only way to show "snowmobile visible". The door leaf is modelled raised, under the lintel, so the opening keeps its 3.5 × 2.8 m clearance.
5. **Garage forecourt shows bays, not groomers.** The bays are painted lines on the concrete, as today. Groomers parked there are the game's vehicles. The fuel pump and the parts stack stand along the hall's side walls, so groomers have a free path to the doors.
6. **Dark at night by construction.** Windows on these buildings carry no window seed (or seed 0). The lamps (pass office canopy lamp, entrance lamps, garage floodlights, ambulance-bay lamp) are modelled with glass but get no night tag and no `light_pool`. The pass office's ticket windows keep today's warm interior swatch, which is a daytime colour and is not driven by the night-light switch. The tests check that no part on these prefabs carries a non-zero window seed or a light-part tag.
7. **Snow follows §8.5, with clear doors.** The roof cap has the drooping lip (shallow roofs get a thinner cap, 0.3 m, so the lip still reads). Rolls go on the canopy edges, sills and railings, icicles under the eaves, and banks at the drip line. Banks have gaps in front of every door and the full width of each garage door and the ambulance bay. Walls and garage doors stay clear at every level, as today.
9. **Marks are modelled, not atlas cells.** The shared sign atlas (palette cell 63, a 4 x 4 grid of 8 x 8 px lift sign glyphs) and the palette atlas have no free cells, and 8 px cells are too small for these marks anyway. As in game-art-detail-retail, the pass card, key, toilet pictograms, boot heater, price board, red cross and mountain-rescue emblem are modelled from palette colours on bevelled boards (1-2 cm proud). No atlas cell is added.
8. **Budget trimming order** (§8.9): drop bevels on trim below 5 cm, coarsen the wall grid on back faces, thin the icicles, then cut props to the minimum three, before removing a must-have. The garage's large flat walls take the grid at about 1.5 m instead of 1 m if needed.

## Risks / Trade-offs

- [The white Medical centre washes out against snow] → mid-grey plinth and dark window trim, checked in the 150 m review render. Look-and-feel §8.9 lesson.
- [The static rescue snowmobile duplicates a future game vehicle] → kept as an open question. It is one prop, easy to drop when ski patrol and rescue lands.
- [The sign atlas is full] → the marks are modelled palette geometry (Decision 9), as the retail conversion did.
- [The open garage or the see-through openings break the impostor bake] → the impostors are re-baked from the new prefabs and compared in the review set.
- [Foundation material is not ready] → the tasks start with that check.

## Migration Plan

The models are regenerated and re-exported over the existing FBX files with the same names, so prefabs, catalogue and saves keep working. Rollback is reverting the FBX, prefab, impostor and thumbnail assets. No save data changes.

## Open Questions

- Should the garage floodlights light up while groomers are out at night, and should the Medical centre show a lit entrance? Either needs a `building-night-lights` change.
- Should the pass office ticket windows go dark after the lifts close?
- When ski patrol and rescue park a real snowmobile at the station, should the static prop hide while that vehicle is home?
