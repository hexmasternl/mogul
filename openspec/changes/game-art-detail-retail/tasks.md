## 1. Preparation

- [ ] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, sign atlas, Unity detail material variants, review set renderer); stop if it is not
- [ ] 1.2 Add a retail village test (50 copies of each design, day and night) and record frame time, draw calls, batches and triangles on the current models to `Builds/TestResults/` as the baseline

## 2. Retail script on the shared kit

- [ ] 2.1 Move `build_retail.py` from the apartment kit onto `detail_kit` parts: plinth with drip board, plank walls (plaster ground floor on the village designs) with real openings and 18 cm reveals, corner boards, keeping `BODY`, `FOOTPRINT`, the object names and hierarchy
- [ ] 2.2 Windows and entrance per look-and-feel §8.6 at each design's size (recessed glass 11 cm, frame, sill, trim; door with step and a lantern), with window seed 0 on every glass and lantern face
- [ ] 2.3 Roof per §8.6: shingles, plank soffit, fascia and barge boards, ridge cap, rafter ends, steel gutters and downpipes
- [ ] 2.4 Display windows on the village designs: recessed glass with mullions and sill, a back board 30–40 cm behind the glass with a non-emissive palette display (Sports shop: jackets on a rail and skis; Ski rental: skis and boards) and a display shelf
- [ ] 2.5 Counter windows on the slope-side designs: opening at 0.95 m, 40 cm counter board, top-hinged shutter propped on two struts, a back wall with skis or jackets; a small display window beside the counter on the Slope-side shop
- [ ] 2.6 Name boards, blade sign and boot-drying sign as bevelled boards with sign atlas cells (add missing cells to the shared atlas source without changing existing ones); lofted striped awning with steel arms and valance on the Sports shop and Slope-side shop
- [ ] 2.7 Props from the shared kit on LOD0 per design (ski and board racks, boot rack, bench, A-frame sign board, sledge, bins; at least three per design, within 1.5 m of the walls)
- [ ] 2.8 Heavy snow in the snow cap objects: roof cap with drooping uneven lip, rolls on sills, awning tops, counter boards and rack rails, icicles, banks with gaps at doors, counter windows and racks (§8.5); LOD1 cap as one loft with 3-point rolls
- [ ] 2.9 LOD1: outline with recessed windows and sills, the counter opening, roof slab with fascia, a flat awning; no props, display items, bevels or grid
- [ ] 2.10 Finish and AO bake for every design and LOD through the foundation's pipeline

## 3. Calibrate and convert

- [ ] 3.1 Build the Sports shop first and check the display, awning and sign in the review set at 40 and 150 m; adjust before converting the others
- [ ] 3.2 Build the other 3 designs and update the script's `BUDGET` table to 10,000 / 6,000 (LOD1 30 %); trim in the order of design Decision 9 until the report shows every design OK (footprint, overhang, front door, budgets)
- [ ] 3.3 Render the review set for all 4 designs (close bare and Heavy, front and back, game camera 40 / 150 / 350 m with true-pixel crop, night at 21:00 showing nothing lit, 512 thumbnail) and the side-by-side with a ski school and a rescue station; check every retail-models must-have
- [ ] 3.4 Export the 4 FBX files over the existing ones and confirm both UV sets, the zero window seeds and the `AO` colour survive the import

## 4. Unity

- [ ] 4.1 Update `RetailPrefabBuilder` and the 4 prefabs to the shared detail material variants; keep the snow-collecting roof material and the snow level switching
- [ ] 4.2 Re-bake `RetailImpostors.asset` and `RetailImpostors.png` from the new prefabs and check the impostors day and night (never glowing)
- [ ] 4.3 Re-render the 4 retail build thumbnails with the editor command and check they show nothing lit

## 5. Tests and measurement

- [ ] 5.1 Update `RetailPrefabTests`: new budgets per design and LOD, props and display items only on LOD0, only shared materials, icicles and banks only at Heavy, display glass recessed at least 10 cm, no retail glass face with a window seed
- [ ] 5.2 Check `NightLightViewTests` still shows retail dark at 21:00; add a retail case if missing
- [ ] 5.3 Run the retail village test day and night, record the numbers next to the baseline of 1.2, and move the LOD0 switch distance closer if the frame budget is at risk
- [ ] 5.4 Run the retail build-mode, details and scenario play tests and the build-thumbnail tests, and fix regressions
