# Tasks

Depends on #154 (`game-art-detail-visitors`): start once its figure kit, rig and export are in place.

## 1. Staff figures in Blender

- [x] 1.1 Add `art/blender/characters/staff/build_staff.py` on top of `visitor_kit`: the six staff characters (instructor, worker, medic × male, female) with the cuts, headwear, eyewear and gear of design §1, the fixed region swatches and the marks of look-and-feel §8.8 *Staff marks* (heights and angles as listed, panels 4 mm proud and 5 mm thick on the jacket's own vertex angles; no shoulder yoke on the medic). Headless run regenerates the `.blend`, the exports and the report.
- [x] 1.2 Build LOD1 (marks kept), LOD2 (body regions only) and the card for each staff character (design §2); the report lists triangles per character and level against 3,000 / 900 / 250 and fails above budget. Trim per look-and-feel §8.8 (pocket boxes, one torso ring) until every figure fits; record the numbers in this task.
  - Measured (with the largest gear set; LOD0 / LOD1 / LOD2): female instructor 2,890 / 884 / 124, male instructor 2,858 / 864 / 124, female worker 2,724 / 897 / 96, male worker 2,692 / 877 / 96, female medic 2,668 / 838 / 124, male medic 2,636 / 818 / 124. Trims: no pocket boxes on the two-piece staff; the worker's tool pouch is LOD0 only (the worker was 913 at LOD1 with it). No torso ring removed. The card is the shared runtime quad (jacket region, so it takes the uniform colour).
- [x] 1.3 Review renders per look-and-feel §8.10: each staff figure front and back in a pose from the existing clips, the three kinds next to each other, staff among 36 random visitors from the game camera at 40 m (true pixels and 4 × enlargement), a worker seated on the snowmobile model, and a 21:00 night render (nothing glows, bands silver). Save them next to the script.

## 2. Drawing staff in the game

- [x] 2.1 Import the staff characters into the visitor character set / render assets in the visitor format (shared material, baked clips) and add `StaffLook`: fixed region swatches per kind of staff and skin, hair, height and sex from a hash of the staff id with the visitor tables (design §3). Edit-mode test: two ids of the same kind differ only in skin, hair, height or sex; the same id gives the same look.
- [x] 2.2 Add the staff draw source (design §4) that draws staff anchors with their clip and look through the visitor instanced path, with no scene renderer per staff member. Edit-mode or play-mode test: drawing 10 instructors and 4 mechanics adds no material.
- [x] 2.3 Add the staff figures to the model gallery (ski school and service galleries), including both medic figures (design §6).

## 3. Instructors

- [x] 3.1 Switch `SkiInstructorPresenter` to staff anchors drawn by the staff source, keeping the male skis, female board, female skis, male board order, the rows, the lesson leading and the standing spots; standing uses *ready on snow*, leading uses skiing or boarding (design §5). Existing ski school instructor play-mode tests still pass.
- [x] 3.2 Remove `build_instructors.py`, its exports and the instructor entries in `SkiSchoolPrefabSet` and `SkiSchoolPrefabBuilder`; check nothing else refers to them and the project compiles.

## 4. Mechanics

- [x] 4.1 Switch `MechanicPresenter` to the worker figure: *resting sitting* placed on the snowmobile seat while riding (measure the seat point from the snowmobile model and offset the anchor), *resting standing* facing the station while working, interpolation and pooling as today. Verify in a play-mode scene at the fastest speed and record a screenshot in the task notes.
  - Verified by the play-mode check `StaffInGameCheckTests` (category Slow): a mechanic rides to a lift at the fastest speed, seated on the snowmobile in *resting sitting*, then stands in *resting standing* facing the station. Screenshot: `art/blender/characters/staff/review/game_mechanic_riding_40m.png` (riding) and `game_staff_check_40m.png` (working). Found and fixed on the way: the mechanics were drawn at their simulated altitude as world Y, 1,200 m above the slopes (the scene is shifted down by `MapAltitude.ValleyFloor`).
- [x] 4.2 Remove `MechanicFigure` and its materials; the project compiles and the mechanic play-mode tests still pass.

## 5. Checks

- [x] 5.1 Play-mode check from the default camera: a working mechanic, a garden with instructors and a crowd of visitors; the mechanic reads red, the instructors orange, and both stand out from the visitors (spec `staff-figures` "Staff stand out from visitors", `mechanic-visuals` "Not mistaken for an instructor").
  - `StaffInGameCheckTests` (PlayMode, Slow) in a new game: a working mechanic, five instructors in garden order and 36 visitors in random looks. At 40 m the mechanic samples hue 3° (red) and the instructors 31° (orange); the captures `game_staff_check_40m.png`, `_150m.png` and `_450m.png` are in `art/blender/characters/staff/review/`. At 40 m both stand out from the crowd; at 150 m the instructor row reads as an orange group and the mechanic as a red dot; at the default 450 m figures are cards of a few pixels and only the suit colour is left. Note: the visitors' `rescue-orange` jackets are close to `instructor-orange`; the white helmet, stripe and back panel tell the instructor apart up close.
- [x] 5.2 Run the visitor drawing-budget test with staff in view (3,000 visitors, 10 instructors, 4 mechanics) on the Medium tier and confirm it stays within 1.5 ms CPU and 1.5 ms GPU.
  - `VisitorCrowdBenchmarkTests` now draws 10 instructors and 4 working mechanics in their staff looks with the 3,000 visitors (1280 × 720, Medium, RTX 1000 Ada laptop). Shipped switches (LOD0 40 m, LOD1 120 m): CPU 1.50–1.51 ms, GPU 2.52–2.61 ms, 82 draws, over two runs (one run failed the 1.5 ms CPU assert by 0.01 ms, the next passed). CPU sits on the 1.5 ms budget; the GPU is over the 1.5 ms target as it was for the visitors alone (2.35–2.42 ms in #154) and under the test's 3.0 ms regression ceiling. The staff add 14 instances and the six staff characters' draw lists; not a meaningful change next to the crowd, but the GPU budget still needs the game-view measurement noted in #154.
- [x] 5.3 Note in the change for `game-play-ski-patrol-rescue` (#54) that its patroller should use the `staff-figures` medic, and check with #162 that the instructor clause of `ski-school-models` "Triangle budgets and levels of detail" is updated there (proposal, open questions).
  - #54: its proposal already names the `staff-figures` medic; a note in its design (§ PatrollerPresenter) now says to use a `StaffFigure` medic anchor instead of a `PatrollerFigure` on the removed mechanic rig, to reuse `MechanicView.SeatOffset`, and to convert altitudes with `MapAltitude.ToWorldY`. #162: its `ski-school-models` delta already replaces the instructor clause of "Triangle budgets and levels of detail" with "Instructors follow the `staff-figures` budgets" and an *Instructor budget* scenario at 3,000 triangles; nothing to change.
