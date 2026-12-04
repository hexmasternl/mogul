# Tasks

## 1. Catalogue and placement

- [x] 1.1 Add `SkiSchoolCatalogue` with the ski garden and ski school items in `Mogul.Simulation/Services/SkiSchool/` (design §1); verify with edit-mode tests: two items with unique ids, garden 40 × 20 m with a 30 m conveyor, at least 3 boards and max gradient 0.30, school 16 × 10 m, 2 storeys, instructors 3 / 3 / 10
- [x] 1.2 Add `GameSession.BuildingFootprints()` (apartments, gardens, schools) and point the apartment check at it (design §4); verify the existing apartment placement tests still pass and a new test refuses an apartment on a built garden with `SpaceTaken`
- [x] 1.3 Implement `SkiGardenPlacement.Evaluate` (design §2: 2 m sampling, gradient ratio per cell, issue order OutsideMap > TooSteep > SpaceTaken, conveyor and netting heights, trees inside); verify with edit-mode tests on synthetic fields: flat valid, 12–20 % valid, 35 % patch TooSteep, corner off the map OutsideMap, overlap with a school SpaceTaken, edge contact valid, trees counted, two calls equal
- [x] 1.4 Implement `SkiSchoolPlacement.Evaluate` (design §3: 10°, 2 m relief, floor at the highest sample, issue order OutsideMap > TooSteep > TooUneven > SpaceTaken); verify with edit-mode tests: 6° / 1.2 m valid with the floor at the highest sample, 8° / 2.4 m TooUneven, 12° TooSteep, overlap SpaceTaken, deterministic

## 2. Session, instructors and saving

- [x] 2.1 Add `SkiGardenRegistry`, `SkiSchoolRegistry`, `CheckSkiGarden`, `CheckSkiSchool`, `BuildSkiGardenCommand` and `BuildSkiSchoolCommand` with `SkiGardenBuilt` and `SkiSchoolBuilt` events (design §5); verify with edit-mode tests that a valid build adds the item, removes its trees and raises `TreesCleared` then the built event, an invalid build changes nothing, and a school build is refused while no garden exists
- [x] 2.2 Add `HireInstructorCommand` and `DismissInstructorCommand` with `InstructorsChanged`; verify with edit-mode tests: a new school has 3, 7 hires reach 10, an 11th hire is refused, dismissing at 3 is refused, the event fires only on a change
- [x] 2.3 Add `SkiGardens` and `SkiSchools` to `SaveSnapshot`, bump the format version and restore them on load (design §5); verify with edit-mode tests that a save round trip keeps positions, rotations and instructor counts, and a save without the lists loads with none

## 3. Models

- [x] 3.1 Build the ski garden pieces in Blender through the MCP server in `art/blender/services/ski-school/` with build scripts (design §8: netting panels and posts with the bottom entrance, conveyor belt with ramps and supports, 5 ski-through boards); verify with `look` renders and a script report of sizes (40 × 20 m netted area, 30 m belt, board holes ≥ 1.0 × 1.2 m) and triangle counts within budget
- [x] 3.2 Build the ski school building (timber chalet on a plastered base, "SKI SCHOOL" board, orange shutters, covered meeting point, ski and board racks); verify with a `look` render next to a Regular Small apartment from the default game camera and a report of the footprint, storeys and triangles
- [x] 3.3 Build the male and female instructor bodies (orange suit, white waist stripe 8–12 cm, helmet, goggles, standing pose) and the ski and board props; verify with `look` renders of all four variants, heights within the spec ranges and triangle counts ≤ 1,500 each including the prop
- [x] 3.4 Make LOD1 and the distant levels for all models and add any missing palette swatches (`instructor-orange`, `netting-orange`) to `MogulPalette.png`; verify the report shows each LOD1 within 30 % of its LOD0 and only palette and building roof materials are used
- [x] 3.5 Export the FBX files to `game/Assets/Mogul/Content/Models/Services/SkiSchool/` (1 unit = 1 m, LFS) and create prefabs; verify with an editor test that every prefab exists, has a `LODGroup` with three levels and uses only shared materials

## 4. Presentation

- [x] 4.1 Add `SkiGardenView` that places netting posts, panels, boards and the conveyor on the placement's sampled heights, and `SkiSchoolView` with the plinth; both implement `IBuildingSnowView` (design §10); verify with play-mode tests on a 25 % uneven field that no post, board leg or conveyor support floats, the conveyor stays within +0.3 / −0.1 m of the ground, and each snow level gives the right materials with the belt clear
- [x] 4.2 Add presenters for `SkiGardenBuilt` and `SkiSchoolBuilt` and previews built from the same prefabs (colliders off, not registered for snow, invalid tint); verify with a play-mode test that building spawns one view at the session's placement and the preview does not grow `BuildingSnowViews`
- [x] 4.3 Add `SkiInstructorPresenter` (design §9); verify with play-mode tests that the first school shows 3 figures in the nearest garden with both sexes and both props, going to 5 shows 5, and going back to 3 removes the last two

## 5. Build tool and UI

- [x] 5.1 Check whether `game-play-build-service-buildings` has landed. If not, add `BuildCategory.Services`, the Services tile with icon in the build row UXML and `BuildMenuController.Order` (design §6); either way verify with play-mode tests that the row shows Slopes, Lifts, Accommodation, Services in order, each at least 72 × 72 reference pixels, and that there is exactly one Services tool
- [x] 5.2 Add the Ski garden and Ski school cards to the service picker (create `ServicePicker` (UXML/USS) with Cancel if it does not exist yet), the ski school card locked with "Place a ski garden first" while no garden exists; verify with play-mode tests that the card is disabled and inert in a new game, enabled after a garden is built and after loading a save with a garden, and that cards are at least 44 × 44 px
- [x] 5.3 Add the garden and school placement modes to the Services build tool (create `ServiceBuildTool`, `IBuildTool` registered for Services, if it does not exist yet) with the placement flow of design §7 and issue texts in `SkiSchoolIssueText`; verify with play-mode tests: the first garden preview faces uphill at the screen-centre hit, Rotate and Q / E turn by 15°, a touch tap moves without placing, Place on a valid spot builds and ends the tool, Place is disabled with the right reason on an invalid spot, Back returns to the picker, Cancel builds nothing
- [x] 5.4 Wire the presenters and the tool into the Game scene in `GameSceneSetup`; verify by building a garden, then a school, saving and continuing in the Game scene, with a review screenshot of the garden with its instructors and the school
  - Applied unattended, so the interactive build / save / continue in the Game scene was not done by hand. `SkiSchoolSaveEndToEndTests` covers it in play mode: a garden built through the Services build row, picker and placement mode, a school built next to it with 5 instructors, Main menu (save), Continue: same gardens and schools, 5 figures, Ski school card enabled. Review captures (`Mogul.Editor.Buildings.SkiSchoolGallery.Capture`, the service gallery's batch-mode render path, built through the session commands and the game's presenters on a 12 % rippled slope) are in `art/blender/services/ski-school/ski_school_review_moderate.png`, `ski_school_review_heavy.png` and `ski_school_instructors_close.png`.

## 6. Docs and integration

- [x] 6.1 Add notes to `docs/game-plan.md` §8 and `docs/visitors.md` (ski garden 40 × 20 m with a 30 m conveyor on slopes up to 30 %, instructors in orange with a white waist stripe, 3 to 10 per school) linking to this change's specs; verify the links resolve and the tables render
- [x] 6.2 Place 4 gardens and 4 schools with 10 instructors each in a profiling scene; verify on the Medium quality tier that they add no more than 0.3 ms of GPU time and stay within the 4 ms frame budget (engine.md §10)
  - Measured headless with the Windows Mono profiling player (`Mogul.Editor.ProfilingBuild.BuildAndProfile`; no IL2CPP module on this machine) on 2026-12-04, Medium tier at 1920×1080, i7-14700HX with an RTX 1000 Ada laptop GPU. `OverviewProfiler` now builds 4 ski gardens (conveyor uphill) and 4 ski schools hired up to 10 instructors each (40 figures) through the game session in the start view, nearest valid ground first (about 300 m from the camera), so the Game scene's own presenters show them. GPU frame medians: start view 3.00 ms without, 2.99 ms with (p95 3.05 / 3.05); overview 2.36 ms without, 2.38 ms with. The ski school items add under 0.05 ms of GPU (within run-to-run noise), well under 0.3 ms, and the whole start-view frame stays at 3.0 ms GPU, within the 4 ms budget. Not measured: a close-up camera with everything at LOD0, and the integrated-graphics target device (follow-up, as for the hotels).

## Workflow follow-up

- Follow up with a building details panel (tap a building) that offers Hire instructor / Dismiss instructor using the session commands from 2.2.
- Follow up with lessons: visitors booking ski school, using the garden and conveyor, skill progress, prices and instructor wages (financial.md §5).
- When the visitor figures of issue #13 (`assets-visitor-characters`) exist, move the instructors onto the shared rig.
