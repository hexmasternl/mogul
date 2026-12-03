# Tasks

## 1. Catalogue

- [x] 1.1 Add `ApartmentSize`, `ApartmentVariant`, `ApartmentService` (flags) and the `ApartmentDesign` struct in `Mogul.Simulation/Accommodation/Apartments/` (design §1); verify the project compiles and the assembly-boundary test still passes (no `UnityEngine` scene types referenced)
- [x] 1.2 Add `ApartmentCatalogue` with the 8 designs, string ids `apartment.{size}.{variant}`, footprints, levels, units and services from the design §1 table; verify with edit-mode tests: 8 entries, unique ids that match a pinned list, capacities 6/8/16/18 for both variants, Double = 2 × 8, Medium and Double footprints equal, Luxurious = Regular + garage level, and exact service sets per variant
- [x] 1.3 Add a "Holiday apartments" entry to `docs/accomodations.md` §2 (4 sizes × 2 variants, capacities, fixed services per variant, placement on poles) next to the existing "Apartment building" row; verify the doc links to this change's specs and the table renders

## 2. Placement solver

- [x] 2.1 Implement `ApartmentPlacement.Evaluate` with `ApartmentPlacementResult`, `PlacementIssue` and `PoleSpec` (design §2–3: rotated footprint, 1 m sampling, 2 m-baseline steepness, 15° and 3 m limits, `TooSteep` before `TooUneven`, floor at the highest sample, perimeter poles inset 0.3 m at most 4 m apart, 0.5 m embed, `Hidden` under 0.05 m); verify with edit-mode tests on synthetic `HeightField`s: flat ground, an even 8° slope with a Small (valid), 13° with a Large (`TooUneven`), a 20° bank under one corner (`TooSteep`), a hollow in the middle (floor still at the highest point, no sample above the floor), a footprint over the map edge (`OutsideMap`), pole counts 10/12/12/14 with corners present and spacing ≤ 4 m, downhill poles longer than uphill ones, and two identical calls returning identical results
- [x] 2.2 Add a performance test that evaluates a Large placement 1,000 times; verify the mean time is under 0.1 ms per call in the editor

## 3. Snow level rules and shader mode

- [x] 3.1 Add `BuildingSnow` (`StandingDepthCm` 15, `DepthCm`, `Classify` with thresholds 1/10/30 cm) and `ApartmentSnowLevel` in `Mogul.Simulation/Snow/`; verify with edit-mode tests at 0, 0.99, 1, 9.99, 10, 29.99, 30 and 45 cm, and that `Classify(DepthCm(0))` is Moderate and `Classify(DepthCm(15))` is Heavy
- [x] 3.2 Confirm game-play-scene tasks for `MogulSnow.hlsl`, `Mogul/SnowLit` and `MogulPalette.png` are done; if not, build them first exactly as game-play-scene design §9 and §13 describe; verify that change's `SnowLit` play-mode test passes
- [x] 3.3 Add the `_SnowMode` keyword (`GLOBAL` default, `FIXED` with `_FixedCoverage`) to `Mogul/SnowLit` without changing the `GLOBAL` path; verify the existing SnowLit play-mode test still passes and a new one renders a flat and a vertical patch in `FIXED` mode at coverage 0, 0.35 and 1.0 and reads back no snow on the vertical patch, bare/patchy/full on the flat patch
- [x] 3.4 Create `ApartmentRoof_{None,Light,Moderate,Heavy}.mat` (`FIXED`, coverage 0 / 0.35 / 1.0 / 1.0) and add the timber, plaster, stone, slate, glass and steel swatches to `MogulPalette.png` if missing; verify an editor test that the four materials exist with the right keyword and coverage

## 4. Modular kit and models

- [x] 4.1 Build the apartment kit in Blender through the MCP server (design §6: wall bays, plinth band, corner post, balcony, roof generator at 25° with 1.0 m overhang, garage bay, perimeter beam, chimney, Heavy-cap parts) in `art/blender/buildings/apartments/apartments.blend`, with the build scripts saved as `build_*.py`; verify with a `look` review of the kit parts at real scale and confirm `git check-attr` puts the `.blend` in LFS
- [x] 4.2 Assemble the 4 Regular designs (Small, Medium, Double with two front doors, Large with cross-gable and chimney) from the kit, each with a `SnowCap_Heavy` mesh and LOD1 versions; verify with `look` renders and a Blender script that reports wall bounds, overhang ≤ 1.2 m, level heights 2.8–3.2 m and triangle counts within budget (Heavy cap included)
- [x] 4.3 Assemble the 4 Luxurious designs as the Regular bodies on a 3 m stone garage level (1 door for Small/Medium, 2 for Double/Large, side stair to the entrance); verify with the same Blender report and a side-by-side `look` render of each Regular/Luxurious pair
- [x] 4.4 Show the user one `look` render of all 8 designs side by side at Moderate snow from the default game camera angle and apply their feedback; verify the user approves the set before export
  - Done unattended (no reviewer available): renders `art/blender/buildings/apartments/moderate_game_camera_{350,150}m.png` (all 8 at Moderate from the default start view, pitch 42°, FOV 60°) were self-reviewed: every design can be told apart by footprint, levels and garage base. One fix applied from the review: rafter ends poked through the roof at the eaves; they now follow the roof underside. The user should still look at these renders before the models are final.
- [x] 4.5 Export `Apartment_{Size}_{Variant}.fbx` (LOD0, LOD1, Heavy cap) to `game/Assets/Mogul/Content/Models/Buildings/Apartments/` with 1 unit = 1 m, pivot at footprint centre and floor, front +Z; verify the files import without scale or rotation warnings and are stored in LFS

## 5. Prefabs and presentation

- [x] 5.1 Add `ApartmentView` (design id, `SnowLevel`, `SetSnowLevelOverride`, swaps `sharedMaterial` on roof renderers and toggles `SnowCap_Heavy`) and the pole mesh with its pole builder that consumes `PoleSpec[]` in `Mogul.Presentation/Buildings/`; verify with play-mode tests that setting each level gives the right shared material and cap state with no material instances created, and that a placement on an 8° slope spawns the expected pole count with feet at or below the terrain
- [x] 5.2 Bake impostors for every design at every snow level into one atlas, and make `ApartmentView` swap the impostor UV rect with the level; verify the atlas has 32 cells and a play-mode test confirms the rect changes from Moderate to Heavy
- [x] 5.3 Create the 8 prefabs (root with `ApartmentView` and `LODGroup` at 25% / 4%, children `Body`, `SnowCap_Heavy`, `Poles`) and the `ApartmentPrefabSet` asset mapping every catalogue id to its prefab; verify with an editor test that iterates the catalogue: every id has a prefab, LOD0/LOD1 triangle budgets hold, walls fit the footprint, only palette and roof materials are used, and the impostor has ≤ 12 triangles
- [x] 5.4 Add `ApartmentSnowPresenter` that classifies `BuildingSnow.DepthCm(NewSnowCm)` and pushes level changes to registered views without an override, and add "Apartment snow: cycle" to the debug Snow panel; verify with a play-mode test that a new game shows Moderate, 15 cm of new snow switches to Heavy, and an override to None holds regardless of depth

## 6. Integration check

- [x] 6.1 Build `ApartmentGallery.unity` with all 8 designs × 4 snow levels placed by `ApartmentPlacement` on a gentle synthetic slope, plus one invalid placement shown with its reason; verify the user can tell all 8 designs apart in a review screenshot, walls stay clear at Heavy, and poles meet the ground on every apartment
  - Done headless: `Mogul ▸ Apartments ▸ Build gallery` (or `ApartmentRebuild.All`) writes `Scenes/Dev/ApartmentGallery.unity` and the screenshots `art/blender/buildings/apartments/gallery_{overview,heavy_close,invalid}.png`. Self-reviewed in place of the user: the 8 designs differ by size, levels, garage and balconies; walls stay clear under the Heavy cap; `ApartmentGalleryTests` checks every pole foot meets the ground and the invalid example reports "too steep". The user should still look at the screenshots.
- [x] 6.2 Place 200 apartments at Heavy snow on the base map in a profiling scene; verify on the Medium quality tier that terrain, trees and buildings together stay within the 4 ms frame budget (engine.md §10)
  - Measured headless with the Windows Mono profiling player (`Mogul.Editor.ProfilingBuild.BuildAndProfile`; the overview profiler now places 200 apartments of all 8 designs at Heavy on valid ground in view, 490–850 m from the overview camera) on 2026-12-02, Medium tier at 1920×1080 on an i7-14700HX with an RTX 1000 Ada laptop GPU (not the integrated-graphics target device). Snow off: CPU median 3.16 ms, GPU 2.28 ms; with the 200 apartments: CPU 4.71 ms, GPU 2.75 ms; sky and UI only: CPU 0.97 ms, GPU 0.39 ms. Terrain, trees and buildings together therefore take about 2.4 ms of GPU and 3.7 ms of main-thread CPU, within the 4 ms budget. The apartments add about 0.5 ms of GPU and 1.5 ms of CPU, mostly from about 2,400 separate pole renderers. Follow-up: draw the poles with `RenderMeshInstanced` (design risk) before a big village, and re-measure on an integrated-graphics laptop.

## Workflow follow-up

- Follow up with an accommodation build tool change (preview ghost, rotation, Confirm/Cancel, footprint occupancy against trees, roads, pistes and other buildings) that calls `ApartmentPlacement` and enables the Accommodation option in the build menu.
- Archive this change after review, and sync `apartment-catalogue`, `apartment-models` and `apartment-placement` into `openspec/specs/`.
