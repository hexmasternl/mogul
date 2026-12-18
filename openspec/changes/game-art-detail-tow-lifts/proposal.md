# Proposal

> GitHub issue: [#163 3D detail: tow lifts (Button lift, T-bar)](https://github.com/hexmasternl/mogul/issues/163)

## Why

The Button lift and the T-bar are the start lifts of every new game and the first lift of the tutorial, built on the nursery slope next to the village where the player zooms in most. Their models are still the prototype kit: flat palette boxes, no bevels, no baked shading, a station of about 1,000 triangles and a pole of about 400. The look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) asks for honest Alpine lift engineering (§7.2), and its parent issue #151 converts the catalogue to that level. The tow lifts are the first lift type converted, so the station parts they introduce become the shared lift-station kit the chair lifts (#164) reuse.

## What Changes

- **A shared lift-station kit** `art/blender/lifts/lift_station_kit.py` on top of the foundation's `detail_kit.py`: concrete base with plinth and steps, operator hut (timber walls with recessed windows, door, lamp over the door, pitched roof with fascia and snow lip), loading or exit ramp with railings, maze barriers (posts with rails), a lift sign with a number board, a small number plate, bevelled steel frame members with panel seams. Chair lifts (#164) use it unchanged.
- **Stations** (base and top, both types) rebuilt with that kit: bullwheel frame on a concrete block, the bullwheel visible with a bevelled rim and spokes, motor and gearbox kept, the operator hut, a timber start ramp with railings at the base loading area, an exit ramp at the top, maze barriers at the base entrance, the lift sign, and a coiled-rope tension weight on the top station. Frames keep their type colour (Button `lift-yellow`, T-bar `lift-orange`).
- **Poles**: tubular steel mast on a concrete foundation with a bolted flange, a ladder-rungs strip from the detail atlas, a crossarm with two sheave trains (outer wheels modelled), a number plate. The 1 m mast unit keeps its runtime scaling; the merged pole mesh rescales the mast's detail UV by the pole height so rungs keep a real spacing at every height.
- **Carriers**: spring box on a cable clamp, telescopic rod (Button) or retracting cord (T-bar), disc or T-bar with a dark rubber edge; empty and ridden poses unchanged.
- **Cable look**: the shared `Mogul/Cable` ribbon gets round shading (a lit and a shaded side across its width), a darker core line and the galvanised colour; it stays one draw call per lift with its minimum on-screen width far away. Every lift type uses this shader, so all lines inherit the new look.
- **Lift and pole numbers** from digit cells in the shared sign atlas, written once into the sign's and the merged pole mesh's UVs when the lift is built; no per-instance material.
- **Snow**: the hut roofs and station frame tops on the shared snow-collecting roof material as today; Heavy adds a `_SnowCap` object with the drooping uneven lip, snow rolls on ramp railings and barrier rails and icicles under the hut eaves, switched by snow level like the buildings.
- **Finish** through the foundation: palette UV, `Detail` UV in metres, baked AO with weathering, only shared materials.
- **Budgets** (§5): LOD0 station (with bullwheel) 8,000, pole 900, carrier 200; LOD1 within 30 %, with poles and carriers keeping their silhouette; a 1,500 m T-bar within 95,000 triangles at full detail (was 60,000).
- **Night**: lift stations stay dark (`building-night-lights`); the hut windows and lamp are modelled but never lit.
- **Review and measurement**: the foundation's review set for both types, the tow lift build thumbnails re-rendered, the sandbox lines re-measured.
- Line rules, pole placement, station footprints, capacity, queues, riding and catalogue data do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `tow-lift-models`: stations gain the look-and-feel must-haves (concrete base, hut detail, ramps with railings, maze barriers, lift sign with the lift's number, tension weight), poles gain the flange, ladder rungs with a fixed spacing and a number plate, carriers gain the rubber edge, the cable reads as a round rope, budgets rise, snow gains the Heavy decoration, stations stay dark at night, and the style requirement takes in the shared detail materials.

`build-thumbnails` needs no requirement change: its pictures are rendered from the models by the existing editor command.

## Impact

- **Art scripts**: new `art/blender/lifts/lift_station_kit.py`; `art/blender/lifts/tow/tow_kit.py` and `build_tow.py` move onto `detail_kit` and the station kit; budget table and review renders follow the foundation's review set.
- **Game assets**: the 22 FBX files in `game/Assets/Mogul/Content/Models/Lifts/Tow/` (re-exported with the same names), the tow prefabs and `TowLiftPrefabSet`, the two tow lift build thumbnails, digit and lift-pictogram cells in the sign atlas if no earlier change added them.
- **Code**: `Editor/Lifts/TowLiftPrefabBuilder.cs` (detail materials, snow cap child), `Presentation/Lifts/Tow/TowLiftView.cs` (mast detail-UV rescale, pole number UVs at merge, sign number, snow cap switching), the `Mogul/Cable` shader.
- **Tests**: tow lift model tests (budgets, parts, materials, snow, rung spacing, numbers), the line budget test, tow lift line, build tool and first-lift tutorial tests re-run.
- **Dependencies**: requires `game-art-detail-foundation` (#152). The station kit is reused by `game-art-detail-chair-lifts` (#164); the cable look is inherited by #164–#167.
- **Performance**: more triangles near the camera; frame budgets do not change; if at risk the LOD0 switch distance moves closer first.
- Outside MVP scope (§15) as an art pass, but it touches the MVP's first lift; the first-lift tutorial must keep working.

## Assumptions & open questions

- **Assumption:** the shared kit, detail atlas, detail material, AO bake and review set come from `game-art-detail-foundation`; this change only uses them.
- **Assumption:** station-level parts go into `lift_station_kit.py` rather than `detail_kit.py`, because they are lift-specific; #164 reuses them as they are.
- **Assumption:** the number on the lift sign is the lift's number in the order lifts were built in the resort (1, 2, 3 …), shown with two digit cells; pole plates show the pole's index from the base station.
- **Assumption:** the ladder rungs are a detail-atlas strip (a new `ladder` cell in a free atlas cell, 30 cm rung spacing) rather than geometry, because the mast is scaled at runtime; the merge rescales its detail UV so the spacing is real at every height.
- **Assumption:** the `concrete` detail kind reserved by the foundation is added here if no earlier change has added it.
- **Assumption:** the cable stays a camera-facing ribbon with round shading instead of the 8 / 4-sided tube of look-and-feel §7.2: thousands of metres of tube would cost triangles and would break up far away, and the ribbon already keeps a minimum on-screen width; the sag already exists in the cable path.
- **Assumption:** maze barriers are a short fixed entrance maze inside the base station's existing footprint and do not change the queue area, pathing or placement.
- **Assumption:** lift stations stay dark at night (`building-night-lights`), so the hut lamp and windows carry seed 0 and are never lit.
- **Assumption:** Heavy snow banks are left out on lift stations (small huts on levelled pads; banks would cover the ramps); roof lip, rolls and icicles carry the Heavy look.
- **Open:** should lift stations show a lit hut window and lamp during evening opening hours (a later night-skiing feature)?
- **Open:** should the maze barriers later follow the `lift-queues` lanes (4 lanes of 10 places) once queue places are drawn?
- **Open:** does a shaded ribbon read as round enough at 40 m, or does the closest LOD need a real tube?
- **Open:** should lifts get a player-visible number (in the details panel and the piste map) that the sign then shows?
