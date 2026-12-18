# Design

## Context

- `art/blender/lifts/detachable/build_detachable.py` and `detach_kit.py` build every detachable part as an empty `Detachable_{Type}_{Part}` with `_LOD0` and `_LOD1` children: base and top terminal, bullwheel, support and compression tower heads, six chair poses (`Chair_BarUp`, `Chair_BarDown`, three cover-open and closed poses) with `SitPoint_n` empties and a `COVER` submesh on `MogulCoverGlass`, and the shared `Detachable_Tower_MastSegment_L`. The tower foundation is the fixed-grip kit's (`chair_kit`). Today's caps: terminal 10,000, tower 1,200, chair 320–680.
- `DetachableLiftPrefabBuilder` builds terminal and bullwheel prefabs and `DetachableLiftModelInfo` (tower and chair meshes per LOD, cover submesh index, sitting points). Chairs and towers are drawn instanced, one draw call per pose bucket and submesh. `DetachableLiftKitTests` checks gauge, rail meeting the cable line, sheave positions, sitting points, seat widths, caps and allowed materials (`Mogul/Palette`, `MogulRoofSlate`, cover); `DetachableLiftViewTests` checks wheels, terminal placement, roof snow, the cable loop, level seats, poses and swing.
- The standard is `docs/look-and-feel.md`: §7.2 lifts (station must-haves for all types and the detachable terminal and chair look), §5 budgets, §8 recipe, §8.10 review set, §6.1 night.
- `game-art-detail-foundation` (#152) delivers the shared kit, finish step, AO bake, detail material variants and review set. `game-art-detail-chair-lifts` (#164) converts the fixed-grip chairlifts and owns the detailed tower parts (tapered mast, ladder, work platform, sheave trains with wheels) and the station parts shared by chairlift types (maze barriers, ramp railings, operator door light, lift sign with number plate). This change uses both and redefines neither.

## Goals / Non-Goals

**Goals:**
- All three types' terminals, towers and chairs at the §7.2 level within the §5 budgets.
- Keep everything the game relies on: part names and hierarchy, gauge, rail and cable meeting points, loading heights, sitting points, cover submesh, instanced drawing per pose.
- Measure the cost on the longest covered Eight.

**Non-Goals:**
- No changes to the shared kit, material, AO bake or review set (foundation), nor to the fixed-grip tower and station parts (chair lifts).
- No gondola or cable-car work, no cable change (the cable stays the shared cable material and mesh).
- No simulation, catalogue, build-flow or cover gameplay changes; no chair parking; no lift-station night lights.

## Decisions

1. **Terminal shell as a lofted curved roof over a clad box.** The roof is one `loft` along the terminal length with a segmental-arc cross-section (rise about 12 % of its width, 8 segments on LOD0, 3 on LOD1), 30 cm edge thickness and a fascia, so the snow cap can follow the same profile. The cladding is `metal` panels with seams every 1.2 m (grid faces, so AO has points) on a frame of chamfered steel; the cladding stops in a **skirt** 0.6 m above the rail so the rail, the conveyor tyres and passing chairs stay visible underneath from the default camera. *Alternative:* a flat roof with a curved fascia, rejected: §7.2 names the curved roof and it is what tells detachable terminals apart from fixed-grip stations.
2. **Operator cabin as a glazed box on the terminal's side.** Windows recessed in the cabin wall (`glass` kind, opaque as everywhere), a door with a light above it (the shared part from the chair lifts), a pitched or flat cabin roof with its own snow cap. Base: the cabin window faces the loading zone; top: the unloading ramp.
3. **Garage door is decoration.** A panelled sectional door (`metal`, horizontal seams) in the back wall, behind the bullwheel, at chair height plus 1 m. No opening, no parking track. Recorded as an open question whether parking comes later.
4. **Towers: chair-lift parts, heavier.** Reuse the `game-art-detail-chair-lifts` mast, ladder, work platform and sheave-train builders with detachable parameters: mast diameter about 1.3 × the fixed-grip mast, crossarm at the type's gauge, 6 to 8 wheels per train, a heavier foundation flange. The shared mast segment and per-type heads stay separate parts so one tower design still covers 6–25 m in 1 m steps with equal ladder rung spacing.
5. **Chairs: cushions per place.** Each place gets its own seat and backrest cushion (chamfered, 8 cm thick, a small gap between places so the seat count reads), armrests at both ends, a padded tube over the restraint bar (larger radius, `seat-padding` swatch) and the footrest. The grip shows its running wheels on top. Sitting points stay exactly where they are. Padding uses the foundation's `plain` kind (or its fabric cell if delivered).
6. **Cover: smoked glass in a frame.** The hood surface stays a separate submesh on `MogulCoverGlass` (the only transparent material, needed for see-through riders). It gets a steel frame: edge tubes along the hood's sides and front edge and two ribs, on the palette/detail material. The cover tint darkens to a smoked tone (alpha up slightly) while staying see-through. Frame and hood swing together in the open and closed poses as today.
7. **Heavy snow on the terminals.** A `_SnowCap_LOD0` / `_SnowCap_LOD1` child per terminal: a roof cap lofted along the curved roof with the drooping lip of §8.5 at both long edges, a cap on the cabin roof, snow rolls on ramp railings and maze barrier tops, icicles under the cabin eaves only. Switched with the same snow-level mechanism as buildings; if the lift presenter does not yet use it, it is hooked up the same way. No banks, because they would block the loading and unloading zones. Chairs and towers carry no modelled snow (they move or are thin).
8. **Budgets and trimming order.** Terminal 18,000 including bullwheel and snow cap; tower 1,800 at 25 m including head and foundation; chairs 600 / 700 / 800 open and 800 / 900 / 1,000 covered; LOD1 30 %. Trim first the bevels on trim below 5 cm, then inner sheave wheels (texture), then cushion bevels, before dropping any must-have. Chairs are drawn by the hundred, so they are measured first.
9. **Night: stations stay dark.** Per §6.1 lift stations do not light up: cabin glazing gets window seed 0, the door light glass seed 0. Nothing in this change reads night data.
10. **Measure in the sandbox.** `DetachableLiftSandboxReview` gets a 3,000 m covered Eight recording frame time, draw calls and triangles before (old models) and after, written to `Builds/TestResults/`.

## Risks / Trade-offs

- [More chair triangles across about 150 instanced chairs] → chair LOD0 switch distance moves closer (people use 60 m) before simplifying; numbers recorded either way.
- [The frame breaks the see-through cover read] → frame stays thin (3–4 cm tubes); the closed-cover scenario still checks the sitting points are visible.
- [Cladding skirt hides the rail at low camera angles] → the skirt height is chosen so the rail-meets-cable scenario holds from the side at close range; checked in the review set.
- [Dependencies not applied] → the tasks start with a check for both `game-art-detail-foundation` and `game-art-detail-chair-lifts`.
- [Curved-roof snow cap pokes through the cladding] → the cap is lofted on the same profile with an offset; checked in the Heavy close render.

## Migration Plan

Models are regenerated and re-exported over the existing FBX files with the same names; `DetachableLiftPrefabBuilder` is re-run, so prefabs, `DetachableLiftModelInfo`, saves and the build flow keep working. Rollback is reverting the FBX, prefab, material and thumbnail assets. No save data changes.

## Open Questions

- Keep the orange smoke tint on covers, or neutral grey smoke with the frame doing the work?
- Should a later change let chairs park behind the garage door at closing time?
- Should the Low quality tier also be measured in the sandbox?
