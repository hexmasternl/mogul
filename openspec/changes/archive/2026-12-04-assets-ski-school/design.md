# Design

## Context

What exists today (observed in `game/Assets/Mogul`):

- The build row (`UI/Build/BuildMenuController`, `BuildCategory` = Slopes, Lifts, Accommodation) starts one `IBuildTool` per category through `BuildToolRegistry`. A tile whose category has no tool shows "Coming soon". Tools register via `BuildToolRegistry.Current` / `Ready`.
- `Tools/Buildings/ApartmentBuildTool` (Accommodation) is the placement pattern: a design picker, a preview that follows the mouse or is moved by tap and drag (`BuildPointer.Claimed`, tap slop), `BuildStepBar` with Place, Rotate left/right, Back and Cancel, and issue texts from a static class.
- `GameSession` keeps the height field and trees, `ApartmentRegistry Apartments` with `Footprints`, `CheckApartment` and a build command that raises `TreesCleared` and `ApartmentBuilt`. `ApartmentPlacement` already does the rotated-rectangle overlap and the trees under a footprint.
- Shared building snow: `BuildingSnowLevel`, `BuildingSnowPresenter`, `IBuildingSnowView`, `BuildingRoof_*.mat`.
- Saving (`game-save-game`): `SaveSnapshot` lists per built thing, `GameSession.Saving`, a format version.
- `Simulation/Services` and `Presentation/Visitors` are empty: there are no service buildings and no people yet.

## Goals / Non-Goals

**Goals:**
- Models for the ski garden, the ski school building and the instructors, in the art direction of the design system.
- Build both through the same seams the apartment tool uses, with the ski school locked until a garden exists.
- Keep built gardens and schools, and each school's instructor count, in the simulation and in saves, so lessons and staff can use them later.

**Non-Goals:**
- Lessons, visitors, skill progress, prices, wages and income.
- A building details panel; animation; demolition.
- A general service-building framework beyond what the shared Services picker needs (decision 6).

## Decisions

### 1. Catalogue

`Simulation/Services/SkiSchool/SkiSchoolCatalogue` holds two entries:
- `service.ski-garden`: footprint 40 × 20 m (long axis along local +Z, uphill), conveyor 30 m long and 1.0 m wide inside the netting along the local −X side, starting 5 m from the bottom edge, 5 ski-through boards, max gradient 0.30.
- `service.ski-school`: footprint 16 × 10 m, 2 storeys, instructors start 3, min 3, max 10, max ground 10°, max relief 2 m.

Values are constants in one place so tests and the docs pin the same numbers.

### 2. Garden placement follows the terrain

`SkiGardenPlacement.Evaluate(field, centre, yaw, built footprints, trees, removed trees)` samples the rotated 40 × 20 m rectangle every 2 m. The gradient at a sample is the height-field gradient of the cell under it (one grid spacing, as the hotel check does), as a ratio; above 0.30 at any sample gives `TooSteep`. Issue order: `OutsideMap` > `TooSteep` > `SpaceTaken`. The result holds the sampled heights along the conveyor line and the netting outline, so the view drapes the netting posts and lays the conveyor on the terrain; the conveyor is a straight belt from its bottom to its top sample with short legs where the ground dips, so it never cuts into the terrain by more than 0.1 m. Trees inside the footprint are returned and removed when built.
*Why a ratio and no flattening:* a magic carpet runs on the slope itself; flattening a 40 m area would remove the hill the beginners need.

### 3. School placement like apartments

`SkiSchoolPlacement` reuses the apartment slope check (steepest ground and relief under the footprint), with the school's 10° / 2 m limits, floor at the highest point and a stone plinth skirt instead of poles. Issue order: `OutsideMap` > `TooSteep` > `TooUneven` > `SpaceTaken`.

### 4. One overlap set for buildings

Overlap is the rotated-rectangle test `ApartmentPlacement` already has, run against the union of built apartment, garden and school footprints (`GameSession.BuildingFootprints()`), and the apartment check is pointed at the same union, so an apartment can no longer be placed on a garden or school. Lifts and pistes stay out of the overlap check, as for apartments.

### 5. Session, events and saving

`GameSession` gains `SkiGardenRegistry SkiGardens`, `SkiSchoolRegistry SkiSchools` (`BuiltSkiSchool` with `Id`, `Centre`, `Yaw`, `FloorAltitude`, `Instructors`), `CheckSkiGarden`, `CheckSkiSchool`, `BuildSkiGardenCommand`, `BuildSkiSchoolCommand` (refused when no garden exists), `HireInstructorCommand` and `DismissInstructorCommand` (clamped to 3..10, return false at the limits), and events `SkiGardenBuilt`, `SkiSchoolBuilt`, `InstructorsChanged`. `SaveSnapshot` gains `SkiGardens` and `SkiSchools` lists and the format version goes up by one; a save without the lists loads with none.

### 6. Services in the build row

The open change `game-play-build-service-buildings` (issue #10) also adds `BuildCategory.Services`, a Services tile and a service build tool with a picker. `BuildToolRegistry` allows one tool per category, so there must be **one** Services tool and **one** picker:
- If `game-play-build-service-buildings` lands first, this change adds the Ski garden and Ski school cards to its picker and the two placement modes to its tool; nothing new is registered.
- If this change lands first, it adds `BuildCategory.Services` after `Accommodation`, the tile with an icon in the HUD UXML and `BuildMenuController.Order`, and a `Tools/Services/ServiceBuildTool` with `UI/Build/Services/ServicePicker`, written so further service items can be added as cards; the other change then adds its buildings to them.

Either way the picker shows a Ski garden card (40 × 20 m, 30 m conveyor) and a Ski school card (3–10 instructors). The ski school card is disabled with the caption "Place a ski garden first" while `SkiGardens.Count == 0`, and re-checks when `SkiGardenBuilt` fires or a save loads.
The `build-menu` requirement "Build categories" of the open `game-player-hud` change lists three options; when that change is archived, the archived spec must list Services as the fourth.

### 7. Placement flow

Copied from `ApartmentBuildTool`: mouse hover moves the preview and a click within the tap slop places when valid; touch taps and drags move it; the step bar has "Place the ski garden" / "Place the ski school", the item name, Place, Rotate left, Rotate right (15° steps), Back and Cancel; Q / E rotate, Enter places, Escape goes back. The first garden preview stands at the screen-centre terrain hit with its conveyor pointing uphill (yaw from the terrain gradient, rounded to 15°). Re-check only when the preview moved more than 0.25 m or rotated. One item per tool run.

### 8. Models

Made in Blender through the MCP server, sources in `art/blender/services/ski-school/` with build scripts, exported to FBX:
- **Garden:** netting as a strip of orange mesh panels between posts every 4 m, 1.2 m high, with an opening of 3 m at the bottom end; conveyor as a low belt (0.25 m high) with side skirts, a bottom loading ramp and a top unloading ramp, and an optional low gallery roof left out (open belt); 5 ski-through boards: painted plywood shapes (bear, mountain, sun, snowman, star) 1.8 m high with a 1.0 m wide × 1.2 m high hole, on two legs. Pieces are separate meshes placed by the view on the sampled terrain heights.
- **School:** timber chalet over a plastered base, pitched roof, "SKI SCHOOL" board, orange window shutters, a covered meeting point with a sign post, ski and board racks.
- **Instructors:** low-poly humanoids at real height (male 1.80 m, female 1.68 m), orange (`instructor-orange`) one-piece suit with a white waist band 8–12 cm high, helmet and goggles, standing pose holding skis or a board. Ski and board are separate props, so one body per sex covers both variants.
Budgets: garden LOD0 ≤ 12,000 triangles including netting and boards, school LOD0 ≤ 6,000, instructor LOD0 ≤ 1,500 including prop; LOD1 ≤ 30 % of LOD0; distant level: garden outline strip and conveyor box, school impostor ≤ 12 triangles, instructor ≤ 2 quads. Materials from the palette atlas only.

### 9. Instructors in the garden

`SkiInstructorPresenter` places one figure per instructor of each school in the garden nearest to it, standing in a row near the bottom of the garden, alternating male/female and skis/board in a fixed order (instructor 1: male skis, 2: female board, 3: female skis, 4: male board, ...), facing downhill. On `InstructorsChanged` it adds or removes figures from the end of the row. No simulation of instructors.

### 10. Snow

The garden view and school view implement `IBuildingSnowView`. The school roof uses `BuildingRoof_*`; the garden shows snow only on the board tops and the conveyor skirts (the belt itself stays clear, it is running), and the ground snow comes from the terrain.

## Risks / Trade-offs

- [A garden draped on 30 % ground looks steep for beginners] → Take the issue's number; the docs note greens go up to about 21 %. Open question below.
- [Adding a fourth build tile changes a spec of an unarchived change] → Recorded in decision 6 and the proposal; the tile only appears with this change.
- [Two service changes add `BuildCategory.Services` at once (this one and `game-play-build-service-buildings`)] → One enum value, one tile, one tool, one picker; the second change to land merges into the first (decision 6).
- [Netting along 120 m of perimeter adds many triangles] → Netting panels are flat quads with an alpha-free mesh pattern texture from the atlas; LOD1 drops posts to every 8 m.
- [Instructors without the visitor rig from issue #13] → Standalone, static meshes now; swap to the shared rig later without changing these specs.

## Migration Plan

Additive. Old saves load with no gardens or schools. The apartment overlap check now also sees gardens and schools; existing saves have none, so nothing changes for them. Rollback is reverting the change's commits; the Services tile then returns to "Coming soon" or disappears with its enum value.

## Open Questions

- Is 30 % (16.7°) right for a beginners' garden, or was 30 % meant as something else? Should there be a minimum slope?
- Should a school have to stand within some distance of a garden, and should there be one school per garden?
- Where should the instructors stand: in the garden (as here) or at the school's meeting point?
- When hiring needs a UI: a building details panel (tap a building) is the expected place; which change brings it?
- Should the conveyor get a gallery roof (common in the Alps) as an upgrade?
