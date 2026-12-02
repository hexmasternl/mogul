# Design

## Context

What exists today: `Mogul.Simulation.Terrain` has `HeightField` (`AltitudeAt`, `SteepnessAt`, 2 m spacing), `MapAltitude` and, in `Generation`, `MapRegions` and `MapCover` (roads/paths as `TerrainTrack` polylines, `ShackPlacement`, `TreePlacement`, `RockPlacement`, plus `PolylineIndex` and `PointGrid` for distance queries). `game-play-scene` (in progress) turns trees and rocks into Unity Terrain tree instances, shacks into prefabs, and adds `Mogul/SnowLit` and the palette atlas. `game-player-hud` (in progress) adds the build menu with a Lifts option that starts "the lift build tool". There is no simulation clock, `SimulationRunner`, command queue, camera rig or lift code yet.

Constraints from `docs/engine.md`: `Mogul.Simulation` is plain deterministic C# with its own fixed step (§6); build tools live in `Mogul.Tools`, UI in UI Toolkit (§8), input through the `Build` action map (§9); lifts use splines/catenary for the line and GPU instancing for carriers (§7); carriers and visitors share 2 ms of render time and terrain/trees/buildings 4 ms (§10). Requirements are in the five specs of this change.

## Goals / Non-Goals

**Goals:**
- One pure line solver that the preview, the build command and later systems (slope network, visitors, replace-lift) all call, so what the player previews is exactly what gets built.
- A running lift whose state is two numbers (cable offset, speed), so carriers cost nothing in the simulation and riders can later attach to carrier slots.
- One small Blender kit per type that covers every line length and pole height.

**Non-Goals:**
- Riders, queues, boarding, falls (the operation API only exposes ridden flags per carrier slot).
- Cost, upkeep, construction time, research locks, opening hours, wind, snow-on-track: the solver returns the figures (length, poles, cleared trees) those changes will price.
- The camera rig. The tool works with whatever camera the Game scene has; the sandbox scene gets a development free camera.
- Saving. `TowLift` is a plain data record so the save change can serialise it as-is.

## Decisions

### 1. Catalogue

`Mogul.Simulation/Lifts/Tow/`: `TowLiftType` readonly struct (`Id`, `DisplayName`, `RidersPerCarrier`, `MaxSpeed`, `NominalSpacing`, `MinLength`, `MaxLength`, `MaxGradientDeg`, `NominalPoleSpacing`, `Gauge`) and `TowLiftCatalogue.All` / `Get(id)`. Ids are pinned strings `lift.tow.button` and `lift.tow.tbar`. `TowLiftFigures` computes capacity, interval and ride time from a type, a speed and an actual spacing. Values as in `specs/tow-lift-catalogue`.

The doc's T-bar range (300–1,500 m) is kept, so on a short nursery slope only the Button lift fits. That is intentional and matches lifts.md §2.

### 2. Line frame and station footprints

All geometry uses a line frame: origin at the base bullwheel centre on the ground, +Z along the line (horizontal) towards the top bullwheel, +X to the right looking uphill. The up cable runs at x = +gauge/2, the down cable at x = −gauge/2. Length is the 3D distance between the two bullwheel centres.

| Footprint (line frame) | Along Z | Across X |
| --- | --- | --- |
| Base station (incl. loading area) | −6 m … +4 m | −4 m … +5 m |
| Top station | −4 m … +5 m (from top wheel) | −4 m … +4 m |
| Line corridor | base +4 m … top −4 m | −3 m … +4 m |

Both station models sit with their bullwheel at 4.5 m above their ground point, so the cable leaves each station at 4.5 m. In step 1 the base station is also checked against a circle of radius 6 m, which covers every orientation (spec "Base station on its own").

### 3. Line solver

`TowLineSolver.Solve(in TowLineRequest req, ITowTerrain terrain, ILiftOccupancy lifts) → TowLinePlan`.

`ITowTerrain` wraps `HeightField` + `MapCover` (+ the set of already removed trees) so tests use synthetic terrain. `ILiftOccupancy` returns the corridors and footprints of built lifts.

Steps:
1. Frame, length, rise. Sample ground every 2 m along the line centre and along the up-track (x = +gauge/2).
2. **Spans:** `n = max(1, round(L / 30))`, poles at `i·L/n`.
3. **Heights (dynamic programming):** each pole has 12 states (4.5 … 10 m, 0.5 m steps); stations are fixed at 4.5 m. For each span and pair of heights, the cable is the chord plus a parabolic sag of 1% of the span at mid-span. Its clearance over the up-track ground is checked every 2 m; a pair is infeasible if any sample is outside 3.5–8.0 m. A height triple is infeasible if the cable bends more than 15° over the pole. Cost = Σ (clearance − 6)². Viterbi over poles gives the cheapest feasible set; ties go to the lower pole index order, so the result is deterministic.
4. **Split:** if no feasible set exists, find the first span where every height pair fails, insert a pole at its middle if both halves are ≥ 15 m, and repeat (at most 8 inserts). Otherwise record `CableClearance` at the worst sample.
5. **Checks** in the spec's priority order: map bounds; rise ≥ 5 m; length in range; gradient and downhill over a 10 m window on the up-track profile; station footprints (steepness ≤ 12° via `SteepnessAt` at field spacing and height range ≤ 1.5 m on a 2 m grid); cable; obstacles (shacks as 6 m discs, rocks as discs of radius 1.5 × `Scale`, the road via `PolylineIndex` distance < road width/2); other lifts (oriented-rectangle overlap, separating-axis test). Walking paths do not block.
6. **Trees:** indices of `MapCover.Trees` inside the corridor or a footprint go into `ClearedTrees` (sorted).

`TowLinePlan`: `IsValid`, `Issues` (`TowLineIssue { Kind, Position, Actual, Limit }`, sorted by priority, then distance along the line), `Poles` (position, ground altitude, height), the station transforms, `CablePath`, `Figures`, `Corridor`, `ClearedTrees`. Reason texts are built in UI from `Kind`/`Actual`/`Limit` so they can be localised later.

Target: < 2 ms for a 1,500 m line (750 samples × 12² height pairs × ~50 spans is ~ 100k cheap checks). The tool only re-solves when the top preview moves by ≥ 0.5 m.

*Alternative:* greedy pole heights from the base upward. Rejected: it fails on dips where a lower pole earlier would have worked, and leads to more "too uneven" results than needed.
*Alternative:* free pole spacing that follows the terrain. Rejected: the user asked for roughly 30 m with automatic placement; even spacing plus targeted splits keeps the line regular and predictable.

### 4. Cable path

`TowCablePath` is built from the plan: up side (base wheel exit at +gauge/2 → each pole's up sheave → top wheel entry), a half circle around the top wheel, the down side through the down sheaves, and a half circle around the base wheel. Between supports each segment carries its sag parabola. The path is stored as arc-length–parametrised samples (0.5 m) so `Evaluate(s)` (position, tangent, side) is a binary search plus lerp. Loop length is the sum, so the "loop ≈ 2L + πD" in the spec scenarios holds within sag.

### 5. Running lift

`TowLift` (class, rarely changes): id, type id, plan, carrier count `N = floor(loop / NominalSpacing)`, actual spacing `loop / N`, ridden flags (`BitArray`, one per carrier slot).
`TowLiftState` (struct, per step): `CableOffset` (double, metres, wrapped to the loop), `Speed`, `TargetSpeed`, `Running`.

`TowLiftSystem.Step(float dt)` in fixed simulation steps (0.1 s): speed moves toward `Running ? TargetSpeed : 0` by at most 0.5 m/s² × dt; offset += speed × dt. Carrier i is at `s = (offset + i × spacing) mod loop`. When a slot crosses the top wheel entry its ridden flag is cleared. `SetTargetSpeed` clamps to [0.5, MaxSpeed]. Using double for the offset keeps a lift that runs all season within 1 cm.

`LiftRegistry` holds built lifts in build order, implements `ILiftOccupancy`, and is owned by the game session object. `BuildTowLiftCommand(typeId, basePos, topPos)` re-solves against the session's terrain and registry, adds the lift if valid, and raises `TreesCleared(indices)`. If no session or command queue exists yet when this is implemented, a minimal `GameSession` (terrain + `LiftRegistry` + fixed-step accumulator driven by a `SimulationRunner` MonoBehaviour) is added in the shape engine.md §6 describes, so later changes extend it rather than replace it.

*Alternative:* per-carrier positions in the simulation. Rejected: all carriers move with one cable, so one offset is exact, cheaper, and trivially deterministic.

### 6. Blender kit

`art/blender/lifts/tow/tow_lifts.blend` (LFS), built through the Blender MCP server by saved `build_*.py` scripts, so a pass can be re-run. Per type (Button, TBar):

- **BaseStation**: concrete pad, steel A-frame portal holding the horizontal bullwheel at 4.5 m, a large electric motor (ribbed cylinder, painted housing) with a right-angle gearbox driving the wheel shaft, a timber operator hut with pitched roof and window to the loading area, loading ramp and a fence line on the up side.
- **TopStation**: the same wheel/motor/frame, smaller hut, an unloading ramp, no loading area. Both stations carry a motor because the user asked for it; the simulation treats the loop as one drive.
- **Pole**: `Foundation`, `Mast` (1 m tall unit tube, scaled in Y at assembly, no details on it so scaling does not show), `Head` (crossarm at the top with two sheave trains at ±gauge/2, a small catwalk and a lamp). The pivot of `Head` is the cable attachment point; pole height is the distance from ground to it.
- **Carrier_Empty / Carrier_Ridden**: Button: spring box with clamp, telescopic rod, 0.3 m disc. TBar: spring box with clamp, cord, anchor bar 1.0 m wide with two seat pads. Empty: rod/cord pulled up (disc or bar ~1.5 m below the cable). Ridden: rod/cord out to put the disc/bar at 0.75 m above the ground under a 6 m cable. At runtime only the rod/cord part is scaled along the hanger axis so the disc/bar stays 0.6–0.9 m above the actual ground (cable clearance 3.5–8 m); the spring box and disc/bar keep their size.
- Each part has LOD0 and LOD1 (≤ 30% of LOD0). The spec caps are station 4,000, pole 600 and carrier 150; the authoring targets are tighter so the longest line fits in 60k at full detail: station ≤ 4,000, pole (all three pieces) ≤ 500, carrier ≤ 120. Longest T-bar worst case: 2 × 4,000 + 57 poles (49 + 8 inserts) × 500 + 150 carriers × 120 + cable (~2,000, 8 sag segments per span) ≈ 56,500.
- Materials: palette atlas only, hut roofs on `Mogul/SnowLit`. Palette swatches added if missing: lift yellow (Button), lift orange (T-bar) for frames and hangers so the types are told apart, galvanised steel, motor green, concrete, rubber black.
- Export: `game/Assets/Mogul/Content/Models/Lifts/Tow/TowLift_{Type}_{Part}.fbx`, 1 unit = 1 m. Station pivot: bullwheel axis on the ground, +Z up the line, +X towards the up cable. Pole pivot: mast axis on the ground, crossarm along X. Carrier pivot: cable clamp point, hanging along −Y.

*Alternative:* poles authored at several fixed heights. Rejected: 12 heights × 2 types × 2 LODs is more to keep in sync than a scaled plain tube.

### 7. Presentation

`Mogul.Presentation/Lifts/Tow/TowLiftView` builds from a `TowLift` (or from a plan, in preview mode):
- Station prefabs at the plan transforms; bullwheel child transforms rotated by `offset / radius` every frame (interpolated between simulation steps).
- Poles as `Foundation` + scaled `Mast` + `Head` instances, merged per lift into one mesh per LOD at build time (poles never move).
- **Cable:** one generated mesh of camera-facing ribbon quads along `TowCablePath` (both sides and wheel arcs), with a small `Mogul/Cable` shader that widens the ribbon in clip space to at least 1.2 px, so it stays an unbroken line at distance without aliasing. One draw call per lift.
- **Carriers:** `Graphics.RenderMeshInstanced` with per-instance matrices from `Evaluate(s)`, hanging along −Y from the clamp; ridden instances use `Carrier_Ridden` with the hanger stretched to the ground clearance and tilted 20° down-line. Two LOD buckets by camera distance (150 m). Buffers are filled with a Burst job.
- **Trees:** on `TreesCleared`, the terrain cover presenter removes those tree instances. This depends on the tree instance order matching `MapCover.Trees`; a task checks it and adds the index map if not.
- **Preview mode:** the same view with a shared ghost material (palette atlas, 60% alpha), invalid parts tinted with the design system's invalid colour, cleared trees marked with a small ring decal, and world-space warning icons at each issue position.

### 8. Build tool and UI

`Mogul.Tools/Lifts/TowLiftBuildTool`: states `ChooseType → PlaceBase → PlaceTop`, registered as the build menu's Lifts tool (through whatever tool registry `game-player-hud` provides; if none exists yet, a small `IBuildTool` interface with `Begin/End` and an `Ended` event is added there).

- **Picking:** `Build` action map `Point`/`Press`/`Drag`. A press that starts within 6 m (screen ≥ 44 px) of the active station preview drags the preview; a tap elsewhere on the terrain moves it there; any other drag is left to the camera. Terrain hits use a ray against the terrain collider.
- **Step 1:** default yaw = the uphill direction from `HeightField` gradient at the point. Base checks re-run on every move.
- **Step 2:** the base is fixed; the top preview drives `TowLineSolver.Solve` (debounced by 0.5 m), the view in preview mode and the step bar.
- **Confirm** sends `BuildTowLiftCommand`; Back returns to step 1 keeping the base; Cancel disposes previews. Previews never touch `LiftRegistry` or the terrain (spec "Previews are not part of the world").

`Mogul.UI/Build/TowLift/`: `TowLiftTypePicker.uxml` (two cards + Cancel) and `BuildStepBar.uxml` (title, figures row, issue line with warning icon and reason, Back / Confirm / Cancel, 44 px minimum, bottom-anchored in the safe area). Submit = Confirm, Cancel = Back in step 2, Cancel otherwise. Reason strings come from a `TowLineIssueText` formatter with the exact texts in `specs/tow-lift-line`.

### 9. Docs

- `docs/lifts.md` §2: pole spacing for the Button lift and T-bar becomes "about 30 m (automatic)"; §4: for tow lifts, step 2 is automatic and the player places only the two stations; add the 3.5–8 m cable clearance and the corridor; name the two tow types Button lift and T-bar.
- `docs/game-plan.md` §5 step 2 and §6: same note.
- `CLAUDE.md`: the lift-building rule says "base station → support poles → end station; for tow lifts the poles are placed automatically about every 30 m".

### 10. Verification

- Edit-mode: catalogue values and pinned ids; capacity/interval/ride time; solver on synthetic terrain (even slope → 9 poles at 30 m and ~6 m heights; 50 m → 1 pole; hump → inserted pole; dip → shorter poles or insert; sharp ridge → too uneven; 34° step; downhill dip; too short/long per type; top lower; station on 20°; shack, rock, road in corridor; walking path allowed; overlap with a registered lift; forest → cleared trees only inside the corridor; issue order; determinism); cable path closed, loop ≈ 2L + πD; operation (carrier count 43 for 300 m Button, wheel rpm, accel limit, speed clamp, ridden flag cleared at top, 30 vs 144 Hz frame-split → same positions within 1 cm because steps are fixed); solver < 2 ms for 1,500 m.
- Editor asset tests: every part per type exists, bullwheel diameter = gauge ±1 cm, `Head` sheaves at ±gauge/2, budgets per part and LOD, only allowed materials.
- Play-mode: build a line in the sandbox via the command → stations, poles, cable, carriers present, cleared trees removed; longest T-bar ≤ 60k triangles; carriers 1 draw call per LOD bucket; tool flow driven by simulated input (type → base → top → confirm; back; cancel leaves the world unchanged).
- `TowLiftSandbox.unity`: a slice of the base map with a dev free camera, the build menu and tool, for the user's review; plus `look` renders from Blender before export.

## Risks / Trade-offs

- [The base map's slopes may be too rough at 30 m spacing, so many lines show "too uneven"] → Splits down to 15 m and the 4.5–10 m height range cover most cases; the sandbox review on the real map measures the share of rejected lines, and the clearance band is a pair of constants.
- [Scaled mast tube looks wrong at extreme heights] → The mast has no details along its length; the catwalk/lamp live on `Head`. A 10 m pole is a 2.2× stretch of a plain tube.
- [Thin cable flickers at distance] → The clip-space minimum width shader; if it is not enough, an alpha fade on width below 1 px.
- [Tree index mapping between `MapCover` and terrain instances drifts] → A test asserts the mapping on the committed map; the removal goes through one presenter method.
- [No camera rig yet, so "move up the hill" can't be tested in the Game scene] → The sandbox has a dev camera; the tool does not own the camera, so the rig drops in later without tool changes.
- [Two motors on a real lift is unusual] → Kept as requested; it is visual only and does not change the behaviour.
- [Both stations at a fixed 4.5 m cable height may sit oddly on stations at the edge of the 12° limit] → The station pad absorbs up to 1.5 m of ground variation; the gallery checks a station at the limit.

## Migration Plan

No saves or lifts exist yet. Rollback: delete `Lifts/Tow/` in Simulation, Presentation, Tools and UI, the content folders and the Blender file, and revert the docs edits. The minimal `GameSession`/`SimulationRunner`, if this change adds it, stays for later changes.

## Open Questions

- Exact frame colours per type (yellow vs orange) are settled in the Blender review; they only change palette swatches.
- Whether the base station should snap to an existing piste end zone once pistes exist (lifts.md §4) is for the piste change; the tool's placement API leaves room for a snap provider.
