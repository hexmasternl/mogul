# Design

## Context

There is no lift code yet: `Mogul.Simulation/Lifts/` and `Mogul.Presentation/Lifts/` are empty folders, and there is no `art/` folder. The in-progress `assets-tow-lifts` change (proposal, design and specs written, not implemented) designs the first lift code: a line frame, `TowCablePath` (arc-length samples, `Evaluate(s)`), `TowLiftState` (double cable offset, speed, 0.5 m/s² ramp, fixed 0.1 s steps), carriers instanced with `Graphics.RenderMeshInstanced`, a camera-facing ribbon cable with a `Mogul/Cable` shader, and a minimal `GameSession`/`SimulationRunner` if none exists. A fixed-grip chairlift moves exactly like a tow lift (every carrier clamped to one cable), so this change shares that core rather than copying it.

From `game-play-scene`: `HeightField`, `Mogul/SnowLit` (shader graph in `Presentation/Shaders/`), the palette atlas. Constraints from `docs/engine.md`: deterministic plain-C# simulation with its own fixed step (§6), GPU instancing for carriers (§7), 2 ms render budget shared by carriers and visitors (§10). Requirements are in this change's three specs.

## Goals / Non-Goals

**Goals:**
- One cable-loop core (path, drive, carrier ring) used by tow lifts and chairlifts, so both run and render the same way.
- One Blender kit that covers three chair types, both stations and every tower height with few parts.
- A line record (`ChairLiftLine`) that the later line solver will produce, so nothing here changes when it lands.

**Non-Goals:**
- Tower placement, chair ground clearance and validity checks: sandbox lines are hand-made and checked by a test only.
- Riders: the operation exposes seat counts per chair, nothing sits on them yet.
- The build menu entry and lift registry: the sandbox sets lifts up directly.

## Decisions

### 1. Catalogue

`Mogul.Simulation/Lifts/Chair/ChairLiftType` (readonly struct: `Id`, `DisplayName`, `Seats`, `MaxSpeed`, `NominalSpacing`, `Gauge`, `MinLength`, `MaxLength`, `MaxGradientDeg`, `MaxSpan`) and `ChairLiftCatalogue.All` / `Get(id)`. Pinned ids: `lift.chair.double`, `lift.chair.triple`, `lift.chair.quad`. Values as in `specs/chair-lift-catalogue`.

Spacings are 3.2 m/s × 7.0, 7.5 and 8.0 s, so the intervals at full speed are round numbers and capacities (1,029 / 1,440 / 1,800 p/h) sit inside lifts.md's 1,000–2,400 range. Gauges leave ≥ 2.7 m between passing chairs (4.0 − 1.3, 4.6 − 1.9, 5.2 − 2.5), above the 1.5 m spec minimum, so chairs can swing without touching.

Capacity, interval and ride time go into a shared `Lifts/CarrierLiftFigures` (people per carrier, speed, spacing, length) that `TowLiftFigures` also uses.

*Alternative:* one "Fixed-grip chairlift" type with a chair-size option. Rejected by the user: three types, so each has its own id, capacity and research slot later.

### 2. Shared cable-loop core

`Mogul.Simulation/Lifts/Cable/`:
- `CableLoopPath`: a closed polyline sampled every 0.5 m with arc length, plus marked points (wheel tangents, load line, unload point). `Evaluate(s)` → position, tangent, side (up/down/wheel). Built from a list of supports (wheel or sheave positions) with a parabolic sag per span.
- `CableDrive` (struct): `Offset` (double, wrapped), `Speed`, `TargetSpeed`, `Running`, `Step(dt, maxSpeed)` with the 0.5 m/s² ramp and clamp to [0.5, max].
- `CarrierRing`: count `N = floor(loop / nominal)`, actual spacing `loop / N`, `PositionOf(i, offset)`.

The tow lift design's `TowCablePath` and `TowLiftState` become thin users of these. Whichever change is applied first creates `Lifts/Cable/`; if `assets-tow-lifts` is already implemented when this is applied, its types are refactored onto the core with its tests unchanged. No tow lift requirement changes.

*Alternative:* copy the tow code into `Lifts/Chair/`. Rejected: two drives and two paths to keep deterministic and in step, and later lifts (detachables) need the same core.

### 3. Line record and cable path

`ChairLiftLine` (plain record): `TypeId`, `BaseGround`, `TopGround` (world points), `Towers[]` with `DistanceAlong` (horizontal, from base wheel), `Height` (6–20 m, 1 m steps, ground to cable) and `Head` (`Support` / `Compression`). Ground altitude at each tower comes from `HeightField` when the path is built. Same line frame as tow lifts: +Z up the line, up cable at x = +gauge/2.

`ChairCablePath.Build(line, type, terrain)` → `CableLoopPath`. Cable at each station runs at **3.2 m** above the station ground point: grip-to-seat is 2.7 m on every chair, so the seat passes 0.5 m above the loading area (spec "Station loading height"). Sag is 1.5% of the span at mid-span (chairlift cables hang more than tow cables). The load line is 3 m past the base wheel's up-side tangent; the unload point is 4 m before the top wheel's up-side tangent, at the top edge of the ramp. Head type does not change the path; a debug check flags a support head where the cable bends upward or a compression head where it bends down, so hand-made lines are authored correctly and the later solver has the rule ready.

### 4. Running chairlift

`ChairLift` (class): type, line, path, `CarrierRing`, `byte[] Riders` (per chair, 0…Seats). `ChairLiftState` = `CableDrive`. `ChairLiftSystem.Step(0.1 s)` steps the drive, then clears `Riders[i]` for every chair that crossed the unload point this step. `SetRiders(i, n)` only accepts chairs on the up side between the load line and the unload point. Bar pose is derived, not stored: down when `Riders[i] > 0` and the chair is between load line + 10 m and unload − 30 m.

Uses the same `GameSession`/`SimulationRunner` as tow lifts (created by whichever change lands first, as in the tow design §5). Chairlifts are held in the session's lift list but do not join the tow change's `ILiftOccupancy` checks yet; the line-solver change adds that.

### 5. Chair swing (presentation only)

All chairs on a fixed-grip cable share one acceleration, so the swing is **one damped pendulum per lift**: θ'' = −(g/L) sin θ − (a/L) cos θ − c θ', with L = 2.7 m, damping chosen so a 3.2 → 0 stop settles within 10 s, and θ clamped to ±10°. `a` is the interpolated cable acceleration. It lives in `ChairLiftView`, runs per frame, and rotates every chair about its grip axis. It never touches the simulation, so determinism is unaffected.

*Alternative:* per-chair swing with phase noise. Rejected: costs per chair and does not add much at game distance; a later change can add a per-chair phase offset in the shader if wanted.

### 6. Blender kit

`art/blender/lifts/chair/chair_lifts.blend` (LFS), built through the Blender MCP server by saved `build_*.py` scripts next to it.

- **Station, shared pieces:** concrete platform, timber operator hut with pitched roof and window, machine house (motor: ribbed cylinder, painted housing; right-angle gearbox up to the wheel shaft), counterweight tower (lattice steel, concrete weight block on a rail), loading area with a painted load line and a short fence, unloading ramp.
- **Station, per type:** `Portal_{Type}`: steel portal, bullwheel (diameter = gauge, separate child so it can turn), canopy roof sized to the gauge. Prefabs `ChairLift_{Type}_Base` (platform + portal + machine house + hut + loading area) and `ChairLift_{Type}_Top` (platform + portal + counterweight + hut + unloading ramp).
- **Tower:** `Tower_Foundation`, `Tower_MastSegment` (1 m tube with 3 ladder rungs; stacked, never scaled, so rungs keep their spacing), `Tower_Head_{Type}_{Support|Compression}` (crossarm, sheave trains at ±gauge/2, short catwalk). Head pivot = cable point; the mast under it is `Height − headOffset` segments, an integer because heights are whole metres and the head offset is a whole metre.
- **Chairs:** `Chair_{Type}_BarUp` and `Chair_{Type}_BarDown`, each a complete chair mesh (grip, hanger, seat, backrest, bar, footrest), so instancing needs no per-instance bones. Sitting points are empties exported to a `ChairLiftModelInfo` ScriptableObject (sitting points, grip-to-seat 2.7 m, seat width).
- **LODs:** LOD1 ≤ 30% of LOD0. Authoring targets below the spec caps: station ≤ 5,500, tower at 20 m ≤ 850 (foundation + 19 segments + head), chair ≤ 200 / 240 / 280. Worst case 2,000 m Quad: 2 × 5,500 + ~25 towers × 850 + 156 chairs × 280 + cable ~3,000 ≈ 79,000 (cap 90,000).
- **Materials:** palette atlas only; hut and canopy roofs on `Mogul/SnowLit`. Swatches added if missing: chairlift steel (one colour for portals, towers and chair frames, distinct from the tow lifts' yellow/orange), seat cushion, counterweight concrete; galvanised steel, motor green and rubber black are shared with tow lifts.
- **Export:** `game/Assets/Mogul/Content/Models/Lifts/Chair/ChairLift_{Part}.fbx`, 1 unit = 1 m. Station pivot: bullwheel axis on the ground, +Z up the line, +X towards the up cable. Tower pivot: mast axis on the ground. Chair pivot: grip point on the cable, hanging along −Y, facing +Z.

*Alternative:* scaled mast tube as for tow poles. Rejected: chair towers have a ladder and reach 20 m, where a 3× stretch of rungs shows. Stacked segments merge into one mesh per lift anyway.

### 7. Presentation

`Mogul.Presentation/Lifts/Chair/ChairLiftView` builds from a `ChairLift`:
- Station prefabs at the line ends; bullwheels rotated by `offset / radius` each frame (interpolated between steps).
- Towers merged per lift into one mesh per LOD at setup (foundation + stacked segments + head).
- Cable: the shared ribbon mesh builder and `Mogul/Cable` shader from the tow lift work (§2 ordering applies).
- Chairs: `Graphics.RenderMeshInstanced`, buckets per pose (bar up/down) × LOD (150 m switch), matrices from `Evaluate(s)`: translation at the grip, yaw from the horizontal tangent, no pitch (hangs plumb), then the swing rotation about the grip's local X. Buffers filled in a Burst job.

### 8. Sandbox

`game/Assets/Mogul/Content/Scenes/Dev/ChairLiftSandbox.unity`: a slice of the base map, a dev free camera, three `ChairLiftLineAsset`s (one Double ~600 m, one Triple ~1,200 m across a dip with a compression tower, one Quad ~2,000 m), and a small UI Toolkit dev panel with on-screen 44 px buttons: Start, Stop, speed − / +, "Seat riders on next chair". An edit-mode test checks that on each sandbox line every chair seat is at least 1 m above the terrain outside the stations, standing in for the missing solver.

### 9. Docs

`docs/lifts.md` §2: fixed-grip row → "Double, Triple, Quad | 2–4 seats | 3.2 m/s | 7–8 s | 1,000–1,800 p/h | 300–2,000 m | 45° | up to 250 m"; the description notes the drive station at the base, return station with counterweight at the top, and chairs through the stations at line speed.

### 10. Verification

- Edit-mode: catalogue values and pinned ids; figures (7.0 / 7.5 / 8.0 s; 1,029 / 1,440 / 1,800 p/h; Quad at 2.0 m/s → 1,125; 1,200 m at 3.2 → 375 s); speed tiers vs the tow catalogue; cable path closed and passes every sheave, loop ≈ 2L + πD; 1,000 m Quad → 78 chairs; wheel rpm 15.3 for a Double; stop ≥ 6.4 s, restart, clamp to 3.2; bar pose by position and riders cleared at unload; 30 vs 144 Hz → same chair positions within 1 cm; shared core still passes the tow tests if they exist.
- Editor asset tests: every part per type exists; bullwheel = gauge ±1 cm; head sheaves at ±gauge/2; seat widths in range; three/two/four sitting points; seat 0.45–0.55 m above the loading area at the load line; triangle caps per part and LOD; allowed materials only.
- Play-mode: sandbox lines set up → stations, towers, cable and chairs present; 2,000 m Quad ≤ 90,000 triangles at full detail; chairs 1 draw call per bucket; stop → swing then still within 10 s.
- Review: `look` renders from Blender before export, and the sandbox from the default camera distance for "told apart" checks.

## Risks / Trade-offs

- [`assets-tow-lifts` lands first with its own path/state types] → Refactor them onto `Lifts/Cable/` as the first task of this change, guarded by the tow tests.
- [Hand-made sandbox lines put chairs into the snow] → The clearance test fails the build of the sandbox lines; the later solver owns this for real lines.
- [156 chairs × 2 poses × 2 LODs × 3 types adds draw calls] → Buckets with no instances are skipped; in practice one lift shows at most 4 buckets.
- [One shared swing looks too uniform] → Acceptable at game distance; a per-chair phase offset can come later without changing the simulation.
- [3.2 m/s with full-speed loading would be hard for real beginners] → Matches the user's choice; misloads belong to the riders change, which can tie misload chance to speed (lifts.md §6).

## Migration Plan

No saves or lifts exist. Rollback: delete `Lifts/Chair/` in Simulation and Presentation, the chair content folders, the sandbox scene and the Blender file, and revert the lifts.md edit. The shared `Lifts/Cable/` core stays if tow lifts use it.

## Open Questions

- Exact chairlift steel and cushion colours are settled in the Blender review; they only change palette swatches.
- Whether the drive station should be at the top on some lines (as on real lifts with a power line at the top) is left to the line-solver change; the kit already has both station halves as separate pieces.
