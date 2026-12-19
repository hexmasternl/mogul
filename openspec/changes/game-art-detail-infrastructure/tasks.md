## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, detail atlas with reserved cells, Unity detail material variants, review set renderer); stop if it is not. Note whether `game-art-detail-night-look` is applied (D9).
- [x] 1.2 Add an infrastructure frame-time scene (10 km of road, 10 Large parking lots, 20 bus stops, 40 slopes with markers) and record frame time, draw calls, batches and triangles on the current look, day and night, to `Builds/TestResults/` as the baseline

## 2. Detail kinds

- [x] 2.1 Add the `asphalt` and `concrete` kinds (D2) to the detail atlas source in reserved cells, re-bake the atlas, normal and smoothness maps, and check that no existing cell moved
- [x] 2.2 Add the `road-bank-dirt` palette swatch (D3) to the palette source and re-write the palette atlas

## 3. Blender models

- [x] 3.1 Create `art/blender/infrastructure/build_infrastructure.py` on the shared kit with the edge post and the marker pole and plate (D4, slope-markers); render the review set at 40 / 150 m and check the reflector band and the plate rim read
- [x] 3.2 Lamp post with emissive lens and light pool disc, pay machine, parking entrance sign (D5)
- [x] 3.3 Timber and glass shelters with bench, ceiling light and pool, timetable board, line sign post and plate, Heavy snow caps (D6)
- [x] 3.4 Direction-sign post and layered board (D8), with the arrow and number faces mapped to the digit and sign atlas cells
- [x] 3.5 Skirts and contact strips on every model (§7.14), AO bake and weathering through the foundation pipeline, LOD1 for each model
- [x] 3.6 Run the triangle report against D7 and trim until every model is OK; render the full review set (close, game camera 40 / 150 / 350 m with true-pixel crop, bare and Heavy, night at 21:00)
- [x] 3.7 Export the FBX files to `game/Assets/Mogul/Content/Models/Infrastructure/` and confirm UV0, UV1, the night channels and the `AO` colour survive the import

## 4. Unity: roads

- [ ] 4.1 Add the `InfrastructureMeshSet` asset that references the new meshes and LODs, plus an editor builder that fills it
- [ ] 4.2 Road surface on the detail material: UV0 swatch, UV1 in metres, kind `asphalt`, wheel-track and bank-edge AO in vertex colour, centre line quads (D1, D2)
- [ ] 4.3 Lofted rounded banks with the skirt, the dirty lower edge, ± 15 % deterministic height and LOD profiles; keep the gaps near junctions (D3)
- [ ] 4.4 Draw the edge posts instanced from the mesh set with the LOD1 swap; keep 25 m spacing and `PostsDrawn` (D4)

## 5. Unity: parking lots and bus stops

- [ ] 5.1 Lot surface on the snow-collecting detail variant with the packed-snow cap and the lane mask, `concrete` kerb with contact strip, bay lines over snow (D5)
- [ ] 5.2 Lamp posts (count and placement rule), pay machine and entrance sign drawn instanced, never in a bay or on the entry road, never catching input (D5)
- [ ] 5.3 Bus stops from the mesh set: platform, design from `hash(stop.Id)`, shelter on the far side from the road, line sign with up to three line ids, timetable board; keep `StopShapesDrawn` meaningful (D6)

## 6. Unity: slope markers and direction signs

- [ ] 6.1 `SlopeMarkerView` draws the new pole and rimmed plate meshes, keeping the digit shader, colours, Ignore Raycast layer and batch size
- [ ] 6.2 Add `SlopeSigns` (D8): grouping by start zone, post position outside every zone, boards sorted by number, at most six per post, arrow along the first leg quantised to 8 directions; with edit-mode tests
- [ ] 6.3 Draw the direction signs instanced in `SlopeMarkerView`, with the same refresh triggers as the markers and nothing saved

## 7. Night

- [ ] 7.1 Lamp heads, pools and shelter lights as night kinds 2 and 3 with per-instance seeds, on all night (D9); check that previews and build cards stay dark
- [ ] 7.2 Check that edge-post reflectors, markers and signs never glow at 22:00

## 8. Tests and measurement

- [ ] 8.1 Update road presenter tests (bank segments, posts drawn, shared materials only), parking-lot tests (surface height ≥ 0.5 m still holds, lamp count on a Large lot ≥ 10, nothing in a bay, tap-through), shuttle tests (design stable after load, line ids on the plate) and slope-marker tests (signs per start zone, board order, removal, tap-through)
- [ ] 8.2 Add night-light view cases for lot lamps and shelter lights (lit at 22:00, dark at 12:00, dark in previews)
- [ ] 8.3 Run the frame-time scene day and night, record the numbers next to the 1.2 baseline, and move LOD switch distances closer if the frame budget is at risk
- [ ] 8.4 Run the road, parking-lot, bus-stop and slope build-mode play tests and the save/load tests, and fix regressions
