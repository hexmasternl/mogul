## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (shared `art/blender/detail_kit.py`, finish step, AO bake, Unity detail material, triangle report, review set renderer); stop if it is not
- [x] 1.2 Add the full-car-park measurement test (four full default Large lots, 40 cars on the road, a 4-bus line; game camera at 150 m and 350 m; 12:00 and 21:00) and record frame time (CPU and GPU), draw calls, batches and triangles on today's boxes to `Builds/TestResults/cars-and-buses.txt` as the baseline

## 2. Shader and material

- [x] 2.1 Add `_PaintTint` (default white) to the shared detail material, multiplying the swatch colour where vertex colour B is 1; check a non-vehicle converted model renders unchanged
- [x] 2.2 Add the vehicle-light switch: light-lens faces render with the `lit` emission when the draw is marked lit and the night-light "on" signal of `NightLightPresenter` is set, and with their lens swatch otherwise

## 3. Road vehicle script

- [x] 3.1 Create `art/blender/vehicles/build_road_vehicles.py` on `detail_kit`, with the game frame (origin on the ground at the footprint centre, front towards −Y), a `BUDGET` table (car 2,500 / 750 / 120, bus 4,000 / 1,200 / 150) and the foundation's report
- [x] 3.2 Hatchback: lofted body at 3.9 × 1.75 × 1.5 m with bonnet, raked windscreen, steep tail, wheel arches, inset glass in `cab-glass`, head and tail light lenses as their own submesh, bumpers, mirrors, plain number plates, bevels; paint faces on the neutral swatch with paint mask B = 1
- [x] 3.3 Estate (4.7 × 1.8 × 1.5 m, long roof to an upright tailgate) and Van (5.4 × 2.0 × 2.4 m, tall one-box with a short nose and a sliding-door seam) from the same parts
- [x] 3.4 Wheels as separate parts: tyre in `rubber` with a 5-spoke `steel` rim (12 sides on LOD0, 8 on LOD1)
- [x] 3.5 Roof box (`graphite` loft) and ski rack (`steel` bars with three or four pairs of skis) as separate small models with LOD0 and LOD1, and a per-model roof mount height
- [x] 3.6 Shuttle bus: 12 × 2.5 m, roof at 3.2 m with the air-conditioning hood; body with paint mask (alpine blue), white band on `snow`, roof in `concrete`; windscreen, six side windows per side, front and middle doors with recessed seams, destination board in the light submesh, wheel arches over six wheels, ski box at the back
- [x] 3.7 LOD1 (6 body sections, inset window band, 8-sided wheels, no mirrors, rims or small bevels) and LOD2 (bevelled block with window band, wheel blocks and two light quads) for every model
- [x] 3.8 Finish and AO bake through the foundation's pipeline; make sure the paint mask survives the bake (AO only writes R)

## 4. Calibrate, review and export

- [x] 4.1 Build the Estate first and check silhouette, paint and glass in the review set at 40 and 150 m against today's box; adjust before building the others
- [x] 4.2 Build all models, trim in the order of design Decision 10 until the report shows every model within budget
- [x] 4.3 Render the review set for every model (close views old and new, game camera at 40 / 150 / 350 m with true-pixel crops, the three cars side by side in one colour, eight random car colours and roof loads, night at 21:00 with lights on and off)
- [x] 4.4 Export `Vehicle_Car_Hatchback`, `Vehicle_Car_Estate`, `Vehicle_Car_Van`, `Vehicle_CarRoofBox`, `Vehicle_CarSkiRack` and `Vehicle_ShuttleBus` to `game/Assets/Mogul/Content/Models/Vehicles/` and confirm UV sets, AO, detail kind, paint mask and the light submesh survive the import

## 5. Unity

- [x] 5.1 Change `CarMeshes` to return the imported meshes per model and LOD (keeping `SizeOf`), and remove the box-building code
- [x] 5.2 Change `InfrastructurePresenter` to draw cars per model, colour and LOD with the shared detail material and the palette colour as `_PaintTint` per draw, choosing each car's LOD by camera distance (80 m and 250 m, 5 m hysteresis)
- [x] 5.3 Split each list's light submesh into lit and unlit draws: lit for cars driving in, out or through, unlit for parked cars
- [x] 5.4 Draw roof boxes and ski racks on cars from `hash(car.Id) mod 10` (0–4 none, 5–7 box, 8–9 rack; Vans box or none) at LOD0 and LOD1
- [x] 5.5 Draw buses with the bus model at their LOD with `brand` as paint, standing on the road (drop the 1.6 m box offset), lights lit during service hours and unlit while waiting; keep bus picking working as before
- [x] 5.6 Remove the orange bus material; add a "Shuttle bus paint: `brand`" note to the Car palette section of `design-system/mogul-design.md`

## 6. Tests and measurement

- [x] 6.1 Update `InfrastructureViewTests`: each model's size, origin and facing, all models drawn, buses drawn and selectable
- [x] 6.2 Add tests: triangle budgets per model and LOD, LOD chosen by distance, one shared material for all cars and buses, roof loads stable for a car id and never a rack on a Van, lights lit only for driving cars and in-service buses at night, nothing lit by day
- [x] 6.3 Run the full-car-park measurement day and night, record it next to the baseline of 1.2, and move the LOD distances closer if the 1.0 ms CPU / 1.0 ms GPU budget is at risk
- [ ] 6.4 Run the car, parking lot, shuttle, save and night-light tests and fix regressions
