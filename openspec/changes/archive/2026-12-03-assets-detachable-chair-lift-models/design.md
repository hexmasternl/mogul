# Design

## Context

There is still no lift code: `Mogul.Simulation/Lifts/` and `Mogul.Presentation/Lifts/` hold only `.gitkeep`. Two in-progress changes design the lift core this change builds on:

- `assets-tow-lifts`: line frame, `Mogul/Cable` ribbon shader, minimal `GameSession`/`SimulationRunner`, carriers drawn with `Graphics.RenderMeshInstanced`.
- `assets-chair-lift-elements` (fixed-grip): the shared `Lifts/Cable/` core (`CableLoopPath`, `CableDrive` with the 0.5 m/s² ramp, `CarrierRing`), `CarrierLiftFigures`, the line record shape (`ChairLiftLine`), the stackable tower kit (`Tower_Foundation`, 1 m `Tower_MastSegment` with ladder rungs, per-type heads) and the one-pendulum-per-lift swing.

On the content side, `art/blender/mogul_blender.py` fixes the Blender conventions: 1 unit = 1 m, the single `MogulPalette` material over `MogulPalette.png` (8 × 8 swatches, faces coloured by UV), `<Asset>_LOD<n>` objects under one empty, FBX Y-up into `game/Assets/Mogul/Content/Models/`. `Mogul/SnowLit` exists in `Presentation/Shaders/`. Constraints from `docs/engine.md`: deterministic plain-C# simulation with its own fixed step (§6), GPU instancing for carriers (§7), render budgets (§10). Requirements are in this change's three specs.

What is new compared to fixed-grip: chairs do not move with the cable everywhere. In the stations they run on a rail at a fifth of the line speed, so carrier spacing is no longer one number, and the motion must stay deterministic and free of overtaking whatever the speed history.

## Goals / Non-Goals

**Goals:**
- Model detaching with one mapping from "cable time" to position, so the fixed-grip `CarrierRing` and `CableDrive` can be reused unchanged and chairs can never bunch into each other or overtake.
- One Blender kit for three types, both terminals, every tower height and all bar/cover poses.
- Comfort and exposure values exposed as plain data, ready for the later visitor and reputation changes.

**Non-Goals:**
- Station launch timing logic of real lifts (chairs held back, launched on a clock): the mapping below gives the same visible result without it.
- Adding or removing chairs, chair garages, heated seats, cover price and upkeep.
- Riders reading the weather to decide on the cover: the "wants cover" flag is set by whoever seats riders.

## Decisions

### 1. Catalogue

`Mogul.Simulation/Lifts/Detachable/DetachableLiftType` (readonly struct: `Id`, `DisplayName`, `Seats`, `MaxSpeed`, `MinSpeed`, `StationSpeedFactor`, `NominalSpacing`, `Gauge`, `MinLength`, `MaxLength`, `MaxGradientDeg`, `MaxSpan`, `ComfortOpen`, `ComfortCovered`, `CoveredExposure`) and `DetachableLiftCatalogue.All` / `Get(id)`. Pinned ids: `lift.detachable.quad`, `lift.detachable.six`, `lift.detachable.eight`. Values as in `specs/detachable-lift-catalogue`; `MinSpeed` 1.0 m/s, `StationSpeedFactor` 0.2.

Spacings are 5.0 m/s × 6.0, 7.2 and 8.0 s, giving 2,400 / 3,000 / 3,600 p/h, the ends and middle of lifts.md's 2,400–3,600 range; 7.2 s for the Six matches the lifts.md §3 example. Gauges leave ≥ 2.0 m between passing chairs at the widest seat (5.6 − 2.5, 6.2 − 3.6, 6.8 − 4.8), so covered chairs (hood ≤ 0.1 m wider than the seat) still clear the 1.5 m minimum while swinging.

Comfort 60 / 80 and exposure 0.3 are first guesses for balancing; the later visitor change reads them and may tune them. They are per type so a later "heated seats" upgrade can add to them.

*Alternative:* one detachable type with a seats option. Rejected for the same reason as fixed-grip: each size gets its own id, capacity and research slot.

### 2. Station track: a speed factor along the carrier path

`DetachableTrack` wraps the fixed-grip `CableLoopPath` and adds a **carrier path**: identical to the cable on the line, and in each terminal a rail that leaves the cable at the detach point, follows the turnaround and rejoins at the attach point. Every point of the carrier path has a speed factor `f(x)`: 1 on the cable, 0.2 in the slow zones and turnaround, and in between a profile with constant deceleration at full line speed (`f² ` linear in distance, so 5.0 → 1.0 m/s over 12 m is 1.0 m/s²).

Chairs live in **virtual coordinates** `u`, where `du = dx / f(x)`. The fixed-grip `CableDrive` advances one offset at the line speed; `CarrierRing` spaces chairs evenly in `u`; a precomputed table `x(u)` (0.05 m steps, monotonic) gives each chair's real position. Consequences, all by construction:
- On the cable `f = 1`, so chairs are evenly spaced there; in the slow zone they are `0.2 ×` spacing apart (6 m for a Quad); they can never overtake because `x(u)` is monotonic.
- Station speed is always line speed × `f`, so it scales with the line speed (spec "Station speed follows the line speed") and stopping stops every chair at once.
- The interval at the load line is spacing / line speed, so capacity is unchanged by the stations.
- Ride time = (u_unload − u_load) / speed. With the station layout below, this is (L + 28 m) / v for an up side of length L: 1,500 m Six at 5.0 → 305.6 s, at 2.5 → 611.2 s.
- Chair count = floor(virtual loop / nominal spacing). Virtual loop = 2 (L + 48) + 2 × π r / 0.2 for sides of length L and turnaround radius r = gauge / 2; a 1,000 m Quad → 2,184 m → 72 chairs, 30.33 m apart.

**Station layout** (per terminal, measured along the up or down side from the wheel tangent point): slow zone 0–4 m (`f = 0.2`; load line at 2 m at the base, unloading point at 2 m from the top tangent), acceleration or deceleration zone 4–16 m, attach or detach point at 16 m. The turnaround follows the bullwheel at radius gauge / 2 at `f = 0.2`, so the rail meets the cable exactly at both ends. Rail height in the slow zone puts the seat 0.5 m above the loading zone; the grip-to-seat distance is 2.9 m on every chair (taller chairs than fixed-grip), so the cable at the attach point and the rail in the slow zone are at 3.4 m above the station ground and the rail is level from attach point to turnaround.

*Alternative:* station speed fixed at 1.0 m/s whatever the line speed, chairs held and launched on a clock. Rejected: needs queuing logic in the stations, can bunch or leave gaps after a speed change, and is harder to keep deterministic. The proportional profile matches older real lifts whose conveyor is geared to the bullwheel. The cost is a slow loading speed on a slowed lift (0.2 m/s at 1.0 m/s), which is still easy for riders.

### 3. Line record

`DetachableLiftLine` has the fixed-grip `ChairLiftLine` shape (type id, base and top ground, towers with distance, height and head) with heights 6–25 m. If the fixed-grip change is implemented first, both use one shared `CableLiftLine` record with a type id and a height range from the catalogue; otherwise this change creates `CableLiftLine` and the fixed-grip change adopts it. Sag 1.5% of span; head-vs-bend debug check as for fixed-grip.

### 4. Running lift and poses

`DetachableLift` (class): type, line, track, `CarrierRing`, `byte[] Riders`, `bool[] WantsCover`, `bool HasCovers`. `DetachableLiftState` = `CableDrive` (clamp [1.0, 5.0]). `DetachableLiftSystem.Step(0.1 s)` steps the drive and clears riders crossing the unloading point. `SetRiders(i, n, wantsCover = true)` only for chairs on the up side between load line and unloading point. `SetCovers(bool)` flips `HasCovers`; for chairs with riders at that moment `WantsCover` is cleared so their covers stay open until they unload.

Poses are derived, never stored, from the chair's real position `x`:
- Bar: down when riders and `load + 10 m ≤ x < unload − 30 m`.
- Cover (only if `HasCovers`): up side closed when riders, `WantsCover`, and `load + 20 m ≤ x < unload − 40 m`; down side closed from the top attach point to the base detach point; open elsewhere.
- `Comfort` = `HasCovers ? ComfortCovered : ComfortOpen`; `ExposureOf(i)` = 0.3 when the cover is closed, else 1.0.

### 5. Swing (presentation only)

Reuses the fixed-grip one-pendulum-per-lift model (L = 2.9 m), driven by the cable acceleration. A per-chair weight blends the swing angle to 0 over the 16 m between the detach point and the wheel tangent (and back), so chairs on the rail hang still and nothing snaps at the attach point. Never touches the simulation.

### 6. Blender kit

`art/blender/lifts/detachable/detachable_lifts.blend` (LFS), built through the Blender MCP server by saved `build_*.py` scripts that import `mogul_blender.py`.

- **Terminal, shared pieces:** concrete platform, operator cabin (timber cladding, pitched roof, window), machine room with motor and gearbox, tensioning carriage on rails, loading zone with painted load line and side fences, unloading ramp.
- **Terminal, per type:** `Terminal_{Type}`: steel frame, the rail as a U round the bullwheel (16 m straights each side + turnaround at gauge / 2), conveyor tyres every 1.2 m along the rail (instanced in Blender, one merged mesh), the bullwheel as a separate child so it turns, a low-pitched roof over the whole rail on `Mogul/SnowLit`. Prefabs `Detachable_{Type}_Base` and `Detachable_{Type}_Top`.
- **Towers:** reuse `Tower_Foundation` and `Tower_MastSegment` from the fixed-grip kit (built here as designed there if it does not exist yet, same file conventions) with a larger-diameter mast variant `Tower_MastSegment_L`; new heads `Tower_Head_{Type}_{Support|Compression}` with sheaves at ±gauge / 2.
- **Chairs:** per type six complete meshes, so instancing needs no bones: `Chair_{Type}_BarUp`, `_BarDown`, `_BarUp_CoverOpen`, `_BarDown_CoverOpen`, `_BarDown_CoverClosed`, `_BarUp_CoverClosed` (empty chairs on the way down). The cover is a separate submesh on the cover material. Sitting points as empties exported to a `DetachableLiftModelInfo` asset (sitting points, grip-to-seat 2.9 m, seat width).
- **LODs:** LOD1 ≤ 30% of LOD0. Authoring targets below the spec caps: terminal ≤ 9,000; 25 m tower ≤ 1,100; chairs ≤ 290 / 360 / 430 open, ≤ 400 / 500 / 610 covered. Worst case 3,000 m covered Eight: 2 × 9,000 + ~22 towers × 1,100 + 155 chairs × 610 + cable ~3,000 ≈ 140,000 (cap 160,000). In play most chairs are past the 150 m LOD switch.
- **Materials:** `MogulPalette` atlas; roofs on `Mogul/SnowLit`; covers on one new shared material `MogulCoverGlass.mat` (URP Lit, transparent, tinted smoked orange, low smoothness, no shadows cast), the only addition to the one-material convention, documented in `mogul_blender.py`. Swatches added if missing: detachable steel (distinct from fixed-grip and tow colours), seat padding, conveyor tyre black, terminal cladding.
- **Export:** `game/Assets/Mogul/Content/Models/Lifts/Detachable/Detachable_{Part}.fbx`. Terminal pivot: bullwheel axis on the ground, +Z up the line, +X towards the up cable. Tower pivot: mast axis on the ground. Chair pivot: grip point, hanging along −Y, facing +Z.

*Alternative:* animate the cover and bar with bones per instance. Rejected: needs skinned instancing for ~150 chairs per lift; discrete poses are enough at game distance and match the fixed-grip approach.

### 7. Presentation

`Mogul.Presentation/Lifts/Detachable/DetachableLiftView` builds from a `DetachableLift`:
- Terminal prefabs at the line ends; bullwheels turn by `offset / radius`; conveyor tyres are not animated individually but share a scrolling UV on their tread swatch, scaled by line speed.
- Towers merged per lift into one mesh per LOD (fixed-grip approach).
- Cable: shared ribbon builder and `Mogul/Cable`.
- Chairs: `Graphics.RenderMeshInstanced` in buckets of pose × LOD (150 m switch); matrices from `track.Evaluate(x(u))`, yaw from the horizontal tangent, plumb hang, swing about the grip X axis weighted as in §5. Buffers filled in a Burst job. The cover submesh draws in the transparent queue in the same bucket.

### 8. Sandbox

`game/Assets/Mogul/Content/Scenes/Dev/DetachableLiftSandbox.unity`: a base-map slice, dev free camera, three `DetachableLiftLineAsset`s (Quad ~1,000 m, Six ~1,500 m with a compression tower over a dip and covers fitted, Eight ~3,000 m), and a UI Toolkit dev panel with 44 px buttons: Start, Stop, speed − / +, "Seat riders on next chair", "Seat riders (no cover)", "Covers on/off". An edit-mode test checks every chair seat is ≥ 1 m above the terrain outside the terminals, standing in for the missing solver.

### 9. Docs

`docs/lifts.md` §2 detachable row → "Detachable Quad, Six, Eight | 4–8 seats | 5 m/s | 6–8 s | 2,400–3,600 p/h | 800–3,000 m | 45° | up to 300 m"; the description adds the 1/5 station speed, chairs bunching in the terminal, and covers that riders close on the way up and that raise comfort. §3 "Speed setting": detachable station speed is one fifth of the line speed (walking pace at full speed).

### 10. Verification

- Edit-mode: catalogue values and ids; speed tiers vs fixed-grip and tow; figures (6.0 / 7.2 / 8.0 s; 2,400 / 3,000 / 3,600 p/h; Six at 3.0 → 1,800; ride time 305.6 / 611.2 s); track: `x(u)` monotonic, continuous position and speed at detach/attach (< 1 mm, < 1 cm/s step), max deceleration ≤ 1.0 m/s² at 5.0, slow-zone speed 1.0 / 0.6 m/s; 1,000 m Quad → 72 chairs; Quad wheel 17.05 rpm; stop ≥ 10 s with station chairs stopping together; clamp 1.0–5.0; bar and cover poses by position, riders, `WantsCover`, `HasCovers`, mid-ride fitting; comfort and exposure; 30 vs 144 Hz within 1 cm.
- Editor asset tests: every part and pose per type; bullwheel = gauge ±1 cm; rail meets the cable line at attach/detach ±1 cm; seat widths; 4 / 6 / 8 sitting points; seat 0.45–0.55 m above the loading zone; triangle caps per part and LOD; only the four allowed materials.
- Play-mode: sandbox lines present; covered Eight 3,000 m ≤ 160,000 triangles at full detail; one draw call per non-empty bucket; chairs on the rail do not swing.
- Review: `look` renders before export and sandbox screenshots from the default camera distance.

## Risks / Trade-offs

- [Fixed-grip and tow core not implemented when this is applied] → First task checks; this change creates `Lifts/Cable/`, the cable shader and the tower kit exactly as those designs describe, so they adopt them unchanged.
- [Proportional station speed is slow on a slowed lift] → Minimum line speed 1.0 m/s keeps loading at ≥ 0.2 m/s; a later change can switch to launch timing behind the same `x(u)` interface if players notice.
- [Transparent covers on ~150 instances cost overdraw] → One thin submesh, no shadows, alpha only on the cover; profile in the sandbox against the 2 ms carrier budget.
- [Six chair meshes per type add draw buckets] → Empty buckets are skipped; at most four poses are visible on one lift at a time.
- [Comfort numbers are arbitrary] → Kept as catalogue data, tuned by the visitor change; the spec only fixes covered > open.

## Migration Plan

No saves or lifts exist. Rollback: delete `Lifts/Detachable/` in Simulation and Presentation, the detachable content folders, `MogulCoverGlass.mat`, the sandbox scene and the Blender file, and revert the lifts.md edits. Shared core, cable shader and tower kit stay if other lifts use them.

## Open Questions

- Exact cover tint (smoked orange vs blue) and the detachable steel colour are settled in the Blender review; they only change the material and swatches.
- Whether the drive terminal should sometimes be at the top is left to the line-solver change, as for fixed-grip.
