# Tasks

Start only after `game-art-detail-foundation` (#152) and `game-art-detail-apartments` (#153) are applied; the night switching of the entrance parts needs `game-art-detail-night-look` (#156).

## 1. Hotel kit on the shared detail kit

- [x] 1.1 Rebase `art/blender/buildings/hotels/hotel_kit.py` on `art/blender/detail_kit.py` and the foundation's finish step: every face tagged with swatch and detail kind, `Detail` UV and `AO` colour written, one material per detail kind (design D1, D6). Keep the joint-face construction. Verify: `build_hotels.build_all()` runs, every piece has both UV sets and the `AO` attribute, and `report()` shows no joint mismatch.
- [x] 1.2 Build the walls and ground floors of every module: plinth (roughcast Regular, cut stone Luxurious), `planks_h` cladding, corner boards on end caps, recessed windows with frame, mullion, sill and trim, storey bands, the Luxurious larger glazing and the glazed wellness end-cap ground floor (design D2, D4). Verify with the close review render (old and new, both variants) and `report()` budgets per piece.
- [x] 1.3 Build the `Guest` pieces with recessed windows, flat louvre shutters on Regular, balconies with slab edge, brackets and solid balustrades (boards Regular, opaque glass Luxurious), and the variants `A`/`B`/`C` with balcony props (design D2, D3). Verify: every variant of a module has identical joint profiles and window seeds, and stays within its piece budget in `report()`.
- [x] 1.4 Build the `Roof` pieces: shingles, plank soffit, fascia, rafter ends (following the hip on end caps), ridge cap, gutters and downpipes split at joints, chimneys, copper trim and dormers on Luxurious (design D4). Verify `report()` joint comparison and budgets, and a 40 m review render of a Straight and an Angled hotel.
- [x] 1.5 Build the entrance block details for Straight and Angled: canopy or porte-cochère, double or revolving glass doors, name board on the sign atlas (add the "HOTEL" / "GRAND HOTEL" cells if no earlier change added the sign atlas), lanterns and lamps as separate emissive parts with light-pool discs, luggage trolley or doorman's desk, ski rack, benches, door mat, step (design D4, D8). Verify with the close entrance review render, both variants.
- [x] 1.6 Build the Heavy snow: `SnowCap` with drooping lip, snow rolls on sills and rails, icicles spaced from joint-face points; the new `SnowBank` piece per module with gaps at the entrance (design D5). Verify the joint comparison includes `SnowCap` and `SnowBank`, and the Heavy review render at 40 m shows no doubled icicles or gaps at joints.
- [x] 1.7 Build LOD1 for every piece (module shapes, balconies, recessed windows; no props, bevels or grid; one `Guest` variant) and bake AO for all pieces as in the foundation's bake (body without snow, cap with body). Verify `report()`: each LOD1 within 25 % of its LOD0, and the widest Large hotel totals ≤ 200,000 at LOD0 with Heavy snow (design D2).
- [x] 1.8 Export the kit FBX files (new `Guest` variants and `SnowBank` included) to `game/Assets/Mogul/Content/Models/` with the foundation's import settings. Verify the import test that checks both UV sets, the `AO` colour and the night seeds on every hotel mesh passes.

## 2. Unity assembly

- [x] 2.1 Update `HotelKitSet` and `HotelContent` for the new piece names (`Guest` variants, `SnowBank`). Verify the hotel content EditMode test finds every variant × module × piece × LOD.
- [x] 2.2 Update `HotelAssembler` to carry the palette UV, `Detail` UV, `AO` colour and night seeds per merged piece, build one submesh per detail material plus the roof submesh, and merge `SnowBank` into the cap mesh (design D5, D6). Verify `HotelViewTests` (one body renderer per LOD, snow levels swapping the roof material and cap on every LOD, add-ons leaving the meshes untouched) pass, with a new test that the merged body keeps the detail UV and AO colour.
- [x] 2.3 Pick the `Guest` variant per module and floor from a hash of the hotel's position and layout (design D3). Verify with an EditMode test that the same layout and position give the same variant sequence, that neighbouring floors differ, and that a saved and loaded hotel builds identical meshes.
- [x] 2.4 Generate LOD2 with the baked facade cells (window rows and storey bands per variant) on the per-module box and roof prism (design D7). Verify a test that LOD2 has at most 64 triangles per module and samples only shared atlas cells, and the 600 m review render shows rows of windows.
- [x] 2.5 Update the budget test `WidestLarge_StaysWithinTheBudgets` to 200,000 at LOD0 with Heavy snow, LOD1 within 25 %, LOD2 ≤ 64 per module, for both variants and shapes. Verify it passes.

## 3. Night, thumbnails and review

- [x] 3.1 Check lit windows on every floor with the per-placement seed shift and the entrance lantern, lamp and name board parts with their light pools (lit once #156 is applied), and that placement previews show nothing lit. Verify `NightLightRenderTests` for hotels pass and add a hotel preview-unlit case if missing.
- [ ] 3.2 Re-render the hotel build thumbnails from the new models. Verify the build-thumbnails test finds a picture for every hotel and none shows a lit part.
- [ ] 3.3 Render the §8.10 review set from `build_hotels.py`: game camera at 40, 150 and 350 m with the true-pixel crop, close views old and new, bare and Heavy, front and back, Straight and Angled, Regular and Luxurious, and the night render at 21:00. Verify the renders exist and the 150 m render shows no visibly repeating balcony pattern.
- [ ] 3.4 Add a frame-time PlayMode test of a hotel street (10 widest Medium and 2 widest Large hotels, both variants), day and night, against today's hotel numbers and the Medium-tier frame budget. Verify it passes and record the numbers in the task notes.

## 4. Documentation

- [ ] 4.1 Update `docs/accomodations.md` "Hotel assets" (look per variant, the 200,000 budget) and the hotels row of `docs/look-and-feel.md` §5 / §7.5 if measured values differ; note the `SnowBank` piece and `Guest` variants in `docs/engine.md` where hotels are described. Verify the links and figures match the report from 1.7.

## 5. Integration

- [ ] 5.1 Run the full EditMode and PlayMode suites. Verify all pass.
