## 1. Preparation

- [ ] 1.1 Check that `game-art-detail-foundation` is applied (`art/blender/detail_kit.py`, finish step, AO bake, detail atlas, `Mogul/PaletteDetail` and its snow-collecting roof variant, review set renderer); stop if it is not
- [ ] 1.2 Record today's numbers as the baseline: the `build_tow.py` report and the tow lift sandbox lines (300 m Button, 900 m and 1,500 m T-bar) with triangles, draw calls and frame time
- [ ] 1.3 Add the atlas cells this change needs if no earlier change added them: `concrete` and a new `ladder` strip (rungs 30 cm apart) in free detail-atlas cells; digit cells 0–9 and a drag-lift pictogram in the sign atlas

## 2. Shared lift-station kit

- [ ] 2.1 Create `art/blender/lifts/lift_station_kit.py` on `detail_kit`: `concrete_base` (plinth, steps), `frame_member` (bevelled steel with panel seams), `operator_hut` (plank walls with real openings, recessed windows, door, lamp, pitched roof with fascia and snow-collecting top), `ramp` with railings, `maze` (posts and rails), `lift_sign` (pictogram and two digit quads as a separate object), `number_plate`; window and lamp glass with window seed 0
- [ ] 2.2 Render a parts sheet of the kit and report triangles per part, so #164 chair lifts can reuse it as is

## 3. Tow lift models

- [ ] 3.1 Move `tow_kit.py` onto `detail_kit` and the station kit, keeping object names, pivots, the 4.5 m bullwheel groove, the sheave tops at the head pivot and the carrier pivots
- [ ] 3.2 Stations: bullwheel with bevelled rim, groove and spokes; frame on a concrete block; motor and gearbox housing; operator hut; start ramp and maze at the base, exit ramp and rope tension weight at the top; lift sign; within today's footprint
- [ ] 3.3 Poles: foundation with bolted flange, mast with the `ladder` strip on UV1, crossarm with two sheave trains (outer wheels modelled), number plate with two digit quads
- [ ] 3.4 Carriers: clamp and spring box, telescopic rod (Button) or cord (T-bar), disc or bar with a dark rubber edge; empty and ridden poses as today
- [ ] 3.5 Heavy snow cap objects for both stations: roof cap with drooping uneven lip, snow rolls on railings, maze rails and sign top, icicles under the hut eaves; LOD1 cap as one loft; no banks
- [ ] 3.6 LOD1 per design D8 (station shells and hut, mast with crossarm and both sheave trains, carrier head, rod and end; no props, bevels or grid)
- [ ] 3.7 Finish and AO bake for every part and LOD; update the budget table to station 8,000 / pole 900 / carrier 200 (authoring 7,600 / 850 / 190) and trim per design D8 until the report shows every part OK and the pivot checks pass
- [ ] 3.8 Render the review set for both types (close bare and Heavy, front and back, game camera 40 / 150 / 350 m with the true-pixel crop, poles of 4.5 and 10 m side by side, carriers close, night at 21:00, both 512 thumbnails) and check every tow-lift-models requirement
- [ ] 3.9 Export the 22 FBX files over the existing ones and confirm both UV sets, the `AO` colour and the window seeds survive the import

## 4. Unity

- [ ] 4.1 `TowLiftPrefabBuilder`: detail material variants, the snow-collecting roof variant on hut roofs, the `_SnowCap` children and the buildings' snow-level switch on both station prefabs
- [ ] 4.2 `TowLiftView`: when merging the poles, rescale the mast vertices' UV1 `v` by the scaled mast height, and point each pole plate's digit quads at the pole's number in the sign atlas
- [ ] 4.3 `TowLiftView`: copy the station sign mesh once per lift and point its digit quads at the lift's number (build order in the resort); keep the number in the presentation only, no save change
- [ ] 4.4 `Mogul/Cable` shader: round shading across the ribbon from its width coordinate and the cable direction, galvanised colour, darker core line, faint lay pattern close up; keep the minimum on-screen width and one draw call; check a chair and a gondola line in the same review
- [ ] 4.5 Re-render the `lift.tow.button` and `lift.tow.tbar` build thumbnails with the editor command and check that nothing is lit

## 5. Tests and measurement

- [ ] 5.1 Update the tow lift model tests: budgets per part and LOD, parts present (base, hut, ramps, maze, sign, tension weight, flange, plate, rubber edge), shared materials only, Heavy snow decoration only at Heavy, nothing lit at night
- [ ] 5.2 Add a test that builds 4.5 m and 10 m poles and checks the rung spacing in UV1 against world height, and a test that the second built lift's sign and a five-pole line's plates show the right digits
- [ ] 5.3 Update the line budget test to 95,000 for the 1,500 m T-bar and re-measure the sandbox lines against the baseline of 1.2; move the LOD0 switch distance closer if a frame budget is at risk
- [ ] 5.4 Run the tow lift line, build tool, riding, levelling and first-lift tutorial tests and fix regressions
