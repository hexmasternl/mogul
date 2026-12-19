## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` (shared `art/blender/detail_kit.py`, finish step, AO bake, detail materials, review set) and `game-art-detail-tow-lifts` (`art/blender/lifts/lift_station_kit.py`: concrete base with plinth and steps, operator hut, maze barriers, lift sign) are applied; stop if they are not
- [x] 1.2 Run the chair-lift sandbox profile on the current models and record the 2,000 m Quad triangles, chair rendering time and frame time as the baseline

## 2. Shared tower and carrier parts

- [x] 2.1 Create `art/blender/lifts/lift_line_kit.py` with size-parameterised tower parts: foundation with base flange, tapered 1 m mast segment (top radius = bottom × t), separate 1 m ladder piece, work platform with railing, sheave train with individual wheels (outer 8-sided, inner 6-sided on LOD0, one block on LOD1)
- [x] 2.2 Add size-parameterised carrier parts to `lift_line_kit.py`: grip clamp, hanger arm, restraint bar with footrest (up and down poses)

## 3. Chair-lift models

- [x] 3.1 Move `chair_kit.py` onto `detail_kit` and the shared lift parts, keeping the part names, pivots and the measures of `build_chair.py` (gauge, cable height, grip-to-seat, load line, unloading edge)
- [x] 3.2 Base station: shared concrete base, bevelled steel portal and canopy with panel seams, bullwheel with rim, spokes and hub, machine house with motor and gearbox, loading area with load line and railings, maze barriers, lift sign, operator hut with windows, door and unlit lamp
- [x] 3.3 Top station: the same base, portal, canopy, bullwheel and hut, counterweight tower with weight and guide, unloading ramp with railings, lift sign
- [x] 3.4 Tower heads (support and compression) with crossarm, work platform and sheave trains; export `Tower_Foundation`, `Tower_MastSegment` and the new `Tower_Ladder`
- [x] 3.5 Chairs per type in both bar poses: Double with slats, Triple and Quad padded per place, backrest, armrests, bar with footrest; sitting points unchanged
- [x] 3.6 Heavy snow caps (`_SnowCap_LODn`) on canopy, machine house, counterweight and hut roofs with the drooping lip, snow rolls on station railings
- [x] 3.7 LOD1 per look-and-feel §7.2: station shells, mast plus crossarm, chair as seat plus hanger and bar; no bevels, props or grid
- [x] 3.8 Finish and AO bake every part and LOD through the foundation pipeline; hut windows and lamp carry window seed 0
- [x] 3.9 Update the script's budget table (station 12,000, 20 m tower 1,400, chairs 450 / 520 / 600, LOD1 30 %) and the real-scale checks; trim in the design's order until the report shows every part OK

## 4. Review and export

- [x] 4.1 Render the review set for all three types: close bare and Heavy, base and top, towers of 6 m and 20 m with both heads, chairs in both poses, game camera at 40 / 150 / 350 m with true-pixel crop, night at 21:00 with the stations dark, 512 thumbnails
- [x] 4.2 Export the FBX files over the existing ones and confirm both UV sets and the `AO` colour survive the import

## 5. Unity

- [x] 5.1 Wire `Tower_Ladder` into `ChairLiftModelInfo` and `ChairLiftPrefabBuilder`; swap station prefabs to the detail and snow-collecting detail materials
- [x] 5.2 `ChairLiftView.BuildTowers`: scale mast segment k by t^k in X/Y, place the ladder pieces unscaled on the mast face, use the detail material on the merged tower mesh
- [x] 5.3 `ChairDrawer`: draw chairs with the palette detail material, keeping instancing and the four buckets
- [x] 5.4 Re-render the chair-lift build thumbnails with the editor command and check they show no lit part

## 6. Tests and measurement

- [x] 6.1 Update the chair-lift model tests: new budgets per part and LOD, only shared materials, real-scale measures (bullwheel, seat height, passing gap, sitting points), Heavy snow caps only at Heavy, stations unlit at night
- [ ] 6.2 Re-run the chair-lift sandbox profile: the 2,000 m Quad at full detail within 180,000 triangles and chair rendering within 2 ms; if at risk, move the chair LOD1 switch closer and record the numbers next to the baseline
- [ ] 6.3 Run the chair-lift build, operation and riding tests and fix regressions
