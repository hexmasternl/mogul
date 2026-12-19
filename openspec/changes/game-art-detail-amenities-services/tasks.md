## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, Unity detail material variants, review set renderer). Stop if it is not. Check how `game-art-detail-apartments` moved its script onto the kit, and follow the same pattern.
- [x] 1.2 Check whether the shared sign atlas exists. If it does not, or if it lacks the cells, add the pass mark, key mark, toilet pictograms, boot heater, price board, red cross and the mountain-rescue emblem.

## 2. Guest amenities

- [x] 2.1 Move `build_amenities.py` onto `detail_kit`: plinth with drip board, walls with real openings and reveals, corner boards, recessed glazing, fascia, gutters and downpipes, and the shallow roof. Keep the object names, footprints and entrances.
- [x] 2.2 Lift pass office: two ticket windows with a counter ledge under one canopy (warm interior swatch, no window seed), price board, queue barrier lanes, ticket machine, and the blue pass sign with the blade sign.
- [x] 2.3 Locker room: wide glazed entrance with the glass door, rows of coloured locker doors 0.4–0.6 m behind the glass, the boot-heater sign, and the green key sign.
- [x] 2.4 Toilet block: two separate entrances with pictogram signs, one door standing open with a wash basin visible behind it, a ventilation chimney, small high windows, and the teal sign.
- [x] 2.5 Props on LOD0, at least three per amenity, within 1.5 m of the walls (for example a bench, a ski rack with skis, a waste bin, a sandwich board, a boot dryer rack).
- [x] 2.6 Heavy snow in the snow cap objects (lip, rolls on canopy edges and sills, icicles, banks with gaps at doors). LOD1 per §5. Finish and AO bake through the foundation's pipeline.
- [x] 2.7 Report triangles against 6,000 (LOD1 1,800) per amenity, and trim in the design's order until every amenity is OK.

## 3. Service buildings

- [x] 3.1 Move `build_services.py` onto `detail_kit`, keeping the object names, footprints, forecourts and door clearances.
- [x] 3.2 Maintenance garage: steel-clad hall on a concrete plinth, two sectional doors with panel-line grooves (at least 5.5 × 4.5 m each), wall floodlights (glass, never lit), fuel pump and a stack of spare parts and drums along the side walls, and marked groomer bays.
- [x] 3.3 Medical centre: white plaster above a mid-grey roughcast plinth, large windows with dark trim, the red cross on a white field over the entrance and on the gables, and an ambulance bay with a canopy and a lamp (never lit). No garage door.
- [x] 3.4 Rescue station: timber walls, a red-and-white mountain-rescue sign band, an open garage (door leaf raised under the lintel, opening at least 3.5 × 2.8 m) with a back wall, a floor and a static snowmobile with rescue sled from the vehicle script's parts, rescue sleds on a wall rack, and the antenna mast.
- [x] 3.5 Props on LOD0, at least three per building, within 1.5 m of the walls or on the forecourt clear of the bays and the doors.
- [x] 3.6 Heavy snow in the snow cap objects (lip, rolls, icicles, banks with gaps across every garage door and the ambulance bay). LOD1 per §5. Finish and AO bake through the foundation's pipeline.
- [x] 3.7 Report triangles against 14,000 (garage) and 10,000 (medical, rescue), with LOD1 within 30 %, and trim in the design's order until every building is OK.

## 4. Review and export

- [x] 4.1 Render the review set for all six (close bare and Heavy, front and back, game camera at 40 / 150 / 350 m with the true-pixel crop, night at 21:00, 512 thumbnail). Check every must-have, and check that the six can be named side by side, with a slope-side rental beside them.
- [x] 4.2 Export the six FBX files over the existing ones, and confirm that both UV sets and the `AO` colour survive the import.

## 5. Unity

- [x] 5.1 Update `AmenityPrefabBuilder` and `ServicePrefabBuilder` so the prefabs use the shared detail material variants. Keep the snow-collecting roof material and the snow-level switching.
- [x] 5.2 Re-bake `AmenityImpostors.asset` and `ServiceImpostors.asset` from the new prefabs, and compare them by day and by night (no glow).
- [x] 5.3 Re-render the six build thumbnails with the editor command, and check that nothing in them is lit.

## 6. Tests

- [ ] 6.1 Update `AmenityPrefabTests` and `ServicePrefabTests`: the new budgets per building and LOD, props on LOD0 only, only shared materials, icicles and banks only at Heavy, garage door clearances, and no window seed or light-part tag on any part.
- [ ] 6.2 Run `ServiceBuildingPresenterTests`, the amenity and service placement tests, the night-light tests and the build-thumbnail tests, and fix any regressions.
