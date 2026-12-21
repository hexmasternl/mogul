# Proposal

> GitHub issue: [#167 3D detail: cable cars (Cable car 80, 100, 150) at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/167)

## Why

The cable car is the resort's heaviest lift: big stations at the valley and on the summit, lattice towers up to 60 m and two large cabins that the player follows across the whole span. Its models are still the prototype kit: flat palette geometry with no bevels, no surface texture and no baked shading (a station about 2,400 triangles including the bullwheel, a 60 m tower about 2,200, a cabin with doors 860–1,180). The approved look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) asks for heavy concrete and steel stations with a cantilevered docking platform, a large window front and the rope anchoring visible as massive drums; lattice towers with a rope saddle and a service ladder; and large rounded cabins with a dark window band, a roof platform with a railing, the hanger and the carriage wheels on the track ropes (§7.2). This change does that for all three cable cars, as one sub-issue of the look-and-feel programme (#151), on top of the shared foundation (#152) and the shared lift-station parts of the tow lifts (#163).

## What Changes

- **Stations** (base and top, Cable car 80, 100, 150) rebuilt with the foundation's detail kit as heavy concrete and steel buildings: concrete base with visible plinth and steps, bevelled steel frame and cladding with panel seams, a **cantilevered platform** on the line side where the cabin docks, a **large window front** with recessed glazing and mullions, the glazed operator / control cabin with windows, a door and an unlit lamp, maze barriers with posts at the base entrance, the lift sign with the lift's number and the station name board. The concrete base, operator hut parts, maze barriers and lift sign are the shared lift-station parts of `game-art-detail-tow-lifts`, placed at cable-car size.
  - **Base**: boarding hall, both platforms, the drive room with the haul-rope bullwheel, the counterweight shaft with its counterweights and deflection sheaves visible.
  - **Top**: the track-rope **anchorage drums** (ropes wrapped round concrete bollard drums) visible in an open bay, the viewing terrace with railings and the exit. The generated rock plinth gets a concrete / rubble-stone surface in metres with baked-style foot weathering.
- **Towers**: lattice steel from angle-profile legs and braces with gusset plates, concrete feet with bolted base plates, a curved **rope saddle** per track rope, haul-rope rollers, a **service ladder** up the shaft and a head work platform with railings. Still one design for 15–60 m in 5 m steps, stacked from unscaled sections.
- **Cabins** per size: a large rounded box with bevelled corners, a **dark window band** (tinted glass in a framed band), an **external roof platform with a railing**, the **hanger** to the **carriage** with its **wheels on the two track ropes**, doors on both long sides in the open and closed poses; riders still visible.
- **Heavy snow** on station roofs (drooping uneven lip), snow rolls on station railings and the viewing terrace, icicles under station eaves (§8.5); no modelled snow on towers and cabins.
- **Finish** through the foundation pipeline (palette UV, `Detail` UV in metres, baked AO with weathering) and only shared materials.
- **Budgets** (§5): station 24,000 (incl. bullwheel), 60 m tower 4,500, cabin with doors 3,500 at LOD0, LOD1 within 30 %; a 3,500 m cable car with 3 towers, both cabins and all ropes within a new cap of 80,000 triangles (was 45,000), re-measured.
- **LOD1** keeps station shells, the lattice shaft and head and the cabin shape with its window band, so the line keeps its silhouette.
- **Night**: stations, towers and cabins stay dark (§6.1); previews and thumbnails stay unlit.
- **Review set** (§8.10) and triangle report from `build_cablecar.py`; cable car build thumbnails re-rendered.
- Real scale, cabin floor areas, standing points, the 12 m track gauge, tower heights, footprints, line points, saddle heights, catalogue figures, line solver, build flow and simulation do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `cable-car-models`: the base and top station requirements take in the look-and-feel station parts (cantilevered platform, window front, counterweights, anchorage drums, shared lift-station parts, plinth surface); towers take in angle-profile lattice, saddles, rollers, ladder and head platform; cabins take in the window band, roof platform, hanger and carriage wheels; budgets and the line cap rise; the style requirement takes in the shared detail materials and Heavy snow geometry; new requirements cover the line silhouette at LOD1 and the cable car staying dark at night.

## Impact

- **Art scripts**: `art/blender/lifts/cablecar/cablecar_kit.py` and `build_cablecar.py` move onto `art/blender/detail_kit.py` (foundation) and `art/blender/lifts/lift_station_kit.py` (tow lifts); the report and renders follow the foundation's review set.
- **Game assets**: the cable car FBX files in `game/Assets/Mogul/Content/Models/Lifts/CableCar/` (same names: `CableCar_<size>_BaseStation`, `_TopStation`, `_Cabin`, `_Doors_Closed`, `_Doors_Open`, `CableCar_Bullwheel`, `CableCar_Tower_Foot`, `_Section`, `_Head`), their prefabs and `CableCarModelInfo`, the three cable car build thumbnails.
- **Code**: `Editor/Lifts/CableCarPrefabBuilder.cs` (detail materials, snow cap child), `Presentation/Lifts/CableCar/CableCarView.cs` (plinth detail UV and AO colour, merged tower mesh keeps UV1 and AO colour, snow cap switching).
- **Tests**: `CableCarViewTests` (budgets, materials, parts, plinth), the cable car sandbox review re-measured for the 3,500 m line.
- **Dependencies**: requires `game-art-detail-foundation` (#152) and the shared station parts and cable look of `game-art-detail-tow-lifts` (#163). Night behaviour follows `game-art-detail-night-look` (#156).
- Outside MVP scope (§15) as an art pass; part of the look-and-feel programme (#151). No simulation, save, balance or UI changes.

## Assumptions & open questions

- **Assumption:** the shared kit, detail atlas, detail material, AO bake and review set come from `game-art-detail-foundation`; this change only uses them.
- **Assumption:** the concrete base with plinth and steps, the operator hut parts, the maze barriers and the lift sign are specified and built by `game-art-detail-tow-lifts`; this change places them at cable-car size and does not re-specify them. On the cable car the operator hut is the glazed control cabin built into the hall at the platform. If that change names its module differently, its name wins.
- **Assumption:** the station budget of 24,000 includes the bullwheel, as today's report counts it.
- **Assumption:** the 3,500 m line cap becomes 80,000 (2 × 24,000 + 3 × 4,500 + 2 × 3,500 = 68,500, plus the ribbon ropes of about 4,000 and the plinth); the measured figure is written into the spec if it lands lower.
- **Assumption:** the anchorage drums sit at the top station (where the track ropes are anchored today) and the counterweights at the base; both are made visible.
- **Assumption:** the cantilevered platform and all new parts stay inside today's footprints (base x −9..+9, y −22..+8; top x −8..+8, y −6..+18), line points and saddle heights, so the line solver, build tool and simulation are untouched.
- **Assumption:** cabin windows keep the shared tinted glass material so riders stay visible; the dark window band is that tint in a framed band.
- **Assumption:** the generated top-station plinth gets a `Detail` UV in metres, a rubble-stone / concrete detail kind and an AO colour with foot weathering at build time, on the foundation's detail material.
- **Assumption:** towers, cabins and the cabin roof platform carry no modelled snow.
- **Assumption:** stations and cabins stay dark at night (§6.1), including the lamp over the operator door; `game-art-detail-night-look` lists lift-station lights as a non-goal.
- **Assumption:** the ropes keep the shared `Mogul/Cable` ribbon; its round shading comes from `game-art-detail-tow-lifts`.
- **Open:** should cable car stations or cabins light up for evening runs once night skiing exists (belongs to #156)?
- **Open:** if the 3,500 m line frame-time check regresses, the tower LOD1 switch (500 m today) moves closer first; is that acceptable for a line that is meant to be seen whole?
