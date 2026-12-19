# Design

## Context

- **Today's scripts.** Two scripts in `art/blender/services/ski-school/` generate the models, built on `ski_kit.py` (boxes, prisms, lofts, finish, export):
  - `build_school.py`: `SkiSchool` with `_LOD0`, `_LOD1`, `_SnowCap_LOD0` and `_SnowCap_LOD1`. It is two storeys (plaster 0.6–3.2 m, timber 3.2–5.8 m) with walls of 13.6 × 6 m on a 16 × 10 m footprint, orange shutters, modelled "SKI SCHOOL" letters, a covered meeting point and racks. It has 3,680 / 940 triangles, plus a 12-triangle impostor baked in Unity per snow level.
  - `build_garden.py`: `SkiGarden` with `_Netting_LOD0/1`, `_Conveyor_LOD0/1` (in 2 m sections), `_Board_<Shape>_LOD0/1` (each board's pivot at its foot centre) and `_LOD2`. It has 3,172 / 850 / 66 triangles.
- **Snow.** Board tops, skirt tops and the school roof use the shared roof slot `MogulBuildingRoof`, so they show the building snow level. The belt never shows snow.
- **Unity.**
  - `SkiSchoolPrefabBuilder` groups the garden children into Netting, Conveyor, Boards and Distant by name prefix. Any other name lands in Distant.
  - `SkiGardenView` lays the netting and conveyor vertices over the terrain and stands each board on its own sampled height.
  - `SkiSchoolView` switches the snow levels and the impostor.
- **Standard.** `docs/look-and-feel.md`: §7.10 what to show, §8 the recipe, §5 budgets of 14,000 and 20,000, §8.9 lessons, §8.10 the review set. `game-art-detail-foundation` (#152) delivers `detail_kit.py`, the finish step, the AO bake, the detail materials and the review renderer. `game-art-detail-apartments` (#153) is the first building on it.
- **Night.** `building-night-lights` keeps ski schools without any lit window.
- **Instructors.** The instructor figures are converted by `game-art-detail-staff-uniforms` (#155). Its `staff-figures` capability holds their budget.

## Goals / Non-Goals

**Goals:**
- The school and the garden at the §7.10 level within the §5 budgets.
- No faces anywhere in the garden.
- Keep everything the game relies on: object names and pivots, footprints, the conveyor line, board holes, snow level switching, impostor, thumbnail.

**Non-Goals:**
- No changes to the kit, the detail atlas, the shader or the AO bake (foundation).
- No instructor changes (#155).
- No lights (#156). The ski school stays dark.
- No placement, lesson, catalogue or price changes.

## Decisions

1. **Keep the scripts and the layout. Move the parts onto `detail_kit`.**
   - `ski_kit.py` shrinks to ski-school-specific helpers: lettering, the rack with mixed skis and boards, the netting run and the conveyor section.
   - Walls, windows, door, lantern, roof parts, snow and props come from `detail_kit`.
   - Object names stay, so the prefab builder and the views keep working.
   - *Alternative:* a new script — rejected, because the layout and the reports already exist.
2. **School = the apartment parts at the school's size.** The parts follow §8.6:
   - a grey roughcast plinth (0.6 m) with a drip board;
   - a mid-grey roughcast ground floor (white plaster vanishes against snow, §8.9);
   - a `planks_h` upper floor with corner boards and `timber-light` vertical-board gables;
   - windows with the glass 11 cm behind the face;
   - `instructor-orange` louvre shutters instead of `motor-green`;
   - a panelled door with a glazed light;
   - a roof with shingles, soffit, fascia, ridge cap, rafter ends, steel gutters and downpipes, and a chimney.

   The meeting point is a canopy on four 18 cm posts with knee braces and an orange fascia. Under it stand two benches, two racks (skis, boards and poles in mixed equipment colours) and the instructors' board (1.2 × 0.9 m on two legs under a small board roof, with lesson cards as palette patches). Extra props include a sledge, a firewood stack and wheelie bins.
3. **Sign.** The existing block letters stay, in `instructor-orange` on a bevelled `timber-dark` board with a 4 cm orange frame. The board sits above the meeting point so it reads at 150 m.
4. **Netting with sag.** Each net panel between two posts is split into 4 segments along its length. Its top edge drops in a parabola by 10 cm at mid-span and the bottom edge by 4 cm. A `rubber` top rope (tube, r 1.2 cm) follows the top edge. Posts get a 2 cm bevel and a cap. LOD1 keeps one sagging segment pair per span. `SkiGardenView` already lays the vertices over the terrain, and the sag is added to the height above ground, so it survives the draping.
5. **Magic carpet.**
   - 0.5 m `galvanised` side walls with a capping rail on both sides of the belt (outside the 1.0 m belt).
   - Arched hoops every 2 m with a ridge rail along the whole 30 m.
   - A solid `lift-yellow` canopy roof only over the loading end (4 m), so riders stay visible from the game camera (glazing is opaque, §4.6).
   - Everything is part of `SkiGarden_Conveyor_LODn`, cut at the same 2 m sections, so the view lays it over the terrain with the belt. Canopy and ridge tops use the roof slot for snow.
   - LOD1: walls as flat strips, hoops every 4 m without the ridge rail, the canopy as one slab.
6. **Figures and gates are a new group.** New objects `SkiGarden_Figure_<Name>_LOD0/_LOD1`, each with its pivot at its foot centre like the boards:
   - `Gate1`..`Gate6`: a pole pair, red or blue, with a flag panel;
   - `Arch1`, `Arch2`: plywood arches;
   - `Tunnel`: a half-tube of 1.2 m radius and 3 m length.

   The prefab builder adds a `Figures` group next to `Boards`, and `SkiGardenView` stands each figure on its own sampled height, as it does for the boards. Figures sit in the skiing area away from the conveyor and at least 3 m from the entrance.
7. **No faces.** The Bear board is replaced by `Arch` (an arch-topped board with a painted border). The eye, nose and mouth parts of Sun, Snowman and Star are removed. Snowman keeps a hat, a scarf band and buttons. A model test checks that no board or figure has small `rubber` patches in its upper third. *Alternative:* keep the board shapes and only drop the dots. That is done too, but Bear without a face still reads as a character, so it goes.
8. **Snow.**
   - **School:** the Heavy cap covers the roof and the meeting-point canopy with the §8.5 lip, plus rolls on rails, sills, the sign board and bench backs, icicles under both eaves, and banks with a gap in front of the entrance. All of this goes into `SkiSchool_SnowCap_LODn`. As for apartments, the view hides a side's bank when the floor stands more than 0.5 m above the terrain, decided once at placement.
   - **Garden:** the Heavy snow is rolls on board and figure tops, the hoop ridge and the canopy. It is part of the snow-capable roof slot or a small cap per object, laid over the terrain with its parent. The belt stays clear.
9. **Budget trimming order** (§8.9): drop bevels on trim below 5 cm, reduce the wall grid on hidden faces, reduce icicle density, then the number of netting segments, before removing a must-have. The expected LOD0 is about 11,000–13,000 for the school and 12,000–16,000 for the garden (the netting perimeter is long).
10. **Night.** Window glass keeps the ski school's existing "never lit" treatment. The lantern glass gets seed 0. No light pool. Previews and thumbnail stay dark.
11. **Instructor budget clause.** The budget requirement's instructor clause becomes a pointer to `staff-figures`, so this delta and `game-art-detail-staff-uniforms` do not contradict each other when archived.

## Risks / Trade-offs

- **The draping skews the hoops or the canopy on uneven ground.** The canopy and hoops are cut at the conveyor's 2 m sections and draped the same way as the belt. They are checked on the 25 % slope test.
- **Figures overlap a placed tree or the lesson path visually.** The figures are decoration only. This is an open question if it looks wrong in play.
- **Removing Bear changes the look players know.** Accepted. The standard forbids faces.
- **The foundation is not ready.** The tasks begin with that check.

## Migration Plan

The FBX files are regenerated over the existing ones with the same root and part names. The board `Bear` is renamed to `Arch`. Prefabs are rebuilt by the editor command. Saves store no model data, so nothing migrates. Rollback is reverting the FBX, prefab, impostor and thumbnail assets.

## Open Questions

- Should the ski school get an entrance light at night (look-and-feel §6.1 vs `building-night-lights`)? That decision belongs to `game-art-detail-night-look`.
- Do the slalom gates and figures read as blocking the lesson paths? If they do, they move towards the netting.
