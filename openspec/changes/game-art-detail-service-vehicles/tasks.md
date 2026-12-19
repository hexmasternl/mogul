## 1. Preparation

- [x] 1.1 Check that `game-art-detail-foundation` is applied (`art/blender/detail_kit.py`, finish step, AO bake, detail atlas, `Mogul/PaletteDetail`, review set renderer); stop if it is not
- [x] 1.2 Record today's numbers as the baseline: the `build_vehicles.py` report and a play-mode scene with 6 groomers away at 21:00 and 6 snowmobiles riding (frame time, draw calls, triangles) to `Builds/TestResults/`
- [x] 1.3 Check whether `game-art-detail-staff-uniforms` is applied and note which `MechanicView` seat placement is in use (decision 7)

## 2. Vehicle models in Blender

- [x] 2.1 Move `art/blender/vehicles.py` onto `detail_kit` (`cbox`, `tube`, `loft`, `beam`), keeping `NAMES`, dimensions, pivots and object naming; tag faces with palette swatch and detail kind per design decision 3
- [x] 2.2 Piste groomer: bevelled red body, tall cab with dark glass band, seat and dashboard inside, roof light bar with work lights and beacon, engine hood with grille, front blade on hydraulic arms with cylinders, two tracks with track bars, 5 road wheels and drive sprocket each, tiller with rubber finisher; within the existing size limits
- [x] 2.3 Winch groomer: the groomer plus cable drum on the rear deck, boom with fairlead and short cable end; a new `Vehicle_WinchGroomer` entry in `NAMES` with the groomer's pivot
- [x] 2.4 Snowmobile: cowling with windscreen, headlight and vents, two-person seat with grab handle, handlebars with hand guards, front skis on suspension arms with shocks, rear track under the tunnel, tail light, snow flap; empties `Seat` and `Hitch`; check the handlebar position against the worker's resting-sitting pose (decision 8)
- [x] 2.5 Rescue sled: `rescue-orange` akja tub, side rails on posts, foot cover with two straps over the rear 40 %, A-frame tow bar to `Hitch`; empty `Load` over the open head end
- [x] 2.6 Lamp objects `<Name>_Lamps_LOD0/LOD1` per vehicle with the lenses of decision 5, tagged with palette colours for white, red and amber
- [x] 2.7 LOD1 for every vehicle per decision 11 (body, glass band, tracks as belts, blade and tiller; snowmobile body, windscreen, skis, track; sled tub and rails)
- [x] 2.8 Finish and AO bake every part and LOD (with a ground plane, no snow cap); update the budget table to 8,000 / 9,000 / 2,500 / 3,500 at LOD0 and 30 % at LOD1, and trim per decision 11 until the report shows every vehicle OK within the size limits
- [x] 2.9 Render the review set per look-and-feel §8.10 for each vehicle: game camera 40 / 150 / 350 m with the true-pixel crop, close views old and new, front and back, a worker figure seated on the snowmobile, the sled from above, and a 21:00 night render with the lamps lit and one with them off; check every `service-vehicle-models` requirement
- [x] 2.10 Export the four FBX files (the three existing ones over themselves, plus `Vehicle_WinchGroomer.fbx`) and confirm both UV sets, the `AO` colour, the lamp objects and the marker empties survive the import

## 3. Unity

- [x] 3.1 `ServicePrefabBuilder`: build the four vehicle prefabs on the detail material, with the lamp children on LOD0 and LOD1 and the marker transforms; point `ServiceVehiclePrefabSet` at the new winch groomer prefab
- [x] 3.2 Remove the geometry building from `WinchGroomerMesh` (retire the class if nothing else uses it) and delete `Vehicle_WinchGroomer_LOD0.asset` and `Vehicle_WinchGroomer_LOD1.asset`
- [x] 3.3 Add the shared `VehicleLamp` emissive material and `ServiceVehicleView.SetLamps(bool)`, which swaps the lamp objects' shared material on both LODs and exposes the `Seat`, `Hitch` and `Load` transforms
- [x] 3.4 `GroomerPresenter`: call `SetLamps` together with the existing spot lights and beacon (on while away, off when parked)
- [x] 3.5 `MechanicView` / `MechanicPresenter`: place the seated figure at the `Seat` transform instead of `SeatHeight`, and light the lamps while riding and unlight them when parked; verify in a play-mode scene at the fastest speed and record a screenshot in the task notes

## 4. Tests and measurement

- [x] 4.1 Update the vehicle model tests: budgets per vehicle and LOD, size limits, shared materials only, lamp objects on both LODs, marker transforms present (`Load` inside the tub), no snow cap object
- [ ] 4.2 Update the groomer light tests: lenses lit while away and unlit when parked, together with the spot lights and beacon
- [ ] 4.3 Update the mechanic riding tests: figure at the seat point, lamps lit while riding and unlit while parked at a station
- [ ] 4.4 Re-run the 6-groomer / 6-snowmobile scene against the 1.2 baseline and record the result; move the LOD0 switch distance closer if a frame budget is at risk
- [ ] 4.5 Run the grooming, winch grooming, maintenance and service building play tests and fix regressions
