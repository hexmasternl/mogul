# Design

## Context

See proposal.md (Why). Today the cable car models come from `art/blender/lifts/cablecar/cablecar_kit.py` and `build_cablecar.py`, which write palette-only faces with their own small helpers (`open_beam`, `band`, `railing`, `octagon`) and report against the current `cable-car-models` budgets (`report.txt`). In Unity, `CableCarView` places the station prefabs and spinning bullwheels, generates the top-station plinth (a wall from the deck outline down to 0.5 m under the ground, UV0 on one swatch), merges the towers per LOD from unscaled parts (`Tower_Foot`, stacked 5 m `Tower_Section`s, `Tower_Head` at the saddles), draws the ropes as `Mogul/Cable` ribbons and draws two cabins (body plus `Doors_Closed` / `Doors_Open`, glass on `MogulCoverGlass`) with riders on standing points. The tower LOD1 switch is 500 m from the line.

The shared pieces come from other changes: the detail kit, finish step, AO bake, detail atlas, detail materials and review set from `game-art-detail-foundation` (#152); the station parts (`art/blender/lifts/lift_station_kit.py`: concrete base with plinth and steps, operator hut parts, maze barriers, lift sign with digit cells) and the round-shaded `Mogul/Cable` strip from `game-art-detail-tow-lifts` (#163).

## Goals / Non-Goals

**Goals:**
- Every `cable-car-models` requirement in this change's delta met by re-generated models with the same file and part names, so the prefab builder and view keep working with small edits.
- Footprints, line points, platform height, saddle positions, cabin floor areas and standing points stay bit-for-bit compatible with the line solver and simulation.
- The change can land on its own once #152 and #163 are in: converted cable cars sit next to unconverted lifts (the foundation keeps both material families working), so the player sees the new cable car without waiting for the other lift types.

**Non-Goals:**
- No change to the cable shader, rope geometry or rope sampling (owned by #163 and `cable-car-line`).
- No lights on lifts (#156 lists lift-station lights as a non-goal).
- No new detail kinds beyond what the foundation and #163 add, except where noted below.

## Decisions

1. **Rebuild on the shared kits, keep the geometry contract.** `cablecar_kit.py` keeps its layout constants (track gauge 12 m, `SADDLE_Z`, platform at 1.0 m, footprints, cabin specs) and its standing-point and floor-area functions, but builds every face with `detail_kit` (`cbox`, `gbox`, `beam`, `tube`, `loft`, `wall`, `window`, `door`) and the station parts from `lift_station_kit`. The existing report checks (gauge, saddle heights, extents, stop points, floor areas, standing points, passing gap) stay and gain the new budgets. *Alternative:* a new kit from scratch; rejected because the geometric checks are what keep Unity and the simulation untouched.

2. **Station layout inside today's footprint.** The cantilevered platform is the line-side end of the platform slab carried out past the hall wall on steel brackets over a recess in the concrete base, ending at the stop point; the large window front is the line-side and long-side glazing of the boarding hall with recessed panes, mullions and transoms. Base: drive room behind the hall with the bullwheel under a housing open towards the hall, counterweight shaft as a concrete tower with a slotted opening showing two weight blocks per track and the deflection sheaves at its top. Top: the anchorage bay at the back, open on its outer side, with one concrete bollard drum per track rope (about 2.5 m across) and the rope wound three turns. The operator hut of `lift_station_kit` is used as a glazed control cabin at the platform edge, scaled to the hall.

3. **Towers from angle profiles, still unscaled sections.** Legs and braces become L-profile beams (two thin faces), with triangular gusset plates at the nodes on LOD0 and square bars on LOD1. The ladder is geometry inside each 5 m section (two rails and 17 rungs at 30 cm as 4-triangle bars), so its spacing is the same at every height without UV tricks because sections are never scaled. The head gets the curved saddle shoe per track rope (lofted arc), two haul-rope roller sets and a grating platform with railings. *Alternative:* the `ladder` atlas strip from #163; not needed here because the lattice sections are not scaled, and a strip on a backing plate would close the see-through lattice.

4. **Cabins.** Body as a lofted rounded box (corner radius about 0.35 m, 6 segments per corner on LOD0, 2 on LOD1), lower panels on the detail palette material, a continuous framed window band on `MogulCoverGlass` so riders stay visible, roof platform as a grating slab with a 1.1 m railing, hanger as two tubes to the carriage, carriage as a bevelled beam with 4 wheels per track rope (cylinders, 12 sides on LOD0). Doors stay separate meshes in both poses and follow the body's band.

5. **Plinth surface in the view.** `CableCarView.BuildPlinth` writes UV1 `Detail` in metres (distance along the outline, height), the rubble-stone kind (the foundation's reserved stone cell, added there or by the first change that needs it), and the `AO` colour with the §8.4 foot weathering (84 % at the ground, rising to 100 % at 0.6 m above it, per vertex using the sampled ground height); it moves to the foundation's detail palette material. No bake: the plinth is generated per line.

6. **Merged towers keep the detail channels.** The tower merge copies UV1 and the vertex colour along with UV0, so the merged mesh stays on one detail material and one draw per LOD.

7. **Snow.** Station roofs keep the snow-collecting roof material; Heavy adds a `_SnowCap` child (roof caps with the drooping lip, rolls on railings and the terrace, icicles) switched by snow level like the buildings. No banks: stations sit on levelled pads with platforms and steps around them (same reasoning as #163).

## Risks / Trade-offs

- [The 60 m tower is 11 sections + head; ladder and gussets per section eat the 4,500 budget] → drop gussets first, then rungs to every 40 cm, and keep the report check on the 60 m tower.
- [Heavier stations and towers on a line seen whole] → the 3,500 m sandbox frame-time check runs before and after; if it regresses, the tower LOD1 switch (500 m) and the station LOD1 distance move closer first.
- [Rounded cabin with railing and wheels over 3,500 with both door sets] → the budget counts body plus one door pose; wheel sides drop to 8 before anything else.
- [Plinth weathering per vertex needs ground height at the bottom vertex, which is buried] → weathering is computed from the ground height sampled at each outline point, not from the bottom vertex.
- [Dependence on #163's module and part names] → if names differ when #163 lands, its names win; this change only places those parts.

## Migration Plan

Re-export the FBX files with the same names, rebuild the prefabs with the editor command, re-render the three build thumbnails. Saves are unaffected (no data change). Rollback is reverting the assets and the two code files; unconverted materials remain in the project until the whole programme is done.
