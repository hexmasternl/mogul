# Design

## Context

See proposal.md for why. What exists today (observed in `game/Assets/Mogul` on `development`):

- **Build menu:** `UI/Build/BuildCategory` (`Slopes, Lifts, Accommodation`), `BuildMenuController.Order`, and `BuildToolRegistry` with at most one `IBuildTool` per category. Accommodation is taken by `Tools/Buildings/ApartmentBuildTool`. Icons are SVGs under `Content/UI/Icons/`, tinted through `UI/Hud/HudIcons.uss`; `HudIconTests` pins the icon list and `BuildMenuRenderTests` checks which categories are available.
- **Apartment pattern:** `ApartmentPlacement.Evaluate` (pure, deterministic; `ApartmentFootprint.Overlaps` is a separating-axis test with 1 cm tolerance; `PlacementIssue.SpaceTaken`; tree index), `GameSession.Apartments` (`ApartmentRegistry`), `BuildApartmentCommand`, `TreesCleared` then `ApartmentBuilt`, `Presentation/Buildings/ApartmentPresenter` and `ApartmentPreview`, `UI/Build/Apartment/ApartmentDesignPicker` + `ApartmentIssueText`, the shared `BuildStepBar`, and the input split in `ApartmentBuildTool.Input.cs` (mouse hover and click, touch tap and claimed drag through `BuildPointer`).
- **Hotels** bring `IMapRegions`/`MapRegions.Classify` for valley checks, the flatness rule with a plinth, and the shared `BuildingSnow` / `BuildingSnowLevel` / `IBuildingSnowView` / `BuildingSnowPresenter` with the four `BuildingRoof_*` materials.
- **Saves:** `Simulation/Saving/SaveSnapshot` has a list per kind of state (`Apartments` of `ApartmentSnapshot`), `SaveFormat.Current = 1`, and the rule that any new session state is saved or marked `[NotSaved]`.
- **Terrain editing:** `FlattenCheck.SessionFlattenObstacles` treats lifts, shacks and apartments as obstacles.
- **Art:** Blender sources and helper scripts under `art/blender/` (`mogul_blender.py`, `buildings.py`, `buildings/apartments`, `buildings/hotels`), driven through the Blender MCP server; FBX exports in `Content/Models/Buildings/...`; editor prefab builders and galleries in `Editor/Buildings/`.

Requirements are in `specs/service-building-catalogue`, `specs/service-building-models`, `specs/service-vehicle-models`, `specs/service-building-placement` and `specs/service-build-tool`.

## Goals / Non-Goals

**Goals:**
- Place service buildings through the same seams as apartments: simulation command, event, presenter, `IBuildTool`, step bar.
- Keep vehicles as data on the built building, so grooming and rescue changes can later pick them up and move them without reworking the build.
- One art pass in Blender for six models, sharing the palette and the building snow pieces.

**Non-Goals:**
- Vehicle movement, animation, headlights, sound. Vehicles are parked props.
- A generic "any building" placement framework. The service placement is its own small solver, as apartments and hotels have theirs.
- Overlap with lifts, pistes, roads and hotels (hotels are not buildable yet). Apartments ignore these too.
- Costs, staff, research, demolition, moving a building.

## Decisions

### 1. Catalogue in `Mogul.Simulation/Services/`

- `ServiceBuildingKind { MaintenanceGarage, RescueStation, MedicalCentre }`, `ServiceVehicleKind { PisteGroomer, Snowmobile, SnowmobileWithRescueSled }` with stable ids `vehicle.piste-groomer`, `vehicle.snowmobile`, `vehicle.snowmobile-rescue-sled`.
- `ServiceBuildingDesign` readonly struct: `Id`, `Kind`, `Name`, `FootprintM` (float2, width × depth, forecourt included), `ValleyOnly`, `ParkingSpot[] Vehicles` (`Kind`, local `float2 Position`, `YawDegrees`).
- `ServiceBuildingCatalogue.All` in the spec's order and `Get(id)`.

| Building | Footprint | Building part | Forecourt | Vehicles |
| --- | --- | --- | --- | --- |
| Maintenance garage | 16 × 26 m | 16 × 14 m hall, ~7.5 m to the ridge, two 6 × 5 m doors | 12 m deep | 2 groomers side by side, facing out |
| Rescue station | 12 × 16 m | 12 × 10 m, two storeys at the back, one 4 × 3 m door | 6 m deep | snowmobile and snowmobile with sled, side by side |
| Medical centre | 20 × 16 m | 20 × 12 m, two storeys, entrance canopy | 4 m drop-off strip | none |

Local frame like apartments: origin at the footprint centre, forecourt toward +Z (front).
*Why:* the forecourt inside the footprint makes the overlap rule cover the parked vehicles and keeps the space in front of the doors free.
*Alternative:* vehicles inside a closed hall. Rejected: invisible from the game camera, and the issue wants the vehicles to come with the building visibly.

### 2. Placement solver

`ServiceBuildingPlacement.Evaluate(HeightField field, IMapRegions regions, in ServiceBuildingDesign design, float2 centre, float yawDegrees, IReadOnlyList<BuildingFootprint> built, TreeIndex trees)` returns `ServiceBuildingPlacementResult { IsValid, Issue, FloorAltitude, MinGroundAltitude, float2[] Outline, int[] Trees }`. Issues are checked in the order `OutsideMap, OutsideValley, TooSteep, TooUneven, SpaceTaken`, matching apartments and hotels. It samples the rotated footprint on the field's 2 m grid like `HotelPlacement`, uses `SteepnessAt(x, z, field.Spacing)` against 8° and max−min against 1.5 m.
*Why 8° and 1.5 m:* garage doors and a forecourt need nearly flat ground (hotels use 5°, apartments on poles 15°); 8° still allows the gentle mountain shelves where a rescue station belongs, and 1.5 m keeps the plinth under a door readable.
*Alternative:* poles like apartments. Rejected: vehicles can't drive out of a building on stilts.

### 3. Shared footprint type

`ApartmentFootprint` is generalised to `BuildingFootprint` (same SAT code, same 1 cm tolerance) in `Mogul.Simulation/Buildings/`, with `ApartmentFootprint` kept as the type the apartment code uses or replaced by a rename, whichever keeps the apartment tests unchanged. `GameSession` exposes `BuiltFootprints` (apartments and service buildings) for both solvers.

### 4. Two-way overlap with apartments

The service solver checks against apartment and service footprints. `GameSession.CheckApartment` passes the service footprints to `ApartmentPlacement` too, so an apartment can't be put on a garage (spec requirement "Apartments keep clear of service buildings"). That rule is specified here and not as a delta of `apartment-placement`, because the apartment "space taken" rule is still a delta of the open `game-play-build-appartments` change. When both are archived, the rule can move into `apartment-placement`. `FlattenCheck.SessionFlattenObstacles` also gets the service footprints, so the terrain editor doesn't dig under a building.

### 5. Session, command and events

`GameSession.ServiceBuildings` (`ServiceBuildingRegistry`) holds `BuiltServiceBuilding { int Id, string DesignId, float2 Centre, float YawDegrees, float FloorAltitude, BuiltVehicle[] Vehicles }`, with `BuiltVehicle { int Id, ServiceVehicleKind Kind, int ParkingSpot }`. Vehicle ids are unique in the session so later systems can address one vehicle. `BuildServiceBuildingCommand(designId, centre, yaw)` re-checks, adds the building with one vehicle per parking spot, removes its trees, raises `TreesCleared` then `ServiceBuildingBuilt`. An invalid build changes nothing. `CheckServiceBuilding` checks without changing anything.
*Why vehicles as records, not only as part of the prefab:* the grooming and rescue changes will move vehicles away from their building and count them per building; a record with its own id is what they need.

### 6. Presentation

- `ServiceBuildingView` (implements `IBuildingSnowView`, registers like `ApartmentView` for snow) places the prefab at the floor height and builds the plinth from `Outline` like hotels (top at `FloorAltitude`, bottom `MinGroundAltitude − 0.3 m`, stone swatch).
- `ServiceVehicleView` is a plain prefab instance; vehicles are spawned by `ServiceBuildingPresenter` at their parking spots in the building's frame, at floor height. They are not snow views (vehicles in use carry no snow).
- `ServiceBuildingPrefabSet` and `ServiceVehiclePrefabSet` assets map ids to prefabs.
- `ServiceBuildingPreview`: one building instance with its vehicles, colliders off, not registered for snow, invalid tint via a property block from the `invalid` token colour, the same tree marks as the apartment preview.

### 7. Build tool and UI

**One Services tool, shared with `assets-ski-school`.** The `assets-ski-school` change (issue #11, design §6) also adds `BuildCategory.Services`, the fourth tile and a Services tool with a picker. `BuildToolRegistry` allows one tool per category, so there must be exactly **one** Services category, **one** `Tools/Services/ServiceBuildTool` and **one** `UI/Build/Services/ServicePicker`:
- If this change lands first, it creates `BuildCategory.Services` after `Accommodation`, the tile and icon in the build row and `BuildMenuController.Order`, `ServiceBuildTool` and `ServicePicker`. The tool and picker are written so more service items can be added as cards with their own placement mode; `assets-ski-school` then adds its Ski garden and Ski school cards and placement modes to them and registers nothing new.
- If `assets-ski-school` lands first, this change registers nothing new either: it adds its three building cards (in catalogue order, before or after the ski school cards as the picker orders them) and the service building placement mode to the existing tool and picker, and reuses the existing category, tile and icon.

Either way the picker shows the three service building cards described below; the tool picks the placement mode from the chosen card.

- `BuildCategory.Services` appended after `Accommodation`; `BuildMenuController.Order` gains it; a new `services` icon (a wrench crossed with a rescue cross on the 24 px grid, 2 px stroke, white, tinted by USS) added to `HudIcons.uss` and to `HudIconTests`.
- `ServiceBuildTool` (`IBuildTool`, id `services`, label "Services") mirrors `ApartmentBuildTool`: picker → placement → place/back/cancel, the same step bar buttons, the same pointer split, re-check only after the centre moved 0.25 m or the yaw changed. The shared input code is not refactored out of `ApartmentBuildTool` in this change; copying the small input class is cheaper than risking the apartment tool's tests. A later change can extract it if a third building tool appears.
- `ServicePicker` (UXML + USS in `Build.uss`, token colours only): three cards with name, footprint, vehicles text ("2 piste groomers", "1 snowmobile, 1 snowmobile with rescue sled", "No vehicles") and region text ("Anywhere on the map", "Valley only"). `ServiceIssueText` gives the five reasons.
- Four tiles at 72 px with 8 px gaps fit inside 1280×720 at the largest UI scale; `HudLayoutTests` already checks for overlaps and runs again.

### 8. The `build-menu` spec conflict

`game-player-hud`'s `build-menu` delta says the row shows three options, and that spec is not in `openspec/specs/` yet, so this change can't carry a MODIFIED delta for it. The Services option is specified in `service-build-tool` instead (and in `assets-ski-school`'s build tool spec). When `game-player-hud` is archived, the archived `build-menu` spec must list Services as the fourth option (Slopes, Lifts, Accommodation, Services); if this change is archived after it, this change brings that requirement to four options. Task 6.2 records this.

### 9. Saving

`SaveSnapshot` gains `List<ServiceBuildingSnapshot> ServiceBuildings` (design id, centre, yaw, floor altitude, vehicles with id, kind and spot), written after apartments. Loading rebuilds the registry without re-running placement, the way apartments are restored. `SaveFormat.Current` goes to 2; a version-1 save loads with no service buildings, so existing saves keep working.

### 10. Art

- Sources: `art/blender/buildings/services/services.blend` (three buildings) and `art/blender/vehicles/vehicles.blend` (three vehicles), built through the Blender MCP server with the helpers in `mogul_blender.py` / `buildings.py`. A `vehicles.py` helper holds the vehicle build so models can be regenerated.
- Exports: `Content/Models/Buildings/Services/Service_{MaintenanceGarage,RescueStation,MedicalCentre}.fbx` and `Content/Models/Vehicles/Vehicle_{PisteGroomer,Snowmobile,SnowmobileRescueSled}.fbx`, 1 unit = 1 m, pivot at the footprint centre at floor level (buildings) or at ground contact under the vehicle centre (vehicles), front +Z.
- Buildings: LOD0, LOD1, Heavy snow cap mesh, and baked impostors through the apartment impostor path. Vehicles: LOD0 and LOD1 with a cull distance, no impostor.
- Looks: the garage is a timber-clad hall on a concrete base with two sectional doors; the rescue station has an orange-and-white rescue band and a mountain-rescue emblem (a cross with an edelweiss shape, not the medical red cross); the medical centre is plastered white with a red cross on a white field over the entrance. Groomer in groomer red with a dark cab glass, snowmobile in dark grey with a red cowl, akja sled in rescue orange with a dark cover.
- New palette swatches only where missing: signal red, rescue orange, concrete grey, rubber black, cab glass.

## Risks / Trade-offs

- [Forecourt makes footprints large, so mountain spots that are flat enough are rare] → 8° allows shelves; tests on the base map check that at least one valid spot for each building exists on the lower mountain and in the valley.
- [Copying the apartment input code duplicates logic] → Accepted for one more tool; noted for extraction later.
- [Two-way overlap touches the apartment tool, which has many tests] → The apartment overload gains an extra footprint list; with no service buildings built its behaviour is identical, so its tests stay green.
- [Save format bump] → Version-1 saves load without service buildings; a round-trip test covers both versions.
- [Mountain-rescue emblem could read as a medical cross at distance] → The rescue station's orange band and garage door carry the recognition; the gallery review checks both at the default camera distance.
- [The build-menu spec conflict could be missed at archive time] → Called out in the proposal, here, and as a task.

## Migration Plan

Save format 1 → 2 is additive. Rolling back: remove `Services/`, the service presentation, tool, picker, icon, category and content folders, revert the footprint generalisation and the snapshot list; version-2 saves would then fail to load as "newer version", which is the existing behaviour for unknown versions.

## Open Questions

- Exact door and building dimensions may be tuned in the gallery review, within the spec limits.
- Whether the medical centre later becomes the base of the rescue team (emergency-services §2) does not change this change's specs.
