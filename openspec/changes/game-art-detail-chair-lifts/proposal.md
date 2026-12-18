# Proposal

> GitHub issue: [#164 3D detail: fixed-grip chair lifts (Double, Triple, Quad) at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/164)

## Why

The fixed-grip chair lifts (Double, Triple, Quad) are the first big lifts a player builds, and a chair lift line is the one structure seen whole from across the mountain. Their models are still prototypes: plain palette boxes and prisms with no bevels, no surface texture and no baked shading (stations about 1,300 triangles, a 20 m tower 840, a chair 180–228). The look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) asks for "modern Alpine lift engineering" with honest structure (§7.2), and its parent issue #151 converts the whole catalogue to that level. This change does it for the fixed-grip chair lifts, on top of the shared foundation (#152) and the station parts the tow lifts introduce (#163).

## What Changes

- **Stations rebuilt at the look-and-feel level** (§7.2) for all three types, base (drive) and top (return): a concrete base with a visible plinth and steps, the steel portal and canopy with bevelled edges and panel seams, the horizontal bullwheel with rim, spokes and hub visible under the canopy, the machine house with motor and gearbox (base) and the counterweight tower with its weight and guide (top), loading area with the marked load line, ramp edges and the unloading ramp with railings, maze barriers with posts at the entrance, the lift sign with the lift's number, and the operator hut with windows, a door and an (unlit) lamp above it. The concrete base, operator hut, ramps with railings, maze barriers, lift sign and bevelled frame members come from the shared `art/blender/lifts/lift_station_kit.py` of `game-art-detail-tow-lifts`, used at chair-lift size.
- **Towers**: a tapered tubular mast on a concrete foundation with a base flange, a ladder (rails and rungs, same spacing at every height 6–20 m) as its own part on the mast face, a work platform with a railing under the crossarm, and sheave trains with individual wheels (outer wheels as cylinders, inner wheels may be a texture) on both the support and compression heads.
- **Chairs** per type: a grip clamped on the cable, the hanger arm, seat slats (Double) or a padded seat per place (Triple, Quad), backrest, armrests and the restraint bar with footrest, in the bar-up and bar-down poses.
- **Reusable lift parts**: the tower parts (foundation, tapered mast segment, ladder, work platform, sheave train) and carrier parts (grip, hanger, bar with footrest) are written as size-parameterised functions in a new shared `art/blender/lifts/lift_line_kit.py`, so the detachable chair lifts (#165) and gondolas (#166) can reuse them.
- **Heavy snow** on the canopy, machine house, counterweight and hut roofs (drooping uneven lip) and snow rolls on station railings (§8.5); towers and chairs carry no modelled snow.
- **Finish** through the foundation pipeline: palette UV, `Detail` UV in metres, baked AO with weathering, shared detail materials only.
- **New budgets** (§5): station 12,000, 20 m tower 1,400, chair 450 / 520 / 600 (Double / Triple / Quad) at LOD0, LOD1 within 30 %; the 2,000 m Quad line at full detail re-measured against a new cap of 180,000 triangles. The frame and chair-rendering budgets of the game do not change.
- **LOD1** keeps station shells, towers as mast plus crossarm and chairs as seat plus hanger, so the line keeps its silhouette at normal play distance.
- **Review set** (§8.10) for every type, including the game camera at 40 / 150 / 350 m and a night render with the stations dark; build thumbnails re-rendered.
- Real scale, sizes, sitting points, seat height, cable heights, tower heights, head types, catalogue figures, line layout and the build flow do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `chair-lift-models`: the drive and return station requirements take in the look-and-feel station parts, the tower requirement takes in the tapered mast, ladder, work platform and individual sheave wheels, the chair requirement takes in the grip, hanger, slats or padded seats, armrests and footrest, the budgets rise, the style requirement takes in the shared detail materials and Heavy snow geometry, and new requirements cover the line silhouette at LOD1 and stations staying dark at night.

## Impact

- **Art scripts**: `art/blender/lifts/chair/chair_kit.py` and `build_chair.py` move onto the foundation's `art/blender/detail_kit.py` and the `lift_station_kit.py` of `game-art-detail-tow-lifts`; the tower and carrier parts move into a new `art/blender/lifts/lift_line_kit.py`; the report and review renders follow the foundation's review set.
- **Game assets**: the chair-lift FBX files in `game/Assets/Mogul/Content/Models/Lifts/Chair/` (same part names: `BaseStation`, `TopStation`, `Bullwheel`, `TowerHead_Support`, `TowerHead_Compression`, `Chair_BarUp`, `Chair_BarDown`, `Tower_Foundation`, `Tower_MastSegment`, plus a new `Tower_Ladder`), their prefabs and `ChairLiftModelInfo`, and the chair-lift build thumbnails.
- **Code**: `ChairLiftView` tower assembly (X/Y scale per mast segment for the taper, the ladder part), `ChairLiftPrefabBuilder` (new part, detail material), `ChairDrawer` (detail material for instanced chairs).
- **Tests**: chair-lift model tests (budgets, materials, real-scale checks, snow), the chair-lift sandbox profile re-run for the 2,000 m Quad.
- **Dependencies**: requires `game-art-detail-foundation` (#152) and the shared station parts of `game-art-detail-tow-lifts` (#163). Provides tower and carrier parts to #165 and #166.
- Outside MVP scope (§15) as an art pass; part of the look-and-feel programme (#151). No simulation, save, balance or UI changes.

## Assumptions & open questions

- **Assumption:** the shared kit, detail atlas, Unity detail material, AO bake and review set are delivered by `game-art-detail-foundation`; this change only uses them.
- **Assumption:** the concrete base with plinth and steps, the operator hut, the maze barriers and the lift sign are specified and built by `game-art-detail-tow-lifts`; this change places them at chair-lift size and does not re-specify them. They live in its `art/blender/lifts/lift_station_kit.py`; if that change renames the module, its name wins.
- **Assumption:** the mast tapers by making each 1 m segment a slight cone and scaling the stacked segments in X/Y only (segment *k* by *t^k*), so segments still stack seamlessly and keep their height; the ladder becomes a separate, unscaled part placed on the mast face, so the rung spacing stays the same at every height.
- **Assumption:** Double chairs get timber seat slats (the classic older lift); Triple and Quad get a padded seat per place.
- **Assumption:** chair budgets within the §5 range of 450–600 follow today's ratio: 450 Double, 520 Triple, 600 Quad.
- **Assumption:** the 2,000 m Quad line cap doubles from 90,000 to 180,000, in line with the doubled station and chair budgets (today's line measures 50,092; the estimate after this change is about 150,000 with 171 chairs).
- **Assumption:** towers and chairs carry no modelled snow; only station roofs and railings get Heavy snow geometry.
- **Assumption:** the lamp above the operator hut door is modelled but never lit: lift stations stay dark at night (§6.1), and `game-art-detail-night-look` lists lift-station lights as a non-goal.
- **Open:** should lift stations get lights once night skiing is added?
- **Open:** should each tower get a number plate (it needs per-tower sign data in the merged tower mesh)?
- **Open:** if the 2,000 m Quad sandbox shows a frame-time regression, the chair LOD1 switch (150 m today) moves closer first; is that acceptable for how chairs read at normal play distance?
