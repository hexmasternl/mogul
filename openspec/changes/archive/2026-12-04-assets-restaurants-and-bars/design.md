# Design

## Context

The apartment and hotel asset changes are implemented and archived. They give this change everything it builds on:

- `Mogul.Simulation/Accommodation/Apartments/ApartmentPlacement` (rotated rectangular footprint, 1 m sampling, floor at the highest sample, perimeter poles at most 4 m apart, `PoleLayout`) and `Accommodation/Hotels/HotelPlacement` (valley region check through `IMapRegions`, 5° / 1.5 m flatness, plinth outline).
- `Mogul.Simulation/Snow/BuildingSnow` and `BuildingSnowLevel`; `Mogul.Presentation/Buildings/BuildingSnowPresenter`, `IBuildingSnowView`, the `BuildingRoof_{None,Light,Moderate,Heavy}` materials and the `FIXED` mode of `Mogul/SnowLit`.
- `HeightField.SteepnessAt(x, z, baseline)`, `MapRegions.Classify` (`Mountain | Valley | Apron`), the palette atlas `MogulPalette.png`, and the Blender MCP workflow with `build_*.py` scripts and LFS sources.

`Mogul.Simulation/Services/` exists but is empty. Requirements are in `specs/food-and-drink-catalogue`, `specs/food-and-drink-models` and `specs/food-and-drink-placement`. Motivation is in proposal.md.

The new part is mountain placement: a building plus a terrace, level, on poles up to about 15 m long on ground up to 35°. Apartments stop at 15° and 3 m, so their poles are short and unbraced.

## Goals / Non-Goals

**Goals:**
- A catalogue and a placement solver in `Mogul.Simulation` that a later build tool, food-income and visitor change can call without touching prefabs.
- One prefab per design, one draw call per material per LOD for the building and terrace, and poles drawn instanced.
- A placement solver shared by both placement classes, so valley and mountain venues give the same result shape to the build tool.

**Non-Goals:**
- Build tool UI, occupancy against trees, roads, pistes, lifts and other buildings, terrain flattening, access paths.
- Prices, upkeep, staff, menus, opening hours, visitor behaviour, noise. Seat counts are stored only.
- Merging apartment, hotel and venue placement into one solver. The venue solver may call shared helpers but does not change the apartment or hotel APIs.

## Decisions

### 1. Catalogue

`Mogul.Simulation/Services/FoodAndDrink/`:
- `VenueKind { Restaurant, Bar, Dancing }`, `VenuePlacementClass { Valley, Mountain }`.
- `VenueDesign` readonly struct: `Id`, `Kind`, `PlacementClass`, `BuildingSize` (float2, width × depth), `TerraceDepth` (0 = no terrace), `TerraceWidth`, `IndoorPlaces`, `TerracePlaces`, and derived `FullFootprint`.
- `VenueCatalogue.All` (11) and `Get(id)`. Ids are fixed strings `venue.{kind}.{name}`.

| Id | Kind | Class | Building (W × D) | Terrace (W × D) | Indoor | Terrace places |
| --- | --- | --- | --- | --- | --- | --- |
| `venue.restaurant.schnitzel-paradise` | Restaurant | Valley | 20 × 14 m | – | 120 | 0 |
| `venue.restaurant.regular` | Restaurant | Valley | 16 × 12 m | – | 80 | 0 |
| `venue.restaurant.alpine-hut` | Restaurant | Mountain | 12 × 10 m | 12 × 8 m | 40 | 60 |
| `venue.restaurant.panorama` | Restaurant | Mountain | 20 × 14 m | 20 × 10 m | 120 | 120 |
| `venue.restaurant.mountain-lodge` | Restaurant | Mountain | 28 × 16 m | 28 × 12 m | 200 | 200 |
| `venue.bar.village-pub` | Bar | Valley | 10 × 8 m | – | 40 | 0 |
| `venue.bar.lounge` | Bar | Valley | 12 × 10 m | – | 50 | 0 |
| `venue.bar.apres-ski` | Bar | Valley | 14 × 10 m | – | 80 | 0 |
| `venue.dancing.disco` | Dancing | Valley | 18 × 14 m | – | 200 | 0 |
| `venue.dancing.nightclub` | Dancing | Valley | 24 × 18 m | – | 400 | 0 |
| `venue.dancing.apres-ski` | Dancing | Mountain | 16 × 12 m | 24 × 14 m | 150 | 250 |

The terrace sits in front of the building (+Z), centred on its axis; the Après-ski dancing's terrace is wider than its building. Local frame: origin at the centre of the full footprint, front +Z.

*Alternative:* put venues under `Accommodation/` beside apartments and hotels. Rejected: they are a service, not lodging; `Services/` is the folder the engine layout reserved for this.

*Alternative:* a modular kit like hotels. Rejected: every venue has a fixed size and its own look, so one model per design, like apartments, is simpler and gives each design a character.

### 2. Placement solver

`VenuePlacement.Evaluate(HeightField field, IMapRegions regions, in VenueDesign design, float2 centre, float yawDegrees)` → `VenuePlacementResult { IsValid, Issue, FloorAltitude, MinGroundAltitude, float2[] Outline, VenuePole[] Poles }`. `VenuePlacementIssue` is `None, OutsideMap, OutsideValley, TooSteep, TooUneven`, in that priority.

1. Transform the full footprint corners to world space. Any corner outside the map → `OutsideMap`.
2. Sample the full footprint on a 1 m grid, edges and corners included (the Mountain lodge is about 840 samples).
3. Valley class only: every sample must classify as `Valley`, else `OutsideValley`.
4. `SteepnessAt(x, z, baseline: 2 m)` above the class limit → `TooSteep`.
5. `FloorAltitude = max`; `max − min` above the class limit → `TooUneven`.

| Class | Max steepness | Max drop | Support |
| --- | --- | --- | --- |
| Valley | 5° | 1.5 m | Plinth along `Outline`, bottom at `MinGroundAltitude − 0.3 m` |
| Mountain | 35° | 15 m | Poles |

Limits are `const`s on `VenuePlacement`. The solver is pure, allocates only the result and targets < 0.2 ms per call so a preview can run it every frame.

*Alternative:* reuse `HotelPlacement` for valley venues and `ApartmentPlacement` for mountain ones. Rejected: hotels take a layout and apartments have fixed limits and no terrace or bracing; one venue solver with a class table keeps one result type for the build tool. It reuses `ApartmentPlacement.ToWorld`-style helpers where they fit.

### 3. Poles and bracing

For mountain designs, `Poles` is a grid under the full footprint: rows and columns at most 4 m apart, always including the corners of the building and of the terrace, inset 0.3 m from the edges. Each `VenuePole { Position, TopAltitude, FootAltitude, Hidden, BraceTo }`: the top is `FloorAltitude` (the terrace deck is at the same level as the floor), the foot is the terrain height under the pole minus 0.5 m embed, `Hidden` when the visible length is under 0.05 m. For each pole longer than 4 m, `BraceTo` names the neighbouring pole downhill along the fall line (or along the row when equal), and the presentation draws a diagonal cross brace between them.

Poles and braces are drawn with `Graphics.RenderMeshInstanced` from one pole mesh and one brace mesh, scaled per instance. The apartment profiling (apartment change task 6.2) showed separate pole renderers cost about 1.5 ms CPU for 200 buildings; venues have more and longer poles, so they start instanced.

*Alternative:* a solid stone base or terraced retaining walls on steep ground. Rejected: the issue asks for support poles, and a 15 m wall would dominate the slope.

### 4. Models

`art/blender/buildings/food-and-drink/food-and-drink.blend` (LFS), one collection per design, with build scripts saved as `build_*.py`. Looks, all in the alpine style from the shared palette:

- **Schnitzel paradise:** a broad two-storey timber chalet with a stone base, a big gable and a large schnitzel-on-a-plate sign on the roof ridge.
- **Regular restaurant:** a plastered one-storey building with a timber upper gable, large windows and an entrance porch.
- **Alpine hut:** a small log hut with a shingle roof and a chimney; a timber terrace with benches and parasols.
- **Panorama restaurant:** a modern timber-and-glass building with a wide glazed front and a shallow pitched roof; a large terrace with tables and parasols.
- **Mountain lodge:** a large stone-and-timber lodge with two roof levels, a bell tower or chimney and a big terrace with tables, parasols and deck chairs.
- **Village pub:** a narrow two-storey house with a hanging sign and a small porch.
- **Lounge bar:** a low building with a flat-roofed glass front section and warm lighting.
- **Après-ski bar (valley):** a barn-like timber building with a wide front door and string lights.
- **Disco:** a dark-clad building with a lit entrance canopy and coloured light strips.
- **Nightclub:** a larger dark building with a lit marquee, a queue rail at the entrance and roof-mounted lights.
- **Après-ski dancing:** a timber hut with a big open bar front onto a wide terrace with long tables and benches, an outdoor DJ booth with speakers and string lights.

"Lit" parts use emissive palette swatches; no light sources, so the cost stays flat. Pivot at the full footprint centre and floor, front +Z. Each design has LOD0, LOD1 and a `SnowCap_Heavy` mesh per LOD, using the budgets from the models spec.

Materials: the palette atlas for walls, terrace and furniture; `BuildingRoof_*` for roofs only. The terrace deck and furniture use the palette material, which is not a snow material, so they stay clear at every level. Palette swatches added if missing: emissive warm white, emissive magenta, emissive cyan, parasol red, deck timber.

*Alternative:* use real lights for dancings. Rejected: dozens of venues with point lights would break the frame budget (engine.md §10).

### 5. Distant LOD

A baked impostor per design per snow level in one atlas (11 × 4 cells), drawn on a ≤ 12-triangle card, like apartments. Mountain venues' poles are not drawn at the distant level; the impostor is baked with the poles hidden, so the card shows the building and terrace only, and at that distance the missing poles are a few pixels.

*Alternative:* a generated box per venue like hotels. Rejected: venue sizes are fixed, so baking is possible and looks better; hotels only needed boxes because their width varies.

### 6. Snow

`VenueView` implements `IBuildingSnowView` and registers with the existing `BuildingSnowPresenter`. `SetSnowLevel` swaps the roof submesh's `sharedMaterial` on the LOD0/LOD1 renderers, toggles `SnowCap_Heavy` and swaps the impostor UV rect. No new snow code is needed.

### 7. Verification

- Edit-mode tests: 11 designs, pinned ids, kinds, placement classes, terrace and seat rules; placement on synthetic fields and regions (flat valley pub, disco over the apron, nightclub on an 8° bank, regular restaurant on 2° with 0.8 m relief, alpine hut on 30° facing downhill, panorama on a flat valley, terrace over a 40° cliff, lodge on 30° → `TooUneven`, map edge, determinism); pole grid corners, spacing ≤ 4 m, feet at or below terrain, downhill longer, every pole over 4 m braced.
- Editor asset tests: every catalogue id has a prefab, walls and deck fit the footprints, LOD0/LOD1 budgets, only palette and roof materials, terrace renderers use no roof material, impostor ≤ 12 triangles.
- Play-mode tests: snow levels swap only shared materials; the terrace stays clear at Heavy; instanced poles meet the ground.
- `FoodAndDrinkGallery.unity`: valley designs on a flat synthetic valley, mountain designs on 20° and 30° synthetic slopes, every snow level, and one invalid placement per reason, with review screenshots.

## Risks / Trade-offs

- [15 m poles look odd, like a building on stilts] → Bracing and a strong timber beam frame under the deck; the drop limit is a named constant to tune in the gallery review.
- [A level terrace on a 35° slope hangs far above the downhill ground] → Same as above; the limit is tunable, and the build tool can show the drop so the player picks gentler ground.
- [Emissive "lit" parts look flat in daylight] → Keep them small and use them mainly for night-time readability; the day look relies on shape and colour.
- [Terrace furniture adds many triangles] → Furniture is modelled at very low poly and merged into the body mesh; LOD1 drops parasols and benches into simple blocks.
- [Seat counts become balance values by accident] → The catalogue marks them provisional; the economy change owns their final values.

## Migration Plan

No saves contain venues yet. To roll back, delete `Services/FoodAndDrink/`, the venue presentation folder and the content folders. Nothing else changes.

## Open Questions

- Whether the three mountain restaurants' names and looks suit the team. Renaming changes display names only; ids are fixed once the change ships.
- Whether mountain venues should later be restricted to near lift stations or pistes (game plan §8). This belongs to the build tool and does not change the solver.
- Whether the valley Après-ski bar counts as loud for nearby accommodation (accomodations.md §4). This belongs to a later services change.
