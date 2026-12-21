# Tasks

Prerequisites: `game-art-detail-foundation` (#152) and `game-art-detail-tow-lifts` (#163) are applied.

## 1. Kit on the shared detail kit

- [x] 1.1 Move `art/blender/lifts/cablecar/cablecar_kit.py` onto `art/blender/detail_kit.py` and `art/blender/lifts/lift_station_kit.py` (tagged faces, finish step, AO bake), keeping the layout constants, standing points and floor areas; verify `build_cablecar.py` still reports every existing geometric check as ok (gauge, saddles, extents, stop points, floor areas, standing points, passing gap).
- [x] 1.2 Add the new budgets to the report (station incl. bullwheel 24,000, 60 m tower 4,500, cabin with doors 3,500, LOD1 within 30 %, 3,500 m line 80,000) and verify the report flags today's models as within budget.

## 2. Stations

- [x] 2.1 Rebuild the base station for all three sizes: concrete base with plinth and steps, bevelled frame and cladding with panel seams, boarding hall with recessed window front, cantilevered platform, drive room with bullwheel, counterweight shaft with visible weights and sheaves, control cabin, maze barriers, lift sign and name board; verify in the close review renders and the report (footprint x −9..+9, y −22..+8, stop point, saddle height, ≤ 24,000).
- [x] 2.2 Rebuild the top station: deck, cantilevered platform, anchorage bay with bollard drums and wound ropes, viewing terrace with railings, control cabin, lift sign, exit; verify the close renders and the report (footprint x −8..+8, y −6..+18, plinth outline unchanged, ≤ 24,000).
- [x] 2.3 Rebuild the bullwheel with rim, spokes and hub; verify its groove radius stays 2.0 m in the report.
- [x] 2.4 Heavy snow cap per station (`_SnowCap` with lip, rolls on railings and terrace, icicles); verify the bare and Heavy close renders and the AO rules (snow-on-snow 1.0).

## 3. Towers

- [x] 3.1 Rebuild `Tower_Foot`, `Tower_Section` and `Tower_Head` from angle profiles with gussets, bolted base plates, the ladder inside each section, saddle shoes, haul-rope rollers and the head platform; verify in the report that every height 15–60 m is whole sections plus head with the saddles at the track ropes, and the 60 m tower is ≤ 4,500 at LOD0.

## 4. Cabins

- [x] 4.1 Rebuild the three cabins and their door poses: rounded body, framed window band on the tinted glass, roof platform with railing, hanger, carriage with wheels on the track ropes; verify in the report floor areas, standing points, wheel position on the ropes, passing gap, closed doors in the wall plane and ≤ 3,500 with doors.

## 5. Unity

- [x] 5.1 Re-export the FBX files under `game/Assets/Mogul/Content/Models/Lifts/CableCar/` with the same names and rebuild the prefabs in `CableCarPrefabBuilder` on the detail materials with the snow cap child; verify the prefabs import with UV1 and the AO colour and `CableCarViewTests` pass.
- [x] 5.2 Keep UV1 and the vertex colour in the merged tower mesh and switch the snow cap by snow level in `CableCarView`; extend `CableCarViewTests` (materials list, channels kept, snow cap on Heavy only) and verify they pass.
- [x] 5.3 Give the generated plinth UV1 in metres, the stone detail kind and the foot weathering on the detail material; add a test that the texture scale is equal on a 4 m and a 20 m plinth and verify it passes.
- [x] 5.4 Verify the night requirement: a PlayMode test at 21:00 finds no lit part on stations, towers and cabins, and the thumbnails show nothing lit.

## 6. Review and measurement

- [x] 6.1 Produce the §8.10 review set from `build_cablecar.py` (game camera 40 / 150 / 350 m with true-pixel crops, old vs. new close views bare and Heavy, front and back, 512 × 512 thumbnails, night) and verify the LOD1 silhouette at 350 m shows stations, tower heads and cabin window bands.
- [x] 6.2 Re-render the three cable car build thumbnails with the editor command and verify they show the new models.
- [x] 6.3 Re-measure the 3,500 m line in the cable car sandbox (triangles and frame time, day and night); verify ≤ 80,000 triangles and no frame-budget regression, write the measured cap into the spec if lower, and move the LOD1 switches closer first if needed.

## Workflow follow-up

- Archive the change, close #167 and move it to Done on the board.
