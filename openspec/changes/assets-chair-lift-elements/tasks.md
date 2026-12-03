# Tasks

## 1. Shared cable-loop core

- [x] 1.1 Check whether `assets-tow-lifts` is implemented and whether `GameSession`/`SimulationRunner` exist; create `Mogul.Simulation/Lifts/Cable/` with `CableLoopPath`, `CableDrive` and `CarrierRing` (design §2), or refactor the tow lift's `TowCablePath`/`TowLiftState` onto them if they exist; verify with edit-mode tests: a closed path of two wheels and one sag span has loop ≈ 2L + πD, `Evaluate` returns the marked wheel tangents, the drive ramps at ≤ 0.5 m/s² and clamps to [0.5, max], `CarrierRing` gives floor(loop / nominal) carriers, and every existing tow lift test still passes
  - Result: `assets-tow-lifts` was implemented, with `GameSession` and `SimulationRunner`. `Lifts/Cable/` now holds `CableLoopBuilder`/`CableLoopPath` (sides, marks, `Evaluate`), `CableDrive` and `CarrierRing`; `TowCablePath` wraps a `CableLoopPath`, `TowLift.State` is a `CableDrive` and its carriers a `CarrierRing`. `CableLoopTests` plus all 73 lift edit-mode tests and the tow view play-mode tests pass.
- [x] 1.2 Add `Lifts/CarrierLiftFigures` (capacity, interval, ride time from people per carrier, speed, spacing, length) and switch `TowLiftFigures` to it if it exists; verify with edit-mode tests for the tow values (643 / 1,080 p/h) and the chair values in task 2.2
  - Result: `CarrierLiftFigures` in `Lifts/Cable/CableDrive.cs`; `TowLiftFigures` forwards to it (643 / 1,080 p/h unchanged). Chair values are tested with task 2.2.
- [x] 1.3 Add the minimal `GameSession` (terrain, lift list, fixed 0.1 s step) and `SimulationRunner` if task 1.1 found none, in the shape of engine.md §6; verify with a play-mode test that 60 s of game time gives the same number of steps at 30 and 144 frames per second
  - Result: not needed: `GameSession` (fixed 0.1 s `FixedStepClock`) and `SimulationRunner` exist from `assets-tow-lifts`, with their frame-rate test. Chairlifts join the session in task 3.2.

## 2. Catalogue

- [x] 2.1 Add `ChairLiftType` and `ChairLiftCatalogue` in `Mogul.Simulation/Lifts/Chair/` with Double, Triple, Quad and pinned ids `lift.chair.double/triple/quad` (design §1); verify with edit-mode tests: exactly three types, ids match the pinned list, every value in the spec table, and every chairlift max speed is above every tow lift max and below 5 m/s
- [x] 2.2 Add `ChairLiftFigures` on top of `CarrierLiftFigures` (length, rise, average and steepest gradient, towers, chairs, capacity, ride time); verify with edit-mode tests: intervals 7.0 / 7.5 / 8.0 s and capacities 1,029 / 1,440 / 1,800 p/h at 3.2 m/s, Quad at 2.0 m/s → 1,125 p/h with spacing unchanged, 1,200 m Triple → 375 s, two computations of one line equal
  - Result: `ChairLiftFigures` gives interval, capacity and ride time on `CarrierLiftFigures`; the per-line figures (length, rise, gradients, towers, chairs) come with `ChairLiftLine` in task 3.1, where they are tested.
- [x] 2.3 Update `docs/lifts.md` §2: fixed-grip row as Double / Triple / Quad, 3.2 m/s, 7–8 s, 1,000–1,800 p/h, 300–2,000 m, 45°, spans up to 250 m, and the description of drive and return stations and chairs at line speed through the stations; verify the table renders and agrees with the catalogue tests

## 3. Line and running chairlift

- [ ] 3.1 Add `ChairLiftLine` (type id, base and top ground, towers with distance, height 6–20 m in 1 m steps, head) and `ChairCablePath.Build` (station cable at 3.2 m, 1.5% sag, load line 3 m past the base wheel, unload point 4 m before the top wheel, head-vs-bend debug check) (design §3); verify with edit-mode tests on synthetic terrain: the path is closed, passes every tower's sheave point on both sides at the tower height, up side at x = +gauge/2, a 1,000 m Quad loop ≈ 2,016 m, a support head on an upward bend is flagged, invalid heights are refused
- [ ] 3.2 Add `ChairLift`, `ChairLiftState` and `ChairLiftSystem` (drive step, chair positions, `SetRiders`, riders cleared at the unload point, derived bar pose) (design §4); verify with edit-mode tests: 1,000 m Quad → 78 chairs ≈ 25.8 m apart, chair speed at the load line equals line speed and spacing stays fixed, a chair passes round the top wheel onto the down side, a new lift starts at 3.2 m/s, set 5.0 → 3.2, stop from 3.2 takes ≥ 6.4 s and chairs stay put, restart ramps from where they stood, empty chairs bar-up everywhere, two riders → bar down from load + 10 m to unload − 30 m and empty after unload, `SetRiders` refused on the down side, 30 vs 144 Hz → same positions within 1 cm

## 4. Blender kit

- [ ] 4.1 Build the shared station pieces in `art/blender/lifts/chair/chair_lifts.blend` (LFS) through the Blender MCP server with saved `build_*.py` scripts: platform, operator hut, machine house with motor and gearbox, counterweight tower, loading area with load line, unloading ramp (design §6); verify with `look` renders at close range and a script report of triangle counts
- [ ] 4.2 Build `Portal_{Type}` for Double, Triple, Quad (portal, bullwheel = gauge as a separate object, canopy) and assemble base and top stations per type; verify the script report shows bullwheel diameters 4.0 / 4.6 / 5.2 m ±1 cm, stations ≤ 5,500 triangles, and the seat of a chair at the load line sits 0.45–0.55 m above the loading area
- [ ] 4.3 Build `Tower_Foundation`, the 1 m `Tower_MastSegment` with ladder rungs, and `Tower_Head_{Type}_{Support|Compression}`; verify with a `look` render of 6 m and 20 m towers side by side and the report: sheaves at ±gauge/2, head offset a whole metre, a 20 m tower ≤ 850 triangles
- [ ] 4.4 Build `Chair_{Type}_BarUp` and `Chair_{Type}_BarDown` with sitting-point empties; verify the report: seat widths in the spec ranges, 2 / 3 / 4 sitting points, grip-to-seat 2.7 m, ≤ 200 / 240 / 280 triangles, passing chairs ≥ 1.5 m apart at each gauge
- [ ] 4.5 Make LOD1 for every part and add missing palette swatches (chairlift steel, seat cushion, counterweight concrete) to the palette atlas; verify the report shows every LOD1 ≤ 30% of its LOD0 and only palette, `SnowLit` roof and cable materials are used
- [ ] 4.6 Show the user `look` renders of each type's base and top station, a tower pair and the three chairs from close range and from the default game camera angle, next to a T-bar station if one exists; verify the user approves (stations told apart, seat count readable) before export
- [ ] 4.7 Export `ChairLift_{Part}.fbx` to `game/Assets/Mogul/Content/Models/Lifts/Chair/` with the design §6 pivots, create prefabs and the `ChairLiftModelInfo` asset; verify with editor asset tests: every part per type exists, bullwheel = gauge ±1 cm, head sheaves at ±gauge/2, sitting points per type, per-part and per-LOD triangle caps from the models spec, allowed materials only, FBX files in LFS

## 5. Presentation

- [ ] 5.1 Add `ChairLiftView` stations and towers: station prefabs at the line ends, bullwheels turning by `offset / radius` with interpolation, towers merged into one mesh per LOD (design §7); verify with play-mode tests: a Double at 3.2 m/s turns its wheels ≈ 15.3 rpm in the up-side-uphill direction, the merged tower mesh puts every head at its tower height, roofs use `Mogul/SnowLit` and collect snow in the snow test setup
- [ ] 5.2 Add the cable using the shared ribbon builder and `Mogul/Cable` shader (create them as in the tow design §7 if missing); verify with a play-mode test that the cable mesh is one closed loop through every sheave and wheel, and a screenshot from the default camera distance shows an unbroken line
- [ ] 5.3 Draw chairs with `Graphics.RenderMeshInstanced` in pose × LOD buckets (150 m switch), plumb hanging and yaw along the travel direction, matrices filled by a Burst job; verify with play-mode tests: chair seat level on a 40° span, chairs face the new direction after the top wheel, one draw call per non-empty bucket, bar pose matches `ChairLiftSystem`
- [ ] 5.4 Add the per-lift swing pendulum (design §5); verify with a play-mode test: on stop from 3.2 m/s the chairs swing forward, never beyond 10°, are still within 10 s after standstill, and chair grip positions equal the simulation positions throughout

## 6. Sandbox and integration

- [ ] 6.1 Create `ChairLiftSandbox.unity` with a base-map slice, dev free camera, three `ChairLiftLineAsset`s (Double ~600 m, Triple ~1,200 m with a compression tower over a dip, Quad ~2,000 m) and a dev panel with 44 px Start / Stop / speed − / + / "Seat riders on next chair" buttons; verify with an edit-mode test that every chair seat on each line is ≥ 1 m above the terrain outside the stations and no head-vs-bend flag is raised
- [ ] 6.2 Integration check in the sandbox: all three lifts present with stations, towers, cable and chairs; 2,000 m Quad ≤ 90,000 triangles at full detail; chairs stay within the 2 ms carrier budget in a profiler capture; the dev panel works by mouse and touch simulation; verify with a play-mode test plus a profiler capture attached to the review
- [ ] 6.3 Review the sandbox with the user from the default camera distance (chairlift vs tow station, base vs top, Double/Triple/Quad told apart) and apply their feedback; verify the user signs off

## Workflow follow-up

- Archive the change after the user signs off on the sandbox review.
