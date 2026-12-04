# Proposal

> GitHub issue: [#10 Service buildings and vehicles: maintenance garage, rescue station and medical centre (models and build menu)](https://github.com/hexmasternl/mogul/issues/10)

## Why

The resort has lifts and accommodation, but nothing that keeps it running: no garage for the snow groomers that the game plan (§7) says every piste needs, and no rescue or medical care for the injuries `docs/emergency-services.md` describes. Grooming and mountain rescue both work from buildings the player places, with vehicles based there. This change adds those buildings and vehicles as models and as placeable buildings, so the later grooming and rescue systems have something to work from, and the village and slopes gain visible service life.

## What Changes

- Add a catalogue of **3 service buildings**, each with a stable id, footprint, where it may stand and the vehicles it comes with:
  - **Maintenance garage**: a vehicle hall with two large garage doors; comes with **2 piste groomers**.
  - **Rescue station**: a mountain rescue building with a snowmobile garage; comes with **1 snowmobile** and **1 snowmobile with rescue sled**.
  - **Medical centre**: a village clinic; comes with **no vehicles**.
- Add **Blender models** (made through the Blender MCP server) for the three buildings and the three vehicles (**piste groomer**, **snowmobile**, **snowmobile with rescue sled**), at real scale, low-to-mid poly, in the alpine style and the shared palette, with levels of detail. The buildings show the four building snow levels on their roofs.
- Add **service building placement**: the medical centre only in the valley; the maintenance garage and rescue station anywhere on the map. Ground no steeper than 8° and varying no more than 1.5 m under the footprint; the floor sits at the highest point on a stone plinth. Buildings may not overlap apartments or other service buildings, and trees under them are removed.
- Add a **Services** category to the build menu, after Accommodation. It starts the service build tool: a picker with the three buildings, then a preview that follows the pointer with validity feedback, Rotate, Place and Cancel, the same way the apartment tool works with mouse, touch and keyboard.
- Placing a building adds it and its **included vehicles** to the game session. The vehicles are shown parked on the building's forecourt. Built service buildings and their vehicles are saved and restored.

Assumptions carried over from the issue (it left them open):
- "Snow scooter" is called **snowmobile** and "piste bully" **piste groomer** in the game; PistenBully is a brand name. The "rescue banana" is an akja rescue sled towed behind the snowmobile.
- The issue's "emergency facility" and the "service building that comes with the snowmobiles" are the same building, the **rescue station**.
- The medical centre is the "hospital (medical centre)" of `docs/emergency-services.md` §2, so it stands in the valley/village. The maintenance garage and rescue station may stand on the mountain too.
- Vehicles are parked, static models for now; nothing drives. They are recorded per building so later changes can use them.
- All three buildings are available from the start and cost nothing: there is no economy or research in the game yet.

Open questions for the team:
- Should the rescue station later act as a mountain "rescue post" and the medical centre as the base of the rescue team, as `docs/emergency-services.md` §2 describes? This change only places them.
- The `build-menu` spec in the open `game-player-hud` change says the build row has exactly three options. With Services it has four; that requirement must be updated when both changes are archived (see design §8).
- The game plan's MVP (§15) does not list these buildings, and `docs/emergency-services.md` §7 has only a first-aid post and one groomer in the first playable version. This change goes beyond that because the issue asks for it.

## Capabilities

### New Capabilities

- `service-building-catalogue`: the 3 service buildings as data: ids, names, footprints, where each may stand, and the vehicles each comes with.
- `service-building-models`: what the three buildings look like: real scale, garage doors, being told apart, alpine style, LODs and budgets, the four snow levels.
- `service-vehicle-models`: what the piste groomer, snowmobile and snowmobile with rescue sled look like: real scale, recognisable parts, alpine palette, LODs and budgets.
- `service-building-placement`: where a service building can stand: map and valley limits, the flatness check, floor height and plinth, overlap with other buildings, trees removed, deterministic result.
- `service-build-tool`: the Services option in the build row, the building picker, preview with validity feedback, Rotate/Place/Cancel with mouse, touch and keyboard, the session record of built buildings with their parked vehicles, and saving them.

### Modified Capabilities

None. The build row option is specified in `service-build-tool`, because the `build-menu` spec it extends exists only in the open `game-player-hud` change, not yet in `openspec/specs/` (design §8). Overlap with apartments, both ways, is specified in `service-building-placement`, because the apartment overlap rule itself is still a delta of the open `game-play-build-appartments` change (design §4).

## Impact

- **Simulation** (`Mogul.Simulation`): new `Services/` types (`ServiceBuildingDesign`, `ServiceBuildingCatalogue`, `ServiceVehicleKind`, `ServiceBuildingPlacement`), a `ServiceBuildingRegistry` in `GameSession` with `BuildServiceBuildingCommand` and a `ServiceBuildingBuilt` event, and save snapshot entries.
- **Presentation** (`Mogul.Presentation`): `ServiceBuildingView` (snow levels, plinth), `ServiceVehicleView`, a presenter that spawns buildings and their parked vehicles, a preview, prefab sets.
- **Tools** (`Mogul.Tools`): `Tools/Services/ServiceBuildTool` (`IBuildTool`), registered under the new category. It is shared with `assets-ski-school` (issue #11): whichever change lands first creates the category, tool and picker, and the other adds its items to them (design §7).
- **UI** (`Mogul.UI`): `BuildCategory.Services`, a services icon, the build row's fourth tile, `ServicePicker` (UXML/USS) and issue texts; `BuildStepBar` is reused.
- **Content**: Blender sources in `art/blender/buildings/services/` and `art/blender/vehicles/`, FBX exports and prefabs under `game/Assets/Mogul/Content/{Models,Prefabs}/Buildings/Services/` and `.../Vehicles/`, new palette swatches if missing (signal red, rescue orange, groomer red, rubber black).
- **Editor**: prefab builders, a `ServiceGallery` scene for review, `GameSceneSetup` wiring.
- **Depends on** `game-player-hud` (build menu and categories), `game-play-build-appartments` (overlap footprints, tree removal path, build tool pattern) and `game-save-game` (save snapshot). All three are implemented or nearly so on `development`.
