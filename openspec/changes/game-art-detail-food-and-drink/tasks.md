# Tasks

## 1. Prerequisites and venue parts

- [x] 1.1 Confirm `game-art-detail-foundation` (#152) and `game-art-detail-night-look` (#156) are applied on `development` (shared `art/blender/detail_kit.py`, detail material, interior atlas, facade-light tag); verify by importing `detail_kit` in Blender 5.2 and finding the night-look tag and busy interior cells in the shared shader
- [x] 1.2 Rewrite `art/blender/buildings/food-and-drink/venue_kit.py` as a layer over `detail_kit.py`: name board and letters on the sign atlas, terrace deck with railing, furniture sets (table with chairs, long table with benches, standing table, deck chair), parasol, heater, string-light run, menu stand, neon strip, rope barrier, barrels and crates, DJ stage with truss, DJ booth, speakers, snow-block dome; verify with a parts sheet render and a triangle count per part
- [x] 1.3 Extend the build report to check every venue and LOD against the budgets of design decision 7 (20k / 32k / 45k / 55k, LOD1 within 25 %, poles excluded), that walls, terrace and props lie within the catalogue footprint, that every venue has a name board and at least three tagged identifying props, and that neon swatches appear only on the Disco, Nightclub and Karaoke Bar; verify the report fails on a deliberately broken test design

## 2. Valley restaurants

- [x] 2.1 Rebuild the 10 valley restaurants (Pizzeria, Bierstube, Schnitzel Paradise, Käsestube, Burger Shack, Gasthof zur Post, Steakhouse, Asia Noodle Bar, Gourmet "Edelweiss", Crêperie) with a ground-floor window front, a front terrace and menu stand inside the footprint, their identifying features and Heavy snow per look-and-feel §8.5; verify with the build report and the §8.10 close renders (old vs new, bare vs Heavy)

## 3. Bars, pubs and night venues

- [x] 3.1 Rebuild the bars and pubs (Village Pub, Lounge Bar, Après-ski Bar, Schnapps Hütte, Vinothek, Irish Pub, Igloo Bar with snow-block pattern and ice bar) with hanging signs, barrels or crates, string lights and frosted windows; verify with the build report and close renders
- [x] 3.2 Rebuild the night venues (Disco, Nightclub, Karaoke Bar) with darker facades, neon strips, a lit sign or marquee and a rope barrier; verify with the build report (neon check) and close renders

## 4. Mountain and slopeside venues

- [x] 4.1 Rebuild the Alpine hut, Panorama restaurant, Mountain lodge and the legacy Après-ski dancing with stone ground floors, dark weathered timber, furnished terraces, deck chairs and ski racks, terraces clear of snow; verify with the build report and close renders bare and Heavy
- [x] 4.2 Rebuild the Mountain Party Alm (stage under a lighting truss) and Snow Lounge (DJ booth) with wrap-around terraces, standing tables, benches, string lights, umbrellas and an open dance area, and export the `PartyAnchor_*` and `PartyArea_*` empties (also on the Après-ski dancing); verify the empties are present in the FBX and the budgets hold with the party running

## 5. Unity prefabs, night and party

- [x] 5.1 Re-export all 26 `Venue_<Name>.fbx` with UV set `Detail` and the `AO` colour, update `VenuePrefabBuilder` to use the shared detail material and the ~120 m LOD0 switch distance, and re-bake `VenueImpostors`; verify every prefab builds, the impostors still use 24 triangles or fewer, and the EditMode venue model tests pass
- [x] 5.2 Tag name boards, menu stands, string lights, heaters and neon strips as night-look facade lights with the building's seed, pick the busy interior cells for venue windows, and add entrance light pools; verify with PlayMode tests: the Village Pub lit at 21:00 and dark at 23:30, the Alpine hut dark at 19:30, previews and build cards dark at 21:00
- [x] 5.3 Change `VenuePartyRig` to place the DJ and lamps on the model's `PartyAnchor_*` empties, keep partygoer spots inside the `PartyArea_*` rectangles, and drive the slopeside string lights from the party state; verify with a PlayMode test that at 17:00 the DJ and lamps sit on the stage and truss, the string lights glow, and no partygoer overlaps furniture, the stage, booth or walls

## 6. Performance, review and docs

- [x] 6.1 Run the frame-time test with a village of 200 mixed venues on the Medium tier at 12:00 and 21:00; verify both stay within the 4 ms buildings budget and the draw call count is equal; if not, move the LOD0 switch distance closer and re-run
- [ ] 6.2 Render the look-and-feel §8.10 review set (game camera at 40, 150 and 350 m with true-pixel crops, the 25 buildable designs side by side, night at 21:00, build thumbnails) and verify every design is distinguishable and every §7.6 must-have is visible
- [ ] 6.3 Update `docs/food-and-drink.md` (look per design, group looks, budgets, night look of venues, party set) and verify its links and figures match the specs and the build report

## Workflow follow-up

- Archive the change after review; close #159 and move it to Done on the board.
