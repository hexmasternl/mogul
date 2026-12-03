# Design

## Context

The terrain layer gives us `HeightField` (`AltitudeAt`, `SteepnessAt(x, z, baseline)`, 2 m spacing on the real map) and `MapRegions.Classify(x, z)` → `Mountain | Valley | Apron` in `Mogul.Simulation.Terrain(.Generation)`. The valley is a level floor at `MapAltitude.ValleyFloor` with up to 0.8 m of micro-relief.

The in-progress `assets-apartment-assets` change (no tasks done) defines the building-snow pieces this change reuses: `BuildingSnow` (standing depth 15 cm, thresholds 1/10/30 cm), a `FIXED` mode on `Mogul/SnowLit`, four fixed-coverage roof materials and a per-model Heavy cap mesh. `game-play-scene` provides `SnowLit`, the palette atlas and `SnowAccumulator`. None of these exist in `game/Assets` yet.

Constraints: `Mogul.Simulation` is plain, deterministic C# with no scene objects (engine.md §6). Terrain, trees and buildings share 4 ms per frame (§10). Requirements are in `specs/hotel-catalogue`, `specs/hotel-layout`, `specs/hotel-models` and `specs/hotel-placement`.

The big difference from apartments: a hotel is not one fixed model. Its width and shape are chosen by the player, so its geometry, footprint, LODs and placement all have to be built from a layout at runtime.

## Goals / Non-Goals

**Goals:**
- A catalogue, layout model and placement solver in `Mogul.Simulation` that the later build tool, booking, star-rating and economy changes call without touching prefabs.
- One small modular kit that produces every width of every hotel in both shapes and both variants.
- One draw call per material per LOD per hotel, whatever its width.

**Non-Goals:**
- The build tool: menu, preview ghost, rotation, section +/− buttons, Confirm/Cancel, cost display. The layout API and the solver return everything it needs.
- Occupancy against roads, trees, pistes, lifts or other buildings. The base map's road footprint will be part of the build tool's occupancy check.
- Terrain flattening, forecourts, car parks, outdoor pool geometry.
- Add-on prices, upkeep, effects on guests, and whether add-ons can be changed for free after building. This change only stores which add-ons are on and which are allowed.
- Room mix (singles, families, suites). Capacity here is the standard 2 per room.

## Decisions

### 1. Catalogue: six designs, shape is not part of the design

`Mogul.Simulation/Accommodation/Hotels/`:
- `HotelSize { Small, Medium, Large }`, `HotelVariant { Regular, Luxurious }`, `HotelShape { Straight, Angled }`.
- `HotelAddOn` flags: `SwimmingPool, Sauna, Bar, Restaurant, Spa, MassageSalon, Nightclub, SushiRestaurant`.
- `HotelDesign` readonly struct: `Id`, `Size`, `Variant`, `Stories`, `GuestFloors` (= `Stories − 1`), `MaxSectionsPerWing`, `AllowedAddOns`.
- `HotelCatalogue.All` (6) and `Get(id)`. Ids are fixed strings `hotel.{size}.{variant}` (e.g. `hotel.large.luxurious`), for the same save-stability reason as apartments.

| Size | Stories | Guest floors | Max sections per wing |
| --- | --- | --- | --- |
| Small | 4 | 3 | 4 |
| Medium | 8 | 7 | 6 |
| Large | 20 | 19 | 8 |

Regular allows `SwimmingPool | Sauna | Bar | Restaurant`; Luxurious adds `Spa | MassageSalon | Nightclub | SushiRestaurant`. `HotelAddOns.TrySet(in HotelDesign, HotelAddOn current, HotelAddOn addOn, bool on, out HotelAddOn next)` refuses any flag outside `AllowedAddOns`.

Shape is a layout choice, not a design: both shapes share stories, limits, add-ons and capacity rules, so making it part of the id would double the catalogue without adding data.

*Alternative:* the 4-entry service flags of apartments reused. Rejected: hotel add-ons are optional per building, apartment services are fixed per variant; mixing them in one enum would blur that rule.

### 2. Layout: a value type, geometry derived from it

`HotelLayout` readonly struct: `DesignId`, `Shape`, `LeftSections`, `RightSections`. `WithSections(HotelSide side, int delta)` returns a new layout clamped to `[0, MaxSectionsPerWing]` and a `bool` that tells whether anything changed, so the build tool can grey out the button. There is no stories field, so the "no extra stories" rule holds by construction.

`HotelGeometry.Build(in HotelLayout)` returns `HotelModule[]` (`Kind` = `EndCap | Section | EntranceStraight | EntranceAngled`, `Side`, local `Position` (float2), `YawDegrees`, `Width`) plus the footprint as module rectangles/quads and the outer outline polygon. Local frame: origin at the centre of the entrance block's front edge, front faces +Z, X to the right.

Module dimensions (building depth 16 m for every module, so fronts and backs align):

| Module | Width along the wing | Rooms per guest floor |
| --- | --- | --- |
| End cap | 8 m | 2 |
| Section | 8 m | 4 |
| Entrance block | 12 m (front edge) | 2 |

- **Straight:** modules laid along X, left wing at −X, right wing at +X.
- **Angled:** each wing direction is turned 15° toward +Z (left wing direction `(−cos 15°, sin 15°)`, right `(cos 15°, sin 15°)`), so the wings are 30° apart and the front is on the inside of the bend. The angled entrance block is a wedge: 12 m front edge, side joint faces perpendicular to each wing, so its back edge is 12 + 2·16·tan 15° ≈ 20.6 m. Wing modules are plain rectangles laid along their wing direction from the joint face.

`HotelCapacity.Rooms(layout) = GuestFloors × (2 + 2 + 2 + 4 × (Left + Right))`, `Guests = 2 × Rooms`. Smallest Small 18 rooms, widest Large 1,330.

*Alternative:* a free bend angle or a bend anywhere in a wing. Rejected: the user specified one 30° bend in the middle, and a single wedge module keeps the joints seamless.

### 3. Modular kit: pieces per module per floor type

`art/blender/buildings/hotels/hotels.blend` (LFS) holds a `Kit` per variant. For each module kind (end cap left, end cap right, section, straight entrance, angled entrance) there are four pieces:

- **Ground** — 4.5 m. Plinth band, ground floor windows; the entrance pieces carry the main door and canopy.
- **Guest** — 3.2 m, one story; stacked `GuestFloors` times.
- **Roof** — pitched roof 22°, ridge along the wing, 0.8 m eaves. End caps are hipped. The angled entrance roof is mitred so ridge and eaves meet both wings at the 15° joints.
- **SnowCap** — the Heavy snow cap that matches the Roof piece (0.3–0.5 m thick, overhangs the eaves by 0.25 m).

Left and right end caps are separate exports, not mirrored, so no negative scale reaches the renderer. Every piece of every module has the same profile at its joint faces: same depth, same story lines, same eave and ridge heights, window bays on a 2 m grid starting 1 m from each joint, so any order of modules is seamless. A section is exactly 4 window bays.

How the variants differ (same massing, by the user's choice):
- **Regular:** plastered ground floor, light timber cladding above, small timber balconies on guest floors, a simple flat canopy over the entrance.
- **Luxurious:** stone-clad ground floor, dark timber and plaster above, deeper balconies with glass-and-timber rails on every guest floor, a projecting porte-cochère with stone columns over the entrance and a lit name board, copper roof trim.

Palette swatches added to `MogulPalette.png` if missing: dark timber, light timber, plaster, stone, slate, glass, copper, brass.

Each piece has LOD0 and LOD1 in Blender. Piece budgets (LOD0): Guest section ≤ 300 tris, Guest end cap/entrance ≤ 350, Ground ≤ 600 (entrance ≤ 1,200), Roof ≤ 250, SnowCap ≤ 200. LOD1 ≤ 25% of each. Widest Large: 19 module columns × 19 guest floors × ~300 ≈ 108k + ground/roof/cap ≈ 117k, inside the 120k spec limit.

Export: `game/Assets/Mogul/Content/Models/Buildings/Hotels/Hotel_{Variant}_{Module}.fbx` (all four pieces, both LODs, as named child meshes). 1 unit = 1 m. Each piece's pivot is at its front-left joint corner at the bottom of the piece, front +Z, so the assembler only needs module position, yaw and story offset.

*Alternative:* a full model per size and width. Rejected: 3 sizes × 2 variants × 2 shapes × up to 81 width combinations is not authorable, and stories would be duplicated geometry anyway.

### 4. Assembly: combine into one mesh per LOD

`Mogul.Presentation/Buildings/Hotels/HotelAssembler.Build(HotelLayout, HotelKitSet)` walks `HotelGeometry` modules, places Ground once, Guest `GuestFloors` times (Y = 4.5 + 3.2·n), then Roof and SnowCap on top, and merges the result with `Mesh.CombineMeshes` into:
- LOD0 and LOD1 body meshes, each with two submeshes (palette, roof) and a 32-bit index buffer;
- LOD0 and LOD1 SnowCap meshes;
- a generated LOD2: per module, a box for the walls plus a roof prism (≤ 20 triangles), using a window-band palette swatch.

The root gets a `LODGroup` (LOD0 > 20%, LOD1 > 5%, LOD2 down to 0.5% screen height). The build tool's preview and the gallery use the same path, rebuilding when the layout changes; combining a widest Large takes a few ms on a +/− press, which is acceptable. This keeps one code path and one draw call per material per LOD.

*Alternative:* one GameObject per piece. Rejected: a widest Large would be ~400 renderers per hotel, and LOD switching per piece makes the distant silhouette flicker.

*Alternative:* baked impostors like apartments. Rejected: the width varies per hotel, so a baked card cannot cover it; the generated box LOD2 is cheap and exact.

### 5. Placement solver

`HotelPlacement.Evaluate(HeightField field, IMapRegions regions, in HotelLayout layout, float2 position, float yawDegrees)` → `HotelPlacementResult { IsValid, Issue, FloorAltitude, MinGroundAltitude, float2[] Outline }`. `HotelPlacementIssue` is `None, OutsideMap, OutsideValley, TooSteep, TooUneven`, checked in that order of priority.

1. Transform each module quad to world space. Any corner outside `[0, MapAltitude.MapSize]` → `OutsideMap`.
2. Sample each quad on a 2 m grid (the field spacing), edges and corners included. A widest Large is about 1,300 samples.
3. Every sample must classify as `Valley`, else `OutsideValley`.
4. `SteepnessAt(x, z, baseline: field.Spacing)` above **5°** → `TooSteep`.
5. `FloorAltitude = max`, and `max − min > 1.5 m` → `TooUneven`.

`IMapRegions { MapRegion Classify(float x, float z); }` is added and implemented by `MapRegions` so tests can pass a synthetic region. The limits are `const`s on `HotelPlacement`. The solver is pure, allocates only the result, and targets < 0.3 ms for a widest Large so the preview can run it every frame.

*Alternative:* reuse `ApartmentPlacement` with a bigger footprint. Rejected: hotels need region checks, polygonal footprints and no poles; sharing would bend the apartment API for one caller.

### 6. Plinth instead of poles

The valley is flat enough that poles would look wrong under a hotel. Presentation builds a stone skirt along `Outline`: top at `FloorAltitude`, bottom at `MinGroundAltitude − 0.3 m`, one quad strip with a stone swatch, merged into the body mesh's palette submesh. With the 1.5 m limit, at most 1.5 m of plinth is visible.

### 7. Snow: share the apartment pieces under building names

- `ApartmentSnowLevel` becomes `BuildingSnowLevel` in `Mogul.Simulation/Snow/`, and `BuildingSnow.Classify` returns it. The four roof materials become `BuildingRoof_{None,Light,Moderate,Heavy}.mat`.
- `ApartmentSnowPresenter` becomes `BuildingSnowPresenter`, which pushes level changes to any registered `IBuildingSnowView`. `ApartmentView` and the new `HotelView` both implement it.
- `HotelView.SetSnowLevel` swaps the roof submesh's `sharedMaterial` on the LOD0/LOD1 renderers and toggles the SnowCap renderers. LOD2's roof uses the same roof material, so it follows the level too. All modules share one mesh, so all show the same level by construction.

If `assets-apartment-assets` is implemented first, these are renames in its code. If this change goes first, it creates them under the building names and the apartment change picks them up. Either way the apartment spec behaviour is unchanged.

### 8. Verification

- Edit-mode tests: catalogue values and pinned ids; add-on allow lists and refusals; `WithSections` clamping and independence; geometry for Straight and Angled (module count, joint positions match within 1 mm, wing directions 30° apart, end cap at wing end, outline closed); room counts 18, 182 and 1,330; placement on synthetic fields and regions (flat valley, 2° with 0.8 m relief, an 8° bank under one wing, 3° wide Large, end cap on apron, map edge, angled footprint over a slope only the angled wing reaches, adding a section that turns valid to invalid, determinism); the snow rename keeps the `BuildingSnow` tests green.
- Editor asset tests: every kit piece exists for every module and variant, joint profiles match across modules (vertices on joint planes compared), story heights, piece triangle budgets, only palette and roof materials.
- Play-mode tests: assembling a widest Large stays within 120k LOD0 triangles; LOD2 ≤ 64 triangles per module; snow level swaps only shared materials.
- `HotelGallery.unity`: every size × variant × shape at a few widths on a flat synthetic valley, plus snow cycling, for the user's review.

## Risks / Trade-offs

- [Seams at joints from floating-point or authoring drift] → Joint faces are authored from one shared profile curve; an editor test compares joint vertices; the assembler places pieces from exact module positions, not accumulated offsets.
- [A 20-story, 156 m wide slab may dominate the valley and break the alpine look] → The section limit is a named constant per size; the gallery review decides whether 8 is too many. Tuning it changes the spec numbers.
- [Room ranges exceed the 15–250 in `docs/accomodations.md`] → The doc is updated in this change; balancing (price, staff, demand) is a later change.
- [Combining on every +/− press could hitch on low-end hardware] → Combining is a few ms; if it shows, the preview can keep the old mesh until the new one is ready on the next frame.
- [Plinth on the downhill side of a 1.5 m drop looks heavy] → Accepted for the valley; the stone swatch and the plinth band in the Ground piece make it read as part of the building.
- [Shared snow pieces with an unimplemented change] → Tasks start with the shared snow parts and state both orders explicitly.

## Migration Plan

No saves or content exist yet. To roll back, delete `Accommodation/Hotels/`, the hotel Presentation folder and content folders, and `IMapRegions`; keep the building-snow renames, which the apartment change also uses.

## Open Questions

- Whether hotels on the valley floor later need a forecourt or road connection in front of the entrance. That is part of the build tool / road change and does not affect the footprint here.
- Exact facade colours per variant, decided in the gallery review.
