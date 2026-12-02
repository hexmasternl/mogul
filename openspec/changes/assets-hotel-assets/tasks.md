# Tasks

## 1. Catalogue and add-ons

- [x] 1.1 Add `HotelSize`, `HotelVariant`, `HotelShape`, `HotelAddOn` (flags) and the `HotelDesign` struct in `Mogul.Simulation/Accommodation/Hotels/` (design §1); verify the project compiles and the assembly-boundary test still passes (no `UnityEngine` scene types referenced)
- [x] 1.2 Add `HotelCatalogue` with the 6 designs, ids `hotel.{size}.{variant}`, stories 4/8/20, guest floors 3/7/19, section limits 4/6/8 and allowed add-ons per variant; verify with edit-mode tests: 6 entries, unique ids matching a pinned list, stories and limits equal for both variants of a size, Regular allows exactly pool/sauna/bar/restaurant, Luxurious exactly those plus spa/massage salon/nightclub/sushi restaurant
- [x] 1.3 Add `HotelAddOns.TrySet`; verify with edit-mode tests that every allowed add-on can be switched on and off independently, a Luxurious-only add-on on a Regular design is refused with the set unchanged, and switching add-ons never changes room count
- [x] 1.4 Add a "Hotel assets" entry to `docs/accomodations.md` §2 (3 sizes × 2 variants, stories, Straight/Angled, sections per wing, real room ranges 18–1,330, valley-only placement) and note the add-on list (spa and massage salon separate, nightclub and sushi restaurant new) under the services section for the later services change; verify the doc links to this change's specs and the tables render

## 2. Layout and capacity

- [x] 2.1 Add `HotelLayout` with `WithSections(side, delta)` clamped to `[0, MaxSectionsPerWing]` (design §2); verify with edit-mode tests that wings change independently, adding past the limit and removing below 0 return unchanged layouts with `false`, and the type exposes no way to change stories
- [x] 2.2 Add `HotelGeometry.Build` for Straight and Angled layouts (module dimensions 8/8/12 m, depth 16 m, angled wedge with 15° joint faces, outline polygon); verify with edit-mode tests: module order end cap → sections → entrance → sections → end cap, neighbouring joint edges coincide within 1 mm in both shapes, Straight fronts collinear, Angled wing directions 30° apart with the front on the inside of the bend, end caps at the wing ends after adding/removing sections, closed outline, identical output for repeated calls
- [x] 2.3 Add `HotelCapacity.Rooms` and `Guests`; verify with edit-mode tests: Small with no sections 18 rooms / 36 guests, Medium 2+3 sections 182 rooms in both shapes and variants, Large 8+8 sections 1,330 rooms

## 3. Placement solver

- [x] 3.1 Add `IMapRegions` and implement it on `MapRegions` without changing its behaviour; verify the existing terrain generation and `MapAudit` tests still pass
- [x] 3.2 Implement `HotelPlacement.Evaluate` with `HotelPlacementResult` and `HotelPlacementIssue` (design §5: per-module quads, 2 m sampling, valley check, 5° at field-spacing baseline, 1.5 m range, priority OutsideMap > OutsideValley > TooSteep > TooUneven, floor at the highest sample, outline returned); verify with edit-mode tests on synthetic fields and regions: flat valley valid, 2° with 0.8 m relief valid, end cap on apron → OutsideValley, wing off the map → OutsideMap, 8° bank under one wing → TooSteep, wide Large on an even 3° slope dropping 2.5 m → TooUneven, an Angled hotel whose angled wing alone reaches a steep patch → TooSteep while the same Straight layout is valid, adding a section onto a slope turns valid into TooSteep and removing it restores validity, floor equals the highest sample with no sample above it, two identical calls equal
- [x] 3.3 Add a performance test evaluating a widest Large placement 1,000 times; verify the mean is under 0.3 ms per call in the editor
  - Result: 0.26 ms per widest Large (Angled, 8 + 8) in the editor on Mono, against the real `MapRegions`. Two choices keep it there: the valley check walks the outline every 2 m instead of every sample (the valley is everything below the valley edge line between the side margins, so a footprint is in the valley exactly when its outline is), and the 5° check reads the gradient of the height cell under each sample (one grid spacing, as design §5 asks) from the four corners already loaded for the altitude, instead of four more lookups. The first version took 1.14 ms.

## 4. Shared building snow

- [x] 4.1 Check whether `assets-apartment-assets` §3 and `game-play-scene` snow/palette tasks are done; create or rename to `BuildingSnowLevel`, `BuildingSnow.Classify`, `BuildingRoof_{None,Light,Moderate,Heavy}.mat` and the `FIXED` `SnowLit` mode exactly as design §7 describes; verify the `BuildingSnow` threshold tests (0, 0.99, 1, 9.99, 10, 29.99, 30, 45 cm) and the `SnowLit` `FIXED` play-mode test pass
- [x] 4.2 Add `IBuildingSnowView` and `BuildingSnowPresenter` (replacing or creating instead of `ApartmentSnowPresenter`); verify with a play-mode test that a registered fake view gets Moderate in a new game, Heavy after 15 cm of new snow, and that a view with an override keeps its level
  - Result: `assets-apartment-assets` §3 and the `game-play-scene` SnowLit/palette tasks were done, so these are renames in the apartment code: `ApartmentSnowLevel` → `BuildingSnowLevel`, `ApartmentRoof_*.mat` → `BuildingRoof_*.mat` (GUIDs kept, so prefabs and FBX remaps still point at them), `ApartmentSnowPresenter` → `BuildingSnowPresenter` (script GUID kept, so the scenes keep the component). The roof materials and coverage moved to `Mogul.Editor.Buildings.BuildingContent`; `ApartmentContent` forwards to it. FBX roof slots named `MogulBuildingRoof` (hotels) or `MogulApartmentRoof` (apartments) both import as `BuildingRoof_Moderate`. Views register in `BuildingSnowViews`; `ApartmentView` implements `IBuildingSnowView`. Threshold, FIXED-mode, apartment view, impostor and presenter tests pass.

## 5. Modular kit and models

- [ ] 5.1 Build the shared joint profile and the Regular kit in Blender through the MCP server in `art/blender/buildings/hotels/hotels.blend` (design §3: end caps left/right, section, straight and angled entrance; Ground, Guest, Roof, SnowCap pieces; 2 m window grid; 22° roof, hipped end caps, mitred angled roof), with build scripts saved as `build_*.py`; verify with `look` renders of a Straight and an Angled test assembly at close range showing no seams, and a Blender script reporting piece heights (4.5 / 3.2 m), joint profile matches and triangle counts within the design §3 budgets
- [ ] 5.2 Build the Luxurious kit on the same profiles (stone ground floor, porte-cochère, deeper glass-and-timber balconies, copper trim) and add the missing palette swatches to `MogulPalette.png`; verify with the same Blender report and a side-by-side `look` render of Regular and Luxurious Small with the same layout
- [ ] 5.3 Make LOD1 for every piece; verify the Blender report shows each LOD1 within 25% of its LOD0
- [ ] 5.4 Show the user `look` renders of Small, Medium and Large in both variants and both shapes at Moderate snow from the default game camera angle and apply their feedback; verify the user approves the set before export
- [ ] 5.5 Export `Hotel_{Variant}_{Module}.fbx` to `game/Assets/Mogul/Content/Models/Buildings/Hotels/` with pivots at the front-left joint corner, front +Z, 1 unit = 1 m, and create the `HotelKitSet` asset mapping variant × module × piece × LOD to meshes; verify with an editor test that every entry exists, story heights and joint vertices match within 1 mm, only palette and roof materials are used, and the FBX files are stored in LFS

## 6. Assembly and presentation

- [ ] 6.1 Implement `HotelAssembler` (design §4: stack Ground, Guest × guest floors, Roof, SnowCap per module from `HotelGeometry`; combine into LOD0/LOD1 body and SnowCap meshes with 32-bit indices; generated LOD2 boxes; `LODGroup` 20% / 5% / 0.5%); verify with play-mode tests: widest Large LOD0 ≤ 120,000 triangles including SnowCap, LOD1 ≤ 25% of LOD0, LOD2 ≤ 64 triangles per module, one renderer per LOD with two submeshes, and rebuilding after a section change replaces the meshes without leaking the old ones
- [ ] 6.2 Add the plinth skirt along the placement outline (design §6) merged into the body mesh; verify with a play-mode test on a field varying 1 m that the skirt bottom is at or below the terrain along the whole outline and its top equals the floor altitude
- [ ] 6.3 Add `HotelView` (layout, add-ons, `IBuildingSnowView`, `SetSnowLevelOverride`) that swaps the roof submesh `sharedMaterial` on all LODs and toggles SnowCap; verify with play-mode tests that each level gives the right shared material and cap state on every LOD, no material instances are created, and add-on changes leave the meshes untouched

## 7. Integration check

- [ ] 7.1 Build `HotelGallery.unity` with every size × variant × shape at 0, 2 and maximum sections per wing, placed by `HotelPlacement` on a flat synthetic valley, plus one invalid placement per reason shown with its label, and a snow-level cycle button; verify in a review screenshot that the user can tell sizes and variants apart, the entrance is visible, joints show no seams, the Angled bend is closed front and back, and walls stay clear at Heavy
- [ ] 7.2 Place 10 widest Large and 30 mixed hotels at Heavy snow in the base map's valley in a profiling scene; verify on the Medium quality tier that terrain, trees and buildings together stay within the 4 ms frame budget (engine.md §10)

## Workflow follow-up

- Follow up with a hotel build tool change (preview ghost, rotation, shape toggle, per-wing section +/− buttons, add-on toggles, Confirm/Cancel, occupancy against roads, trees and other buildings) that uses `HotelLayout`, `HotelAssembler` and `HotelPlacement` and enables hotels in the Accommodation build menu.
- Follow up with prices, upkeep and guest effects for hotel add-ons in the accommodation services change.
- Archive this change after review, and sync `hotel-catalogue`, `hotel-layout`, `hotel-models` and `hotel-placement` into `openspec/specs/`.
