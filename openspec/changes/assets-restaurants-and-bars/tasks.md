# Tasks

## 1. Catalogue

- [x] 1.1 Add `VenueKind`, `VenuePlacementClass` and the `VenueDesign` struct (building size, terrace size, places, derived full footprint) in `Mogul.Simulation/Services/FoodAndDrink/` (design §1); verify the project compiles and the assembly-boundary test still passes (no `UnityEngine` scene types referenced)
- [x] 1.2 Add `VenueCatalogue` with the 11 designs and ids from the design §1 table; verify with edit-mode tests: 11 entries, 5 restaurants / 3 bars / 3 dancings, unique ids matching a pinned list, exactly the Alpine hut, Panorama restaurant, Mountain lodge and Après-ski dancing are Mountain, every Mountain design has a terrace and terrace places > 0, every design without a terrace has 0 terrace places, and the full footprint covers building and terrace with the terrace at +Z
- [x] 1.3 Add a "Food and drink buildings" section to the docs (a new `docs/food-and-drink.md` linked from game plan §8) with the 11 designs, their placement classes, the valley and mountain limits and the provisional seat counts; verify the doc links to this change's specs and the tables render

## 2. Placement solver

- [x] 2.1 Implement `VenuePlacement.Evaluate` with `VenuePlacementResult` and `VenuePlacementIssue` (design §2: rotated full footprint, 1 m sampling, 2 m-baseline steepness, valley region check for the Valley class, class limits 5° / 1.5 m and 35° / 15 m, priority `OutsideMap` → `OutsideValley` → `TooSteep` → `TooUneven`, floor at the highest sample, plinth outline); verify with edit-mode tests on synthetic `HeightField`s and `IMapRegions`: Village pub on a flat valley (valid), Disco partly on the apron (`OutsideValley`), Nightclub with an 8° bank (`TooSteep`), Regular restaurant on 2° with 0.8 m relief (valid), Alpine hut on an even 30° slope facing downhill (valid), Panorama on a flat valley (valid), terrace over a 40° cliff (`TooSteep`), Mountain lodge on 30° facing downhill (`TooUneven`), a footprint over the map edge (`OutsideMap`), and two identical calls returning identical results
- [x] 2.2 Add the mountain pole grid with `VenuePole` and bracing (design §3: rows and columns ≤ 4 m apart, building and terrace corners included, 0.3 m inset, 0.5 m embed, `Hidden` under 0.05 m, `BraceTo` for poles over 4 m); verify with edit-mode tests that a Mountain lodge has a pole at every building and terrace corner with neighbours ≤ 4 m apart, feet are at or below the terrain on a 30° slope, downhill poles are longer than uphill ones, and every pole longer than 4 m has a brace target
- [x] 2.3 Add a performance test that evaluates a Mountain lodge placement 1,000 times on a sloped field; verify the mean time is under 0.2 ms per call in the editor

## 3. Models

- [x] 3.1 Add the missing palette swatches (emissive warm white, magenta and cyan, parasol red, deck timber) to `MogulPalette.png`; verify the existing palette and SnowLit tests still pass and an editor test finds the new swatches
- [x] 3.2 Build the 2 valley restaurants, 3 bars and 2 valley dancings in Blender through the MCP server (design §4) in `art/blender/buildings/food-and-drink/food-and-drink.blend`, each with LOD1 and `SnowCap_Heavy`, build scripts saved as `build_*.py`; verify with `look` renders, a Blender script that reports wall bounds against the footprints and triangle counts within the models spec budgets, and `git check-attr` putting the `.blend` in LFS
- [x] 3.3 Build the 3 mountain restaurants and the Après-ski dancing with their terraces, railings, furniture, parasols and the outdoor DJ booth (design §4), each with LOD1 and `SnowCap_Heavy`; verify with `look` renders at close range and the same Blender report (deck within the terrace footprint, 30,000-triangle budget)
- [x] 3.4 Render all 11 designs side by side at Moderate snow from the default game camera angle and review them; verify every design can be told apart, the schnitzel sign and the dancings' lit entrances are visible, and record the render path in this task (the user should look at it before the models are final)
  - Render: `art/blender/buildings/food-and-drink/food_and_drink_game_camera_150m.png` (pitch 42°, vertical FOV 60°, 150 m, Moderate roofs, LOD0; front row valley restaurants and bars, middle row Après-ski bar and the two dancings, back row the mountain venues). Awaiting the user's look before the models are final.
- [x] 3.5 Export `Venue_{Name}.fbx` (LOD0, LOD1, Heavy cap) to `game/Assets/Mogul/Content/Models/Buildings/FoodAndDrink/` with 1 unit = 1 m, pivot at the full footprint centre and floor, front +Z; verify the files import without scale or rotation warnings and are stored in LFS

## 4. Prefabs and presentation

- [x] 4.1 Add `VenueView` implementing `IBuildingSnowView` (roof material swap, `SnowCap_Heavy` toggle, impostor rect) and register it with `BuildingSnowPresenter` (design §6); verify with play-mode tests that each level sets the right shared roof material and cap state with no material instances, a new game shows Moderate, an override to None holds regardless of depth, and terrace renderers never use a roof material
- [ ] 4.2 Add the plinth builder for valley venues and the instanced pole and brace renderer for mountain venues (design §2–3); verify with play-mode tests that the plinth reaches the ground on every side for a valley venue on 1.2 m relief, and that mountain poles and braces render instanced with feet at or below the terrain on a 30° slope
- [ ] 4.3 Bake impostors for every design at every snow level into one 44-cell atlas, poles hidden (design §5); verify the atlas has 44 cells and a play-mode test confirms the rect changes from Moderate to Heavy
- [ ] 4.4 Create the 11 prefabs (root with `VenueView` and `LODGroup`, children `Body`, `SnowCap_Heavy`) and the `VenuePrefabSet` asset mapping every catalogue id to its prefab; verify with an editor test that iterates the catalogue: every id has a prefab, LOD0/LOD1 budgets hold, walls and deck fit the footprints, only palette and roof materials are used, and the impostor has ≤ 12 triangles

## 5. Integration check

- [ ] 5.1 Build `FoodAndDrinkGallery.unity` with the valley designs on a flat synthetic valley and the mountain designs on 20° and 30° synthetic slopes, at every snow level, placed by `VenuePlacement`, plus one invalid placement per reason; verify in review screenshots that all 11 designs are told apart, walls and terrace decks stay clear at Heavy, and poles meet the ground with long poles braced
- [ ] 5.2 Add 40 venues (all 11 designs, mountain ones on steep valid ground) at Heavy snow to the profiling scene; verify on the Medium quality tier that terrain, trees and buildings together stay within the 4 ms frame budget (engine.md §10), and record the numbers in this task

## Workflow follow-up

- Follow up with a food and drink build tool change (build menu entry, preview ghost, rotate button, validity reason, Confirm/Cancel, occupancy against trees, roads, pistes, lifts and buildings) that calls `VenuePlacement`, and decide there whether mountain venues must be near a lift station or piste.
- Follow up with a food and drink economy and visitor change (prices, staff, lunch and après-ski behaviour, final seat counts, noise).
- Archive this change after review, and sync `food-and-drink-catalogue`, `food-and-drink-models` and `food-and-drink-placement` into `openspec/specs/`.
