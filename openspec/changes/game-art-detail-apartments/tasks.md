## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, Unity detail material variants, review set renderer); stop if it is not
- [x] 1.2 Run `NightLightVillageTests` on the current apartment models, day and night, and record frame time, draw calls, batches and triangles to `Builds/TestResults/` as the baseline

## 2. Apartment script on the shared kit

- [x] 2.1 Move `apartment_kit.py` onto `detail_kit` parts: plinth with drip board, plank walls with real openings and 18 cm reveals, corner boards, vertical-board gables with gable window and floor band, keeping the object names and hierarchy of `build_apartments.py`
- [x] 2.2 Windows, shutters, flower boxes, door and entrance (step, canopy, lantern, house number, mat) per look-and-feel §8.6, with one window seed per window across all its panes and seed 0 on lantern glass
- [x] 2.3 Roof per §8.6: shingles, plank soffit, fascia and barge boards, ridge cap, rafter and purlin ends, steel gutters and downpipes, chimney with cap; the Large cross gable with the same parts
- [x] 2.4 Veranda and balconies: deck boards, posts, beam, knee braces, board railings with capping rail, a door onto every balcony; Luxurious side stairs with the same railings
- [x] 2.5 Luxurious variant: cut-stone plinth and garage level, panelled garage doors, larger glazing without shutters, carved railing boards, extra lanterns and a name board
- [x] 2.6 Props from the shared kit on LOD0 (ski rack with skis and poles, bench, sledge, firewood stack, wheelie bins; at least three per design, within 1.5 m of the walls)
- [x] 2.7 Heavy snow in the snow cap objects: roof cap with drooping uneven lip, snow rolls on rails, sills, flower boxes and chimney cap, icicles, banks with gaps at doors and steps (§8.5); LOD1 cap as one loft with 3-point rolls
- [x] 2.8 LOD1 per §8.6 (outline, recessed windows with sills, posts and beams, flat railings, roof slab with fascia; no props, bevels or grid)
- [x] 2.9 Finish and AO bake for every design and LOD through the foundation's pipeline

## 3. Calibrate and convert

- [x] 3.1 Build the Medium Regular and compare with the pilot reference pictures in `docs/look-and-feel/` (close Heavy, 40 m game camera, entrance close); fix differences against the §8.6 measures
- [x] 3.2 Build the other 7 designs and update the script's budget table to 10,000 / 12,000 / 16,000 / 22,000 (LOD1 30 %); trim per the design's order until the report shows every design OK
- [x] 3.3 Render the review set for all 8 designs (close bare and Heavy, front and back, game camera 40 / 150 / 350 m with true-pixel crop, night at 21:00, 512 thumbnail) and check every apartment-models must-have
- [x] 3.4 Export the 8 FBX files over the existing ones and confirm both UV sets, the window seeds and the `AO` colour survive the import

## 4. Unity

- [x] 4.1 Update the 8 prefabs to the shared detail material variants; keep the snow-collecting roof material and the snow level switching
- [x] 4.2 Hide the bank sub-mesh on sides where the placed apartment's floor stands more than 0.5 m above the terrain (on poles)
- [x] 4.3 Re-bake `ApartmentImpostors.asset` and its night mask from the new prefabs and check the impostor glow day and night
- [ ] 4.4 Re-render the 8 apartment build thumbnails with the editor command and check they show no lit window

## 5. Tests and measurement

- [ ] 5.1 Update the apartment model tests: new triangle budgets per design and LOD, props only on LOD0, only shared materials, icicles and banks only at Heavy, glass recessed at least 10 cm
- [ ] 5.2 Run `NightLightVillageTests` day and night on the new models, record the numbers next to the baseline of 1.2, and move the LOD0 switch distance closer if the frame budget is at risk
- [ ] 5.3 Run the apartment placement, pole, night-light and build-thumbnail tests and fix regressions
- [ ] 5.4 Note the measured triangles and village numbers in `docs/look-and-feel.md` §9 where the pilot says the frame-time test is still to do
