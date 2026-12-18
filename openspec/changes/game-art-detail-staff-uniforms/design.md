# Design

## Context

The look-and-feel standard (docs/look-and-feel.md §7.1, §8.8, approved in the visitors-and-staff pilot, §9) puts staff on the same figure as visitors, with fixed uniforms. Today:

- **Instructors** are their own static figures from `art/blender/services/ski-school/build_instructors.py` (a one-piece orange suit, 1,500 triangles, `Instructor_Male` / `Instructor_Female` with `Instructor_Skis` / `Instructor_Board` props), instantiated as GameObjects by `SkiInstructorPresenter` through `SkiSchoolPrefabSet.InstructorAt` in the fixed order male skis, female board, female skis, male board.
- **Mechanics** are `MechanicFigure`: Unity capsules and spheres in an orange suit and dark trousers, created per mechanic by `MechanicPresenter` under its snowmobile view.
- **Medics** don't exist; `game-play-ski-patrol-rescue` (#54) plans a `PatrollerFigure` on the mechanic rig with a red-and-white-cross material.
- **Visitors** are drawn without scene objects by `VisitorRenderer` (GPU instanced, one shared material, per-instance colour regions and baked bone animation from `VisitorRenderAssets` / `VisitorCharacterSet`). #154 (`game-art-detail-visitors`) rebuilds that figure to §8.8 at 3,000 / 900 / 250 triangles.

This change depends on #154 and is built on its kit.

## Goals / Non-Goals

**Goals**
- Three uniforms (instructor, worker, medic) for both sexes on the §8.8 figure, with the §8.8 *Staff marks*.
- Only skin, hair and height vary per person; suit colours are fixed.
- Instructors and mechanics in the game use the new figures; the medic is ready for #54.
- No new material, no new texture, no save format change; visitor drawing budgets still hold.

**Non-Goals**
- Placing medics, patrol behaviour, kneeling or treating poses (#54).
- New animation clips.
- The ski school building and garden (#162), snowmobiles and sleds (#168), the visitor figure itself (#154).
- The school's name printed on the instructor's back panel.

## Decisions

### 1. Staff are extra characters in the visitor character set

`build_staff.py` (under `art/blender/characters/staff/`) imports `visitor_kit` and builds six characters, `staff.instructor.male`, `staff.instructor.female`, `staff.worker.male`, `staff.worker.female`, `staff.medic.male`, `staff.medic.female`, on the same rig, in the same export format and with the same LOD0 / LOD1 / LOD2 / card levels as the 20 visitor designs. The instructor bodies take the skier and the snowboarder gear from the kit (both variants share one body, as today), the medic takes red skis and poles, the worker no gear.

Cuts follow §8.8: instructor and medic are two-piece jackets with helmet and goggles; the worker is the one-piece cut with a beanie, sunglasses and a stand-up collar. The medic omits the accent shoulder yoke. *Alternative:* keep instructors as separate static models. Rejected: they would not play the visitor clips (teaching groups ski behind them) and would keep a second figure style.

### 2. Marks are fixed-swatch vertices; regions carry the uniform

Every vertex has a colour region (§8.8). The body regions get the uniform swatches through a **fixed staff look** (jacket, trousers, headwear, accent, equipment set per kind of staff, table in §8.8 *Staff marks*), and the marks (waist stripe, back panel, reflective bands, tool belt and pouch, cross) are panels 4 mm proud and 5 mm thick on the jacket's own vertex angles, coloured by their own fixed palette swatch, like the visitor's fixed parts. Skin and hair stay regions, so they vary per person.

LOD1 keeps every mark (the panels are a few quads each); LOD2 drops the marks but keeps the body regions, so a far instructor is orange, a worker red and a medic white with a red helmet; the card takes the jacket colour.

### 3. Fixed look per kind, variation from the staff id

A `StaffLook` (presentation side) maps a kind of staff to its fixed region swatches. Skin (6 tones), hair (6 colours) and height (0.94–1.06) come from a deterministic hash of the staff member's id with the visitor generator's tables, so a staff member looks the same after save and load without storing anything. Sex comes from the same hash for mechanics and medics; instructors keep `SkiSchoolPrefabSet.InstructorAt`'s order so the garden keeps its male/female and skis/board mix.

### 4. Drawing staff

Staff are few (at most 10 instructors per school, 4 mechanics per garage), but they must share the visitor material to keep the "no new material" rule and to play the baked clips. The presenters keep a lightweight anchor `Transform` per staff member for position, pooling and picking as today, without a `MeshRenderer`; a small staff draw source feeds those anchors, their clip and their fixed look into the same instanced draw path as visitors (`IVisitorRenderSource` or a sibling source drawn by `VisitorRenderer`). *Alternative:* a `SkinnedMeshRenderer` per staff member. Rejected: it needs its own material instance per colour set and a second animation path.

### 5. Clips per situation

Only existing clips are used:

| Staff | Situation | Clip |
| --- | --- | --- |
| Instructor | Standing in the garden | Ready on snow (snowboarders front foot strapped in) |
| Instructor | Leading a group | Skiing or boarding (straight, turning) |
| Worker | Riding the snowmobile | Resting sitting, placed on the snowmobile seat |
| Worker | Working at the top station | Resting standing, facing the station |
| Medic | Gallery only | Ready on snow and standing while holding gear |

A dedicated working clip and the medic's kneeling pose are later work.

### 6. Retiring the old figures

`build_instructors.py` and its four FBX exports, the instructor entries of `SkiSchoolPrefabSet` and `SkiSchoolPrefabBuilder`, and `MechanicFigure` are removed once the new figures are drawn. The ski school gallery and the service gallery show the new staff figures; the medic appears in the gallery only.

### 7. Night

Staff have no emissive parts; the worker's `galvanised` bands are ordinary matte-metal swatch vertices, so they stay silver at night (§6.1).

## Risks / Trade-offs

- **Budget:** the pilot measured three staff figures up to 7 % over 3,000 / 900 → trim per §8.8 (pocket boxes, one torso ring) before asking to raise the budget; the build report fails above budget.
- **Overlapping spec edits:** `ski-school-models` "Triangle budgets and levels of detail" names 1,500 triangles for an instructor, and #162 modifies that requirement for the garden and school → this change does not touch it; #162 is asked to drop its instructor clause (open question in the proposal). Until then the instructor budget in `staff-figures` (3,000) is the one the build checks.
- **#54 conflict:** `game-play-ski-patrol-rescue` specifies a red patroller jacket with a white cross → the change that lands second reconciles it with the medic uniform; this change does not edit #54.
- **Seated worker on the snowmobile:** the resting-sitting clip may not match the snowmobile seat height and handlebars → measure in the review render and offset the anchor in `MechanicPresenter`; a riding clip is a later change if the pose reads wrong.
- **Mechanic picking:** `MechanicFigure` had no colliders, picking goes through the snowmobile view → unchanged.

## Migration Plan

Art first (build, report, renders), then the draw source and the instructor presenter, then the mechanic presenter, then remove the old figures. No save migration.

## Open Questions

See the proposal: #54's patroller colours, the shared `ski-school-models` budget requirement with #162, and the budget trim.
