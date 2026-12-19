# Proposal

> GitHub issue: [#155 3D detail: staff uniforms for instructors (orange), mechanics and workers (red) and medics (white, red cross)](https://github.com/hexmasternl/mogul/issues/155)

## Why

Staff have to stand out in a crowd of thousands of colourful visitors, and today they don't do that well or consistently. Ski instructors are a separate, simple orange one-piece figure (1,500 triangles), the mechanic is a placeholder of Unity capsules in an orange jacket, which clashes with the instructors, and medics don't exist yet. The approved look-and-feel standard ([docs/look-and-feel.md](../../../docs/look-and-feel.md) §7.1, §8.8, pilot §9) and the design system's *Uniform colours* fix one uniform per kind of staff on the new visitor figure (#154): orange for instructors, red for workers, white with a red cross for medics. Part of the 3D detail pass #151.

## What Changes

- **Staff figures on the visitor figure.** Six staff characters built from the #154 figure and rig, in the same format (shared material, colour regions, baked clips): instructor, worker and medic, each male and female. Instructors use the skier and snowboarder gear; workers carry no gear; medics carry red skis.
- **Fixed uniforms with modelled marks** (look-and-feel §8.8 *Staff marks*): instructor `instructor-orange` two-piece with `snow` waist stripe and back panel, white helmet and goggles, black mittens, white skis or board; worker `signal-red` one-piece with `galvanised` reflective bands on chest, upper arms and shins, `rubber` tool belt and pouch, black collar and beanie, sunglasses, `concrete` boots; medic `snow` two-piece without the shoulder yoke, `signal-red` cross on the back, red helmet with goggles, red mittens and skis.
- **Only skin, hair and height vary**, picked from the visitor generator's 6 skin tones, 6 hair colours and 0.94–1.06 height from the staff member's id, so the same person always looks the same.
- **Budgets and levels of detail as visitors**: 3,000 / 900 / 250 triangles and a card; LOD0 and LOD1 keep the marks, LOD2 and the card keep the suit colour (and the medic's red helmet).
- **In the game:** the ski garden and lesson groups draw instructors with the new figure (the old `build_instructors.py` meshes are retired); mechanics riding, working and parked are drawn with the red worker figure, replacing `MechanicFigure`'s primitives. The medic figure is ready and shown in the model gallery, but not placed in the world: `game-play-ski-patrol-rescue` (#54) does that.
- **Night:** staff never light up; the reflective bands stay silver (look-and-feel §6.1).
- Specs: new `staff-figures`; `ski-school-models` (Instructor uniform) and `mechanic-visuals` (Recognisable as a mechanic) modified.

## Assumptions & open questions

- **Assumption:** staff figures are extra characters in the #154 figure's character set and drawn through the same GPU-instanced visitor path (or its staff variant) with fixed uniform colours per instance; the marks are vertices of fixed palette swatches, so no material or texture is added.
- **Assumption:** skin, hair and height come from a hash of the staff member's id, so no save format change is needed.
- **Assumption:** mechanics use clips the figure already has: *resting sitting* on the snowmobile and *resting standing* while working at the top station. Dedicated working and kneeling clips are later work (kneeling comes with #54).
- **Assumption:** instructors keep the existing four variants (male and female, skis and board) and their mixing order in the garden.
- **Assumption:** the instructor's back panel is plain white; printing the school's name on it is left for later.
- **Open:** `game-play-ski-patrol-rescue` (#54) still specifies a patroller in a "red jacket with a white cross". That change should be updated to use this white medic figure with the red cross; whichever lands second reconciles its requirement "Recognisable as ski patrol".
- **Open:** `ski-school-models` "Triangle budgets and levels of detail" still names 1,500 triangles for an instructor next to the garden and school budgets that #162 (`game-art-detail-ski-school`) changes. This change moves the instructor's budget to `staff-figures` and leaves that requirement to #162, which should drop or update its instructor clause so the two deltas don't clash on archive.
- **Open:** the pilot measured three staff figures up to 7 % over 3,000 / 900; trim them (drop pocket boxes, one torso ring) before asking to raise the budget.
- **Dependency:** #154 (`game-art-detail-visitors`) must land first: the staff figures reuse its kit, rig and recipe.

## Capabilities

### New Capabilities

- `staff-figures`: the instructor, worker and medic figures on the shared visitor figure, their fixed uniforms and marks, per-person skin, hair and height, budgets and levels of detail, readability against visitors, and the night rule.

### Modified Capabilities

- `ski-school-models`: Instructor uniform becomes the `staff-figures` instructor (orange two-piece, white stripe and back panel, white helmet, both sexes with skis or board).
- `mechanic-visuals`: Recognisable as a mechanic becomes the red worker suit of `staff-figures`, replacing the orange jacket.

## Impact

- Art: new `art/blender/characters/staff/build_staff.py` (and report/render scripts) reusing `art/blender/characters/visitors/visitor_kit.py`; FBX or mesh exports next to the visitor ones; `art/blender/services/ski-school/build_instructors.py` and its exports retired; palette swatches `instructor-orange`, `signal-red`, `galvanised`, `rubber`, `concrete`, `snow` from `art/blender/mogul_blender.py`.
- Code: `Presentation/Visitors` (character set and renderer gain staff characters with fixed looks), `Presentation/Buildings/Services/SkiSchool/SkiInstructorPresenter.cs` and `SkiSchoolPrefabSet.cs`, `Editor/Buildings/SkiSchoolPrefabBuilder.cs`, `Presentation/Maintenance/MechanicFigure.cs` and `MechanicPresenter.cs`, the model gallery.
- Tests: budget and LOD tests for staff figures, instructor and mechanic presenter tests, the visitor drawing-budget test with staff included.
- No simulation, balance or save format changes.
