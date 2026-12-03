# Design

## Context

`game-play-scene` is in progress (4 of 26 tasks done). It already gives us `HeightField` (`AltitudeAt`, `SteepnessAt` with a 30 m default baseline) and `MapAltitude` in `Mogul.Simulation/Terrain`. Still to come are the snow parts this change builds on: `Mogul/SnowLit`, `MogulSnow.hlsl`, `SnowAccumulator` (a single global `NewSnowCm`), the shared `MogulPalette.png` atlas, and the Blender-through-MCP asset rules (game-play-scene design §13). None of these exist in `game/Assets` yet.

Constraints: `Mogul.Simulation` is plain C# with no scene objects and must be deterministic (engine.md §6). Terrain, trees and buildings share 4 ms per frame (§10). The art direction is low-to-mid poly, shared palette atlas, real proportions, LODs and impostors. Requirements are in `specs/apartment-catalogue`, `specs/apartment-models` and `specs/apartment-placement`.

## Goals / Non-Goals

**Goals:**
- A catalogue and placement solver in `Mogul.Simulation` that the later accommodation build tool, booking and economy systems can call without touching prefabs.
- 8 models built from one modular kit, so they look like one family and stay cheap.
- Snow levels that cost no extra draw calls at None, Light and Moderate, and one extra mesh at Heavy.

**Non-Goals:**
- The build tool: preview ghost, Confirm/Cancel, rotation controls, cost display. The solver returns everything the tool will need (validity, reason, floor altitude, pole list).
- Collisions with trees, rocks, roads, pistes, lifts or other buildings. That is the build tool's footprint and occupancy check, not the terrain fit.
- Terrain flattening, access roads or driveways to the garages.
- Interiors, lit windows at night, and animated details (smoke, doors).
- A per-cell or per-building snowpack. Snow depth stays one global value.

## Decisions

### 1. Catalogue is a static table in `Mogul.Simulation`

`Mogul.Simulation/Accommodation/Apartments/`:
- `ApartmentSize { Small, Medium, Double, Large }`, `ApartmentVariant { Regular, Luxurious }`.
- `ApartmentService` as a flags enum: `Sauna, ExtraBathroom, Breakfast, Whirlpool, IndoorPool, Butler`.
- `ApartmentDesign`, a readonly struct with `Id`, `Size`, `Variant`, `LivingLevels`, `HasGarage`, `TotalLevels`, `FootprintM` (`float2`, width along X × depth along Z), `Units`, `GuestsPerUnit`, `MaxGuests`, `IncludedServices`.
- `ApartmentCatalogue.All` (8 entries) and `ApartmentCatalogue.Get(id)`.

The ids are strings fixed in code: `apartment.small.regular`, `apartment.small.luxurious`, and so on. Strings are used instead of enum ordinals so that adding designs later cannot shift saved values.

| Size | Footprint (m) | Living levels | Units × guests | Max guests |
| --- | --- | --- | --- | --- |
| Small | 9 × 8 | 1 | 1 × 6 | 6 |
| Medium | 12 × 9 | 1 | 1 × 8 | 8 |
| Double | 12 × 9 | 2 | 2 × 8 | 16 |
| Large | 15 × 11 | 3 | 1 × 18 | 18 |

Luxurious designs set `HasGarage = true`, which adds one level. Their services are Regular's plus `Whirlpool | IndoorPool | Butler`.

*Alternative:* ScriptableObjects. Rejected because the simulation cannot reference Unity assets, and the values are game rules that tests must pin down. The link to prefabs lives in Presentation (decision 6).

### 2. Placement solver: sample, check, then level to the highest point

`ApartmentPlacement.Evaluate(HeightField field, in ApartmentDesign design, float2 centre, float yawDegrees)` returns `ApartmentPlacementResult { bool IsValid; PlacementIssue Issue; float FloorAltitude; float MinGroundAltitude; PoleSpec[] Poles }`. `PlacementIssue` is `None, OutsideMap, TooSteep, TooUneven`, and the build tool turns it into localised text.

Steps:
1. Build the footprint rectangle from the centre, yaw and `FootprintM`. If any corner is outside `[0, MapAltitude.MapSize]`, the result is `OutsideMap`.
2. Sample terrain altitude on a grid over the rotated footprint, every 1 m along each axis, edges and corners included, using `AltitudeAt` (bilinear). A Large footprint needs 16 × 12 = 192 samples.
3. Find the steepness at each sample with `SteepnessAt(x, z, baseline: field.Spacing)`. The 30 m piste baseline would smooth out a short, steep bank right under the building. Anything over **15°** gives `TooSteep`.
4. `FloorAltitude = max(samples)`. If `max − min > 3.0 m`, the result is `TooUneven`. `TooSteep` takes priority when both apply.
5. Poles (decision 3).

The limits (15°, 3 m, 1 m sample step) are `const`s on `ApartmentPlacement`. The solver is pure and allocates only the result. It is fast enough to run every frame while a preview moves (under 0.1 ms for a Large). A Burst version is not needed now.

*Alternative:* checking only the 4 corners. Rejected because a ridge or hollow in the middle of a 15 m footprint would be missed, which means a buried floor or a pole floating above a hollow.

### 3. Poles come from the solver, are drawn by Presentation

Pole positions are on the footprint perimeter, inset 0.3 m: one at each corner, and each edge split into `ceil(length / 4)` equal segments. That gives 10 poles on Small, 12 on Medium and Double, and 14 on Large. For each pole the solver samples the ground directly under it. `Length = FloorAltitude − ground + 0.5 m`, where the 0.5 m sinks the foot into the terrain so slight bilinear differences never show a gap. A pole whose exposed length is under 0.05 m is marked `Hidden`.

Presentation draws poles from one shared mesh: a 0.25 m square timber post on a 0.5 m concrete footing collar, 1 m tall, with its pivot at the top. Each pole is a child `MeshRenderer` scaled in Y to its length. All poles share one palette material, so the SRP batcher batches them. At most a few hundred apartments means a few thousand pole renderers, which is acceptable. If profiling says otherwise, switch to `Graphics.RenderMeshInstanced`.

A perimeter beam frame is part of each model, so the poles have something to meet visually.

*Alternative:* poles modelled into the FBX at a fixed length and cut by the terrain. Rejected: the downhill poles would float or sink, depending on the slope.

### 4. Snow levels: four roof materials plus one Heavy cap mesh

| Level | Roof/ledge material | Heavy cap mesh |
| --- | --- | --- |
| None | coverage 0 | off |
| Light | coverage 0.35 (patchy through the world-space noise) | off |
| Moderate | coverage 1.0 | off |
| Heavy | coverage 1.0 | on |

- `Mogul/SnowLit` gets a `_SnowMode` keyword: `GLOBAL` (today's formula from `_MogulNewSnowCm`, used by the huts and barns) or `FIXED` (uses `_FixedCoverage`). The roof mask from `normalWS.y` stays the same, so walls and undersides stay clear at every level. This is an addition to the shader, not a change to the `snow-cover` requirements.
- Four shared material assets, `ApartmentRoof_{None,Light,Moderate,Heavy}.mat`, are `FIXED` with their coverage. Changing the level swaps `sharedMaterial` on the snow-collecting renderers. There are no material instances or property blocks, so the SRP batcher is kept.
- Window ledges, balcony floors and the garage roof edge are modelled with upward faces and use the same roof material, so Moderate covers them with no extra geometry.
- The **Heavy cap** is a separate child mesh per model: rounded roof caps 0.3–0.5 m thick that overhang the eaves by 0.25 m with a soft cornice, plus snow rolls on balcony rails and window ledges. It is built in Blender from the roof and rail edges, and has an LOD1 version. It is counted in the triangle budget (`specs/apartment-models`).
- **Impostors** are baked per design per level, which is 32 cells in one atlas. Swapping the level swaps the impostor's UV rect.

*Alternatives:* (a) four complete models per design (32 FBX): 4× the memory and authoring work for what is mostly a material change. (b) Vertex displacement on the roof for Heavy: it cannot make a believable overhanging cornice, and it breaks LOD silhouettes. (c) Per-renderer `MaterialPropertyBlock`: it opts each renderer out of the SRP batcher.

### 5. Snow depth drives the level

`Mogul.Simulation/Snow/BuildingSnow`:
- `StandingDepthCm = 15` is the snow on buildings at the start of a game.
- `DepthCm(newSnowCm) = StandingDepthCm + newSnowCm`.
- `ApartmentSnowLevel Classify(float depthCm)` gives None below 1, Light below 10, Moderate below 30, and Heavy from 30.

`Mogul.Presentation/Buildings/ApartmentSnowPresenter` is one per scene. It reads `SnowAccumulator.NewSnowCm` from the play-scene's `SnowPresenter`, classifies it, and only when the level changes, pushes it to every registered `ApartmentView` that has no override. `ApartmentView.SetSnowLevelOverride(level?)` is for previews, the gallery and debugging. When melting arrives with the weather change, `DepthCm` gets a real source. The thresholds and the classifier stay as they are.

The debug Snow panel from game-play-scene gets one more button, "Apartment snow: cycle", which sets an override on all apartments.

*Alternative:* using the shacks' continuous `GLOBAL` mode for apartments too. Rejected because the user asked for four distinct looks, and Heavy needs the cap mesh switched on at a clear point anyway.

### 6. Modular Blender kit, one file

`art/blender/buildings/apartments/apartments.blend` (LFS) holds a `Kit` collection with these parts: wall bay 3 m (timber, with a window or a door), plaster or stone plinth band, corner post, balcony module 3 m, pitched-roof generator script (25° pitch, 1.0 m overhang), garage bay (stone, 3 m door), perimeter beam, chimney, and Heavy-cap parts. Each design is a collection that assembles kit instances. The Blender MCP scripts that build each design are saved as text blocks in the `.blend`, and as `art/blender/buildings/apartments/build_*.py`, so they can be rerun.

How the designs differ from outside:
- **Small:** one level, gable facing the front, one door, balcony on the gable end.
- **Medium:** one level, longer, with a balcony along the front.
- **Double:** Medium's body with 2 levels and **two front doors** with a central partition pilaster, so it reads as two homes. Balconies on level 2.
- **Large:** 3 levels, a small cross-gable over the entrance, balconies on levels 2 and 3, and a chimney.
- **Luxurious:** the same living body on a 3 m stone garage level. Small and Medium get one garage door, Double and Large two. The entrance moves to a short exterior stair at the side. Windows, roofs and balconies are the same as the Regular counterpart, by the user's choice that luxury is not otherwise visible.

The scale is 1 unit = 1 m and each level is 3.0 m tall. The pivot is at the footprint centre, at the bottom of the lowest level, and the front faces +Z. The materials are the palette atlas (timber, plaster, stone, slate, glass, steel swatches are added to `MogulPalette.png` if missing) and the roof material slot.

Budgets: LOD0 ≤ 4,000 (Small, Medium), ≤ 6,000 (Double), ≤ 8,000 (Large), Heavy cap included. LOD1 ≤ 30% of that. The impostor is a 12-triangle box-card. LOD transitions are at 25% and 4% screen height.

Export: `game/Assets/Mogul/Content/Models/Buildings/Apartments/Apartment_{Size}_{Variant}.fbx`. Prefabs: `game/Assets/Mogul/Content/Prefabs/Buildings/Apartments/`, with a root that has `ApartmentView` (design id) and `LODGroup`, and children `Body`, `SnowCap_Heavy` and `Poles`. An `ApartmentPrefabSet` ScriptableObject maps design id → prefab for Presentation.

### 7. Verification

- Edit-mode tests: the catalogue values against the spec table, unique ids, services by variant; the solver on synthetic `HeightField`s (flat, even 8°, 13° with a Large, a 20° bank, a hidden hollow in the middle, a map edge, repeat determinism); `BuildingSnow.Classify` boundaries.
- Editor asset test: for each prefab, LOD0/LOD1 triangle counts, wall bounds within the footprint, overhang ≤ 1.2 m, level heights, only palette and roof materials, a `SnowCap_Heavy` child present, and an impostor for each level.
- `ApartmentGallery.unity` (a dev scene): 8 designs × 4 snow levels in a grid on a gentle slope, for the user's visual review. It doubles as the screenshot source for the review.

## Risks / Trade-offs

- [game-play-scene's `SnowLit`, palette atlas and `SnowAccumulator` are not built yet] → Order the tasks so this change's model work starts after game-play-scene §4–5. If this change goes first, it creates those parts exactly as that design describes them, and adds only the `FIXED` mode on top.
- [Garage doors may end up above the ground on the downhill side, because the floor sits at the highest point] → This is accepted for now (no driveways). The build tool change will default the rotation so the front faces uphill, where the floor meets the ground.
- [15° and 3 m may feel too strict or too loose in play] → They are named constants. Tuning them changes the spec numbers, so it goes through a spec update.
- [Light (0.35 coverage) may look like dirt rather than dusting at a distance] → Tune the noise scale in the gallery. The impostor for Light is baked from the same material, so it matches.
- [Thousands of pole renderers in a big village] → They share one mesh and material (SRP batcher). Fall back to `RenderMeshInstanced` if the 4 ms budget is hit.
- [Blender MCP output needs several passes] → The modular kit means fixing a part once fixes all 8 designs. The user reviews the gallery before export is final.

## Migration Plan

No saves or existing content are affected. To roll back, delete `Accommodation/Apartments/`, `BuildingSnow`, the apartment content folders and the `FIXED` mode in `SnowLit`.

## Open Questions

- Should the Heavy cap also add a small snow drift on the ground against the uphill side of the building? It can be added later as a child mesh without changing specs.
- The colour of the plaster band and timber stain per design (all the same, or slight variation so a village of apartments looks less uniform). This is decided during the gallery review.
