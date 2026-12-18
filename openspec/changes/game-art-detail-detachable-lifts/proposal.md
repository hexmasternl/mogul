# Proposal

> GitHub issue: [#165 3D detail: detachable chair lifts (Quad, Six, Eight) at the look-and-feel level](https://github.com/hexmasternl/mogul/issues/165)

## Why

Detachable chairlifts are the resort's flagship lifts, and a lift line is the one structure the player sees whole from far away. Today their terminals, towers and chairs are prototype models: flat palette faces, no bevels, no baked shading and a plain tinted hood. The look-and-feel standard (`docs/look-and-feel.md`, approved 2026-12-18) sets the level for every model, and its parent issue #151 converts the catalogue to it. This change does that for the three detachable types (Quad, Six, Eight), on top of the shared foundation (#152) and the fixed-grip chair lifts (#164), whose towers and station parts it reuses.

## What Changes

- **Terminals (base and top, per type)** rebuilt on the shared detail kit to look-and-feel §7.2: concrete base with plinth and steps; a large clad steel structure with bevelled edges and panel seams under **one curved roof** over the whole chair rail; the **deceleration and acceleration rail with its conveyor tyres visible underneath** the cladding skirt; the bullwheel housed but visible; a **glazed operator cabin** with a window onto the loading zone (base) or unloading ramp (top), a door and a light above it; a **garage door** in the back wall where chairs would be parked; the base keeps its machine room and load line, the top its tensioning carriage and unloading ramp. Railings, maze barriers and the lift sign with the lift's number are the shared station parts of `game-art-detail-chair-lifts`.
- **Towers**: the fixed-grip tower parts of `game-art-detail-chair-lifts` (tapered tubular mast on a concrete foundation, ladder, work platform under the crossarm, sheave trains with individual wheels) in a heavier detachable version: thicker mast, a crossarm at the detachable gauge, more wheels per train. Support and compression heads; every height 6–25 m keeps working.
- **Chairs, every type and pose**: detachable grip with running wheels, hanger, **upholstered seat and backrest cushions per place**, armrests at the ends, a **padded restraint bar** with footrest; the **bubble cover as smoked glass in a visible steel frame**, open and closed.
- **Heavy snow geometry**: a roof cap with a drooping lip that follows the curved terminal roof, the same on the cabin roof, snow rolls on railings and maze barriers, a few icicles under the cabin eaves. No banks: the loading and unloading zones stay clear.
- **Finish** per the foundation: palette UV, `Detail` UV in metres, baked AO with weathering, only the shared detail materials besides the cable and cover materials.
- **New triangle budgets** (§5): terminal 18,000 including its bullwheel and snow cap, 25 m tower 1,800, chair 600 / 700 / 800 open and 800 / 900 / 1,000 covered (Quad / Six / Eight); LOD1 within 30 %; a 3,000 m covered Eight within 260,000 at full detail.
- **Night**: lift stations stay dark (look-and-feel §6.1); the cabin glazing keeps its day look and the door light is modelled with seed 0 (never lit). Previews stay dark.
- **Review and measurement**: the foundation's review set per type and the detachable sandbox frame time measured before and after.
- Gauge, rail and cable meeting points, seat and loading heights, sitting points, part names, the cover submesh, poses, simulation, catalogue and build flow do not change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `detachable-lift-models`: the drive and return terminal requirements take in the clad curved-roof look, the visible rail underneath, the glazed cabin and the garage door; towers gain the detailed parts; chairs gain cushions, armrests and the padded bar; the weather cover becomes smoked glass in a frame; budgets rise; the style requirement takes in the shared detail materials and baked shading; new requirements cover Heavy snow on the terminals and dark stations at night.

## Impact

- **Art scripts**: `art/blender/lifts/detachable/build_detachable.py` and `detach_kit.py` move onto `art/blender/detail_kit.py` and reuse the tower and station parts of the fixed-grip chair kit after `game-art-detail-chair-lifts`; review renders follow the foundation's review set.
- **Game assets**: the 34 FBX files in `game/Assets/Mogul/Content/Models/Lifts/Detachable/`, the terminal and bullwheel prefabs and `DetachableLiftModelInfo` (rebuilt by `DetachableLiftPrefabBuilder`, materials swapped to the detail variants), the `MogulCoverGlass` material tint, the detachable build thumbnails.
- **Tests**: `DetachableLiftKitTests` (caps, allowed materials), `DetachableLiftViewTests` (wheels, terminals, roofs and snow, cable, poses), `DetachableLiftSandboxReview`.
- **Dependencies**: requires `game-art-detail-foundation` (#152) and `game-art-detail-chair-lifts` (#164) to be applied first.
- **Performance**: more triangles near the camera; frame budgets do not change; if they are at risk, the chair LOD0 switch distance moves closer before the model gets simpler.
- No simulation, save or balance changes. Outside MVP scope (§15) as an art pass; part of #151.

## Assumptions & open questions

- **Assumption:** the shared station parts (maze barriers, ramp railings, lift sign with number plate, door light) and the tower parts come from `game-art-detail-chair-lifts`; this change scales and places them and does not re-specify them.
- **Assumption:** the garage door is decoration on the terminal's back wall; there is no chair-parking gameplay.
- **Assumption:** the cover keeps its own see-through material (the only transparent material in the kit), now a darker smoked tint, and gains a steel frame; tint and frame together keep covered lifts recognisable.
- **Assumption:** the 18,000 terminal budget includes its bullwheel and Heavy snow cap; chair budgets of 600 / 700 / 800 open and 800 / 900 / 1,000 covered spread the §5 range of 600–1,000 over the three types.
- **Assumption:** the whole-line cap for a 3,000 m covered Eight grows from 160,000 to 260,000 (about 150 chairs, two terminals, the towers and the cable), to be confirmed by measurement.
- **Assumption:** the terminal and cabin roofs get the Heavy snow cap through the same snow-level switch as buildings; no banks, so loading and unloading zones stay clear.
- **Assumption:** lift stations stay dark at night (look-and-feel §6.1); the cabin door light is modelled but never lit.
- **Open:** keep the orange smoke tint on covers, or switch to neutral grey smoke and rely on the frame?
- **Open:** should a later change let chairs park behind the garage door at closing time?
