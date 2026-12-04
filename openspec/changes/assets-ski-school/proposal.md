# Proposal

> GitHub issue: [#11 [3D] - Ski school: ski garden, school building and instructors](https://github.com/hexmasternl/mogul/issues/11)

## Why

Beginners and children are a large share of the visitors (visitors.md §2, §4), and the game plan lists the ski school as a core service (game plan §8, §10). The resort has nowhere to teach them yet: there is no beginners' area, no ski school building and no instructor figures. This change adds the assets and the build flow, so later changes for lessons, staff wages and ski-school income have something to work with.

## What Changes

- Add a **ski garden**: a 40 m × 20 m fenced beginners' area with orange safety netting all round, a 30 m conveyor belt (magic carpet) along one long side inside the netting, and decorated upright wooden boards with a hole large enough for a child to ski through. The garden follows the terrain and can be placed where the ground under it is at most **30 %** steep (about 16.7°).
- Add a **ski school building**: a two-storey alpine building with a ski school sign, orange accents, a covered meeting point and ski and board racks.
- Add **instructor figures**: a male and a female instructor in a bright orange suit with a white stripe around the waist, each in a ski and a snowboard variant (every instructor teaches both), in a standing pose, with levels of detail.
- Add **instructors to the school**: a built school has 3 instructors and can have between 3 and 10. The session has hire and dismiss commands; the instructors stand in the school's nearest ski garden, one figure per instructor.
- Add a **Services** option to the build row, after Accommodation. It opens a picker with **Ski garden** and **Ski school**. Ski school is disabled with the caption "Place a ski garden first" until at least one ski garden exists.
- Placement works like apartments: a preview that follows the mouse or is moved by tap and drag, Rotate left / Rotate right, Place, Back and Cancel, and a valid/invalid state with a reason ("too steep", "too uneven", "outside the map", "space taken").
- Built gardens and schools, with each school's instructor count, are kept in the game session and saved.
- The garden and the school show the four building snow levels.
- Not included: lessons, visitors in ski school, skill progress, prices, wages and income, a building details panel with a hire button, animated instructors, visitors riding the conveyor belt, demolishing or moving.

Assumptions recorded here (the issue left them open; also in design.md "Open Questions"):
- "Max 30 %" is a gradient (rise over run) of 30 %, about 16.7°, checked anywhere under the garden. No minimum slope.
- The garden follows the terrain; it is not flattened. The conveyor runs straight up the long side, and the first preview faces the conveyor uphill.
- The school building has its own rule like apartments (ground no steeper than 10°, relief under 2 m) and need not stand next to a garden.
- "Available when the garden has been placed" means at least one ski garden exists. The number of schools is not limited.
- Expanding to 10 instructors is supported in the session; the button for it comes with a building details panel in a later change.
- Instructor figures are standalone. When the visitor figures of issue #13 exist, the instructors should share their rig and proportions.
- Building costs nothing yet, as with apartments.
- The ski school is outside the MVP scope of game plan §15.

## Capabilities

### New Capabilities

- `ski-school-catalogue`: the ski garden and ski school as data: sizes, the conveyor length, the number of ski-through boards, and the instructor limits.
- `ski-school-models`: what the garden, the school building and the instructors look like: real scale, the netting, conveyor and boards, the instructor uniform, the alpine style, budgets, levels of detail and snow.
- `ski-school-placement`: where a garden and a school can stand: the 30 % rule for the garden, the school's flatness rule, the playable map, overlap with other buildings, and the trees removed.
- `ski-school-instructors`: the instructors of a school: starting with 3, hiring and dismissing between 3 and 10, and the instructor figures shown in the garden.
- `ski-school-build-tool`: the Services option in the build row, the picker with the ski school locked until a garden exists, the preview, rotation, validity feedback, placing, cancelling, and saving what was built.

### Modified Capabilities

None in `openspec/specs/`. The build row's option list comes from the `build-menu` capability of the open `game-player-hud` change (Slopes, Lifts, Accommodation); this change adds a fourth option, Services, as part of `ski-school-build-tool`. When `game-player-hud` is archived, its `build-menu` spec must list Services too (see design.md decision 6).

## Impact

- **Simulation** (`Mogul.Simulation`): new `Services/SkiSchool/` types (catalogue, `SkiGardenPlacement`, `SkiSchoolPlacement`, registries for built gardens and schools, instructor count), `GameSession` build, hire and dismiss commands with `SkiGardenBuilt`, `SkiSchoolBuilt` and `InstructorsChanged` events, and new save snapshot lists.
- **Presentation** (`Mogul.Presentation`): garden, school and instructor views and presenters, previews, snow through `IBuildingSnowView`.
- **Tools** (`Mogul.Tools`): `ServiceBuildTool` registered for the new `BuildCategory.Services`.
- **UI** (`Mogul.UI`): a Services tile in the build row, a service picker (UXML/USS), issue texts; `BuildStepBar` reused.
- **Content**: Blender sources in `art/blender/services/ski-school/` (LFS), FBX and prefabs under `game/Assets/Mogul/Content/{Models,Prefabs}/Services/SkiSchool/`, an `orange-netting` and `instructor-orange` swatch in `MogulPalette.png` if missing.
- **Save format**: new lists in `SaveSnapshot`, with a format version step as `game-save-game` describes.
- **Docs**: `docs/game-plan.md` §8 and `docs/visitors.md` get a note on the ski garden, the instructor uniform and the 3–10 instructors.
- **Depends on** `game-player-hud` (build row, registry), `game-play-build-appartments` (placement tool pattern, overlap with built apartments), `game-save-game` (snapshots). Shares the Services build category, tool and picker with the open `game-play-build-service-buildings` change (issue #10); whichever lands first adds them and the other adds its items (design.md decision 6). Instructor figures should later move to the rig of the open `assets-visitor-characters` change (issue #13).
