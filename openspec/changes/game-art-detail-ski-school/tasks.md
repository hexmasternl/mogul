## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, Unity detail material variants, review set renderer); stop if it is not
- [x] 1.2 Record today's triangle report and review renders of the school and the garden as the baseline

## 2. Ski school building

- [x] 2.1 Move `ski_kit.py` onto `detail_kit` parts, keeping the ski-school-specific helpers (lettering, mixed rack, netting run, conveyor section) and the object names
- [x] 2.2 Walls per look-and-feel §8.6 at the school's size: roughcast plinth with drip board, mid-grey roughcast ground floor, plank upper floor, corner boards, vertical-board gables with gable windows
- [x] 2.3 Recessed windows (glass 11 cm behind the face) with frame, mullion, sill and trim, `instructor-orange` louvre shutters, panelled entrance door with step, unlit lantern (seed 0) and mat
- [x] 2.4 Roof with shingles, soffit, fascia, ridge cap, rafter ends, steel gutters and downpipes, and a chimney
- [ ] 2.5 Meeting point: braced canopy on posts with orange fascia, two benches, ski and board racks with gear, the instructors' notice board under its small roof; "SKI SCHOOL" board with orange letters and frame
- [ ] 2.6 Props on LOD0 within 1.5 m of the walls (at least three besides racks and benches: sledge, firewood stack, wheelie bins)
- [ ] 2.7 Heavy snow cap: roof and canopy cap with drooping lip, rolls on rails, sills, sign board and bench backs, icicles, banks with a gap at the entrance (§8.5); LOD1 cap as one loft
- [ ] 2.8 LOD1 (outline, recessed windows, posts and canopy, roof slab with fascia; no props, bevels or grid), finish and AO bake; budget 14,000 / 30 %

## 3. Ski garden

- [ ] 3.1 Netting with sag (4 segments per span, 10 cm top sag, 4 cm bottom), top rope, bevelled capped posts; LOD1 one sagging pair per span
- [ ] 3.2 Magic carpet: side walls with capping rail, hoops every 2 m with ridge rail, solid canopy over the 4 m loading end, ramps, drive housing and stop sign, all cut at the 2 m conveyor sections; LOD1 simplified
- [ ] 3.3 Boards without faces: replace Bear with the `Arch` board, remove eyes, noses and mouths from Sun, Snowman and Star; keep the 1.1 × 1.25 m holes
- [ ] 3.4 Figures as `SkiGarden_Figure_<Name>_LOD0/_LOD1` with foot-centre pivots: six slalom gates (red and blue), two arches, one plastic tunnel, in the skiing area away from the conveyor and entrance
- [ ] 3.5 Heavy snow on board and figure tops, hoop ridge and canopy; belt clear; rebuild `SkiGarden_LOD2`
- [ ] 3.6 Finish and AO bake; budget 20,000 / 30 %; trim per design decision 9 until the report is OK

## 4. Review and export

- [ ] 4.1 Render the review set for both models (close bare and Heavy, front and back, game camera 40 / 150 / 350 m with true-pixel crop, night at 21:00 with nothing lit, 512 thumbnail) and check every ski-school-models requirement
- [ ] 4.2 Export `SkiSchool.fbx` and `SkiGarden.fbx` over the existing ones and confirm both UV sets and the `AO` colour survive the import

## 5. Unity

- [ ] 5.1 `SkiSchoolPrefabBuilder`: shared detail material variants, the new `Figures` group for `SkiGarden_Figure_*`, `Arch` instead of `Bear`
- [ ] 5.2 `SkiGardenView`: stand each figure on its own sampled terrain height like the boards; check the canopy and hoops follow the conveyor on a 25 % slope
- [ ] 5.3 `SkiSchoolView`: hide the school's bank on sides where the floor stands more than 0.5 m above the terrain
- [ ] 5.4 Re-bake `SkiSchoolImpostors.png` for the four snow levels and re-render `service.ski-school.png`; check nothing is lit

## 6. Tests

- [ ] 6.1 Update `SkiSchoolPrefabTests` and `SkiSchoolPaletteTests`: new budgets, shared detail materials only, props and figures only on LOD0 where specified, icicles and banks only at Heavy, no faces on boards and figures
- [ ] 6.2 Run `SkiSchoolPresentationTests`, `SkiSchoolBuildModeTests`, `SkiSchoolSaveEndToEndTests` and the night-light tests, and fix regressions
