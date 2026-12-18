# Tasks

## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` and `game-art-detail-apartments` are applied (and note whether `game-art-detail-night-look` is): read the merged `art/blender/detail_kit.py`, the apartment script's building parts and the Unity detail material, and record in design.md any helper names or tag conventions that differ from look-and-feel §8. Verify: the current `build_lodging.py` still runs and writes today's `report.txt` unchanged.
- [x] 1.2 Move `build_lodging.py` and `lodging_kit.py` onto the shared kit and finish step (design §1): tagged faces (swatch + detail kind), UV1 `Detail`, `AO` colour, the snow cap as its own object, the AO bake and the report against the new budgets (10,000 / 14,000 / 20,000, LOD1 30 %) including the overhang reach with the Heavy cap. Verify: the script builds all 9 designs and the report lists every design with its triangles, budget and reach.

## 2. Shared building details for all three types

- [x] 2.1 Walls, plinth, corner boards and floor bands with real openings and reveals for every design, plinth per type (design §2). Verify: report shows walls within each footprint and level heights 3.0 m; close render of each Medium design.
- [x] 2.2 Windows (glass 11 cm in, frame, mullion, transom, trim, head board, sill), shutters per type, doors with frame and panels, entrance step, lantern, house number or name board; glazing keeps the tag the night-light baker reads. Verify: close render of the entrances; in Unity `NightLightMaskBaker` finds the windows of all 9 prefabs.
- [x] 2.3 Roofs at the type's pitch: shingles, soffit, fascia and barge boards, rafter ends, ridge cap, steel gutters and downpipes, chimney with cap (stone chimney on chalets). Verify: report overhang reach ≤ 1.2 m past the footprint without snow.

## 3. Each type's own character

- [x] 3.1 Chalets (design §2, §3): Luxurious finish, big glazed gable front, cut-stone plinth, carved balcony boards, the terrace deck with railing and lantern, the hot tub on Large, firewood stack and ski rack. Verify: close render of the three chalets; Large shows the hot tub; triangles within budget.
- [x] 3.2 Guesthouses: light off-white plastered ground floor over a grey roughcast plinth, painted window surrounds, timber above, louvre shutters, flower boxes with fir sprigs, hanging sign on a bracket, bench by the door, ski rack. Verify: Heavy close render shows the plaster still reads against the snow; triangles within budget.
- [ ] 3.3 Hostels: plaster and painted panels, rows of identical small windows, metal balconies on the upper front floors, bike-and-ski rack, noticeboard, wheelie bins, wide double entrance with a canopy. Verify: close render of the three hostels; Hostel Large within 20,000 triangles (apply the cuts of design §5 if not).
- [ ] 3.4 Every design has at least three props within 1.5 m of the walls and inside the footprint (spec "Props say what the building is"). Verify: the report lists the props per design and their distance to the walls.

## 4. Snow, LOD1 and night parts

- [ ] 4.1 Heavy snow per §8.5: roof cap with the drooping lip, snow rolls on rails, sills, flower boxes, the chimney cap and the hot-tub lid, icicles, banks with gaps at every entrance; None, Light and Moderate unchanged. Verify: Heavy renders front and back of each Medium design; report reach including the cap ≤ 1.2 m (shrink the eave overhang if not, design §6).
- [ ] 4.2 LOD1 per design §5 (no props, no bevels, no grid, cap as one loft) and the unchanged impostor. Verify: report shows LOD1 within 30 % of LOD0 for all 9 designs.
- [ ] 4.3 Night parts (design §4): entrance lanterns (and the chalet terrace lantern and guesthouse sign lamp) as separate emissive parts, a light pool under each entrance lantern and canopy lamp on LOD0, following the night-look convention. Verify: the parts exist on every design in the report; with the night look applied, a 21:00 render shows lit lanterns and pools and no pool under a window.

## 5. Unity

- [ ] 5.1 Export the 9 FBX files and rebuild the lodging prefabs with `LodgingPrefabBuilder` on the shared detail material (keeping the snow-collecting roof materials and the window seeds), re-bake the impostors. Verify: the project compiles; `LodgingPresenterTests`, `LodgingBuildToolTests`, `NightLightPresenterTests`, `NightLightRenderTests` and `NightLightViewTests` pass.
- [ ] 5.2 Re-render the 9 build thumbnails with `BuildThumbnailBaker`. Verify: the build-thumbnail tests pass and no thumbnail shows a lit window, lantern or light pool.
- [ ] 5.3 Add a frame-time test with 200 lodging buildings (mixed types and sizes, day and night), modelled on `NightLightVillageTests`. Verify: the test passes on the Medium tier within today's village budget; record the numbers in design.md.

## 6. Review and documentation

- [ ] 6.1 Render the §8.10 review set for the three types (game camera at 40 / 150 / 350 m with the true-pixel crop, old and new, bare and Heavy, front and back, night at 21:00, build thumbnails) into `art/blender/buildings/lodging/`, including the 150 m side-by-side of the three Medium designs. Verify: each type is recognisable at 150 m (spec "Types are told apart from outside").
- [ ] 6.2 Update the docs: the lodging budgets and detail in `docs/accomodations.md` (models paragraph) and, if anything was learned, `docs/look-and-feel.md` §7.4 and §8.9. Verify: the docs match the final report numbers.
