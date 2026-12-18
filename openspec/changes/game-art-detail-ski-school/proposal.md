# Proposal

> GitHub issue: [#162 3D detail: ski school and ski garden](https://github.com/hexmasternl/mogul/issues/162)

## Why

The ski school and the ski garden are among the first services in a new resort, and they stand next to the village and the beginner slopes, so players see them up close a lot. They are still prototype models: flat palette colours, painted-on detail, no bevels and no baked shading. Some of the garden's ski-through boards have painted faces (Bear, Sun, Snowman, Star), which the approved look-and-feel standard (`docs/look-and-feel.md` §2, §7.10) rules out. Parent issue #151 brings the catalogue to the approved level. This change does it for the school building and the garden, with the shared foundation of #152 (`game-art-detail-foundation`) and following the apartment conversion (#153, `game-art-detail-apartments`).

## What Changes

- **Ski school building rebuilt at the look-and-feel level** by `build_school.py` with the shared detail kit. It keeps the 16 × 10 m footprint, the two storeys and the layout, and gets:
  - a grey roughcast plinth with a drip board, a mid-grey roughcast ground floor, and a timber plank upper floor with corner boards and vertical-board gables;
  - recessed windows (frame, mullion, sill, trim) with the orange shutters kept as the accent, and a panelled entrance door with step, lantern and mat;
  - a large "SKI SCHOOL" board with orange lettering and trim;
  - a sheltered meeting point with a braced canopy, benches, ski and board racks with gear, and the instructors' notice board;
  - a full roof (shingles, soffit, fascia, ridge cap, rafter ends, gutters, downpipes) and a chimney;
  - at least three more props from the shared kit (look-and-feel §7.10, §8.6, §8.7).
- **Ski garden rebuilt at the look-and-feel level** by `build_garden.py`. It keeps the 20 × 40 m netted area, the bottom entrance and the 30 m conveyor, and gets:
  - orange netting with visible sag and a top rope on bevelled timber posts;
  - a magic carpet with side walls, open hoops along the belt and a solid canopy over the loading end;
  - slalom gates, two arches and a plastic tunnel;
  - painted plywood boards **without faces**: Bear becomes a plain arch board, and Sun, Snowman and Star lose their eyes, noses and mouths.
- **Heavy snow geometry** (§8.5) on the school: a roof and canopy cap with a drooping lip, snow rolls on rails and sills, icicles, and banks with a gap at the entrance. In the garden: snow on the canopy, the hoop ridge, the board and figure tops, and the conveyor skirts. The belt stays clear. Snow level thresholds don't change.
- **Finish** per the foundation: palette UV, `Detail` UV in metres, baked AO with weathering, and only the shared materials.
- **New budgets** (§5): LOD0 14,000 (school) and 20,000 (garden) including Heavy snow. LOD1 within 30 %. The school's impostor and the garden's distant level are re-baked or rebuilt. The instructor budget clause moves to the `staff-figures` capability of `game-art-detail-staff-uniforms` (#155).
- **Night**: the ski school stays dark (`building-night-lights`). Its windows are recessed glass that never lights, and its lantern is modelled but unlit.
- **Unity**: the prefab builder groups the new garden figures so each stands on its own terrain height like the boards. Both prefabs use the shared detail materials. The build thumbnail is re-rendered.
- Footprints, placement, lessons, catalogue data, prices and the instructors do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `ski-school-models`:
  - the building, garden-parts, garden-on-the-terrain, style, budget and snow requirements take in the look-and-feel detail;
  - a new requirement keeps faces off the garden figures;
  - a new requirement keeps props and decoration out of the footprints;
  - the budget requirement points instructors to `staff-figures`.
  - The "Instructor uniform" requirement is left to `game-art-detail-staff-uniforms`.

`build-thumbnails` and `building-night-lights` need no requirement change. Only the thumbnail picture is re-rendered, and the ski school already shows no lit window.

## Impact

- **Art scripts**: `art/blender/services/ski-school/build_school.py`, `build_garden.py`, `ski_kit.py` (moves onto `art/blender/detail_kit.py`) and `report_lods.py`.
- **Game assets**: `game/Assets/Mogul/Content/Models/Services/SkiSchool/SkiSchool.fbx` and `SkiGarden.fbx`, their prefabs, `SkiSchoolImpostors.png`, and `Content/UI/Thumbnails/service.ski-school.png`.
- **Code**: `Editor/Buildings/SkiSchoolPrefabBuilder.cs` (garden figures group, detail materials), `Presentation/Buildings/Services/SkiSchool/SkiGardenView.cs` (stand the figures on the terrain, lay the canopy over it with the conveyor) and `SkiSchoolView.cs` (hide banks on raised sides).
- **Tests**: `SkiSchoolPrefabTests`, `SkiSchoolPaletteTests` (materials now include the shared detail materials), `SkiSchoolPresentationTests`, `SkiSchoolBuildModeTests` and `SkiSchoolSaveEndToEndTests`.
- **Dependencies**: requires `game-art-detail-foundation` (#152). It follows `game-art-detail-apartments` (#153) for the building parts. The instructor figures are in `game-art-detail-staff-uniforms` (#155). Interior and entrance lights are in `game-art-detail-night-look` (#156).
- **Performance**: more triangles at LOD0 near the camera. A resort has few ski schools, so the frame budgets are not at risk. The report records the numbers.

## Assumptions & open questions

- **Assumption:** the school stays two storeys on its 16 × 10 m footprint, as the spec and today's model have it. §7.10's "timber cabin" describes the look (timber, alpine roof), not a smaller building.
- **Assumption:** the orange accents (`instructor-orange`) are the shutters, the sign lettering and trim, and the meeting-point canopy fascia.
- **Assumption:** the magic carpet gets open galvanised hoops with a ridge rail along the whole belt and a solid canopy only over the loading end (about 4 m). Glazing is opaque in this game (§4.6), so a fully covered gallery would hide the riders.
- **Assumption:** the garden gets at least 6 slalom poles (red and blue), 2 arches and 1 plastic tunnel. They stand in the skiing area away from the conveyor and the entrance. They are decoration and do not change lesson paths or placement.
- **Assumption:** Bear becomes a plain arch-topped board. Snowman keeps its hat, scarf and buttons without eyes, nose or mouth, and Sun and Star lose their eyes and mouth. The board object names stay `SkiGarden_Board_<Shape>`, with `Arch` replacing `Bear`.
- **Assumption:** the "SKI SCHOOL" lettering stays as modelled block letters on a bevelled board. It can move to a sign atlas if the foundation provides one.
- **Assumption:** the school's lantern is modelled and unlit, with window seed 0. Ski schools show no light at night (`building-night-lights`).
- **Assumption:** banks against the school only appear on sides where the floor is no more than 0.5 m above the terrain, as for apartments.
- **Open:** should the ski school get an entrance light at night after all? Look-and-feel §6.1 mentions "the lantern by every entrance", but `building-night-lights` keeps ski schools dark. That decision belongs to `game-art-detail-night-look` (#156).
- **Open:** do the slalom poles and figures look as if they block the lesson paths in play? If they do, they move closer to the netting.
