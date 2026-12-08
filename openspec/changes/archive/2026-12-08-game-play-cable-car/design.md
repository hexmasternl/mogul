# Design

## Context

See proposal.md for the why. The game has three cable lift families in `Mogul.Simulation/Lifts/` (`Tow/`, `Chair/`, `Detachable/`) on a shared `Cable/` core (`CableLoopPath`, `CableDrive`, `CableLiftLine`), all of them **continuous loops**: many carriers at a fixed spacing, capacity from the carrier interval. Only tow lifts can be built in the game (`TowLiftBuildTool`, `TowLineSolver`, `BuildTowLiftCommand`); chair and detachable lifts exist in sandboxes. `LiftRegistry` holds the built lifts and is the occupancy new lines are checked against. Visitors ride through `ResortNetwork` (`NetworkLift` with entrance, exit, capacity and speed) and `VisitorSystem.Agents`, which boards riders from the queue front at the lift's capacity per hour. Prices live in `DefaultPrices` (`LiftPrice(station, perMetre, runningPerHour)`), wear in `LiftWearTable`, saves in `Simulation/Saving` with a `SaveFormat.Current` version.

A cable car differs in kind: two cabins, **reversible** motion, a long dwell, a free-hanging track rope with large sag, few towers and a top station on rock. It cannot reuse the loop and carrier ring; it can reuse the station preview, step bar, price quote, occupancy and network plumbing.

In-flight changes that touch the same places: `game-play-gondola-lift` (#38, also modifies the lift type choice, `build-costs`, `object-details-panel`), `game-play-lift-queues` (#40, queue area and wait time), `game-research-tree` / `game-play-research-panel` (#34, #35: research ids, the lock card), `game-play-milestones` (#37: reads the summit query), `game-play-area-unlocks` (#36: locked-area check for lines).

## Goals / Non-Goals

**Goals:**
- A cable car simulation that is exact and repeatable: cabin position is a closed-form function of the time within the trip cycle.
- A line solver that finds the fewest towers (0–3) quickly enough for a live preview at interactive rates.
- Batched boarding that fits the existing visitor queue without rewriting it.
- One summit rule that works for every lift type.

**Non-Goals:**
- A generic "reversible lift" core for the funicular. The funicular can extract one from this code later.
- Physical rope simulation (catenary under changing load). A fixed parabolic sag is enough for the game.
- Cabin interiors beyond standing points, rider animation beyond standing.

## Decisions

### 1. Catalogue and ids

`CableCarCatalogue` in `Lifts/CableCar/` with three `CableCarType`s, ids `lift.cablecar.80`, `lift.cablecar.100`, `lift.cablecar.150` (following `lift.detachable.quad`), and the shared constants: max speed 12 m/s, acceleration 0.5 m/s², dwell 120 s, length 1,000–3,500 m, gradient 60°, towers 0–3, span 2,500 m, tower heights 15–60 m / 5 m, comfort 85, exposure 0.1, wind limit 80 km/h, up only, research id `research.lifts.cable-car` (the planned node in `game-research-tree`; if that change uses a different id format, this one follows it). A single `CableCarType` with a cabin-size field is preferred over three classes; the three entries exist so the price list, saves and type choice stay keyed by type id like every other lift.

*Alternative:* one type with a cabin size picked in a separate control. Rejected: every other system (prices, research, saves, type choice) is keyed by type id.

### 2. Trip motion as a closed-form profile

`CableCarProfile` computes, for a cabin path length `L`, speed `v` and acceleration `a`: `t_acc = v / a`, `d_acc = v² / 2a`; if `2·d_acc > L` the profile is triangular with peak `sqrt(a·L)`. Travel time `T = 2·t_acc + (L − 2·d_acc) / v`; trip time `T + dwell`; capacity `cabin × 3600 / (T + dwell)`. Position along the path, `s(t)`, is piecewise (accelerate, cruise, decelerate). The running state stores only the **phase** (travelling up-for-cabin-A, dwelling, travelling down-for-cabin-A), the time within the phase, the speed of the current trip and a stop/start ramp. Each simulation step advances time; positions are evaluated from the profile, so 30 vs 144 Hz give the same positions.

Stopping uses a separate ramp at 1.0 m/s² that integrates position from the current speed; on restart the trip resumes with a recomputed profile for the remaining distance (accelerate to `v`, cruise, decelerate). Speed changes are latched at the start of the next trip, which keeps the closed form valid.

*Alternative:* integrate velocity every step. Rejected: drifts with step size and makes the "stop exactly at the platform" requirement fragile.

### 3. Cabin path and the line solver

The line is a straight plan line with supports at distance `d_i` (stations at 0 and `L_plan`, towers between). Between neighbouring supports the cabin path is the chord between saddle points minus a parabola with mid-span depth `0.04 × span` (cabin floor height; the carriage and hanger sit 6 m above it). Station saddles are at platform height + hanger; tower saddles at ground + tower height.

`CableCarLineSolver` (pure, deterministic):
1. Run the station, length, ground and obstacle checks (reuse `TowLineSolver`'s map, ground sampling and obstacle queries through `ITowTerrain`, generalised into a shared `ILiftTerrain` if needed).
2. Sample the ground and tree crowns every 5 m along both tracks.
3. Try 0 towers. If clearance, span or gradient fails, try 1 tower at each candidate position (every 25 m, at least 100 m from stations) with the lowest height that passes; then 2, then 3, scanning candidates greedily: place the next tower at the worst clearance violation of the current best layout, then refine each tower ±100 m in 25 m steps. Pick the layout with the fewest towers that passes; among equals, the lowest total height, then the earliest positions. If none passes, return the layout with the fewest failing checks.
4. Player-adjusted layouts skip the search and only choose heights (lowest passing height per tower, scanning 15–60 m).

Budget: a 3,500 m line has about 140 candidate positions, 10 heights and 700 samples per clearance check, which is fine for 0 and 1 tower but too slow for a live preview with 2–3 towers. The solver therefore runs on the main thread only for the 0- and 1-tower cases and moves the 2–3 tower search to a background job with the preview showing "Finding towers…" until done; the result is cached per (base, top) pair. Edit-mode tests pin the outputs.

*Alternative:* let the player place every tower by hand. Rejected: most cable cars need 0–1 towers, and the tow tool set the precedent that the game proposes the line.

### 4. Corridor, clearing and crossings

Occupancy rects: the two station footprints (base 30 × 18 m, top 24 × 16 m), tower footprints (10 × 10 m) and the two approach corridors (60 m × (12 + 2 × 8) m). Only these go into `LiftRegistry.Occupied`. Trees and rocks inside them are cleared; rocks are included in the station price (no separate rock price, so `build-costs` is unchanged). Crossing checks against other lifts sample the other lift's cable height at the crossing point (all lift lines expose a height-at-distance function) and compare with the cable car's cabin bottom.

### 5. Riders in cabin loads

`VisitorSystem` boards at a rate today. A cable car instead exposes a **boarding window**: when the base-side cabin enters its dwell, the system boards from the queue front, in order, keeping groups whole, until the cabin is full or the next group does not fit. Riders are attached to the cabin id; their position follows the cabin; at the top dwell they are released at the exit. The `NetworkLift` gets the cable car's capacity and an effective speed (`path length / travel time`) so routing and wait-time estimates keep working unchanged. If `game-play-lift-queues` lands first, boarding uses its queue positions; the batching rule stays the same.

### 6. Summit rule

`SummitStations` (in `Simulation/Lifts/`) evaluates every lift's top exit height against `MapAltitude.SummitBand = 2,600 m` (new constant next to the existing summit 2,800 m). It raises `FirstSummitLiftBuilt` once per game; a saved flag `SummitReached` prevents a second raise after loading. The Summit view mark is a derived set recomputed on lift and food-and-drink build/remove events; not saved, derived on load. Distance: shortest horizontal distance from the restaurant footprint rectangle to the station exit point, ≤ 200 m.

### 7. Build tool

`CableCarBuildTool` in `Mogul.Tools/Lifts/` reuses the tow tool's station preview, drag rules, step bar and price quote. States: `Base → Top ⇄ Towers → Confirm`. Tower handles are world-space markers with a screen-space hit area of at least 44 × 44 reference pixels. The type choice (`tow-lift-build-tool` delta) is extended to list cable cars and locked types; whichever of this change and `game-play-gondola-lift` lands second merges both lists and both lock captions into one ("Requires research: …", the `research-locks` wording).

*Build order.* The visible order the player experiences is base → top → (optional) towers, but the line is always presented and built as base → towers → end, as the tow lift tool already does. Recorded as an open question in the proposal.

### 8. Prices, wear and running cost

`DefaultPrices`: `lift.cablecar.80` = `LiftPrice(6_000_000, 6_000, 1_200)`, `.100` = `LiftPrice(7_000_000, 6_500, 1_400)`, `.150` = `LiftPrice(9_000_000, 7_500, 1_800)`. A 2,500 m Cable car 100 costs about Tl 30.3 million, more than the longest (3,000 m) detachable Eight at Tl 24 million, in line with the ordering in `docs/lifts.md` §9. `LiftWearTable`: 1.0 % per running hour (between fixed-grip and detachable). These are balancing starting values.

### 9. Models

Blender sources in `art/blender/lifts/cablecar/` built through the Blender MCP server with saved `build_*.py` scripts and the shared `mogul_blender.py` helpers, as for the detachable kit. The top-station plinth is a separate mesh generated in Unity from the terrain under the footprint (a skirt from the platform down to the ground samples), because its shape depends on the site. Towers: one lattice kit stacked in 5 m sections with one crossarm. Cabins: one mesh per size with doors as separate submeshes for the open/closed pose, standing-point empties, the glass on `MogulCoverGlass`. Ropes: generated tube meshes along the cabin path, `MogulCable`.

### 10. Saving

`CableCarSnapshot`: type id, stations, towers (distance, height), line speed, next-trip speed, running flag, phase, time in phase, stop ramp state, and per cabin the rider visitor ids. `SaveFormat.Current` goes up one version; older saves have no cable cars. Whichever in-flight change lands later takes the next free version.

## Risks / Trade-offs

- [The tower search is too slow for a live preview on long lines] → 0/1-tower cases on the main thread, 2–3 in a background job with a "Finding towers…" state; results cached per station pair.
- [Fixed 4 % sag looks wrong on short, steep spans] → Sag is measured from the chord, so steep spans still hang naturally; tune the factor in the sandbox before export.
- [Batched boarding conflicts with the lift-queues change] → The batching rule only decides *who* boards *when*; queue positions and wait times stay owned by #40.
- [Two changes edit the lift type choice] → Called out in the proposal; the second to land merges.
- [Summit stations at 2,600 m may be reachable by chairlifts on the base map] → Intended: the goal is "a lift to the summit"; the cable car is simply the lift that can reach the top over rock.
- [A big cabin at short length gives 2,000+ p/h, above `docs/lifts.md`'s 1,200] → Accepted: capacity is meant to depend on length; the doc's range is updated to show the formula's spread, and prices make short cable cars poor value.

## Migration Plan

Additive. A new save format version; older saves load with no cable cars and `SummitReached = false`, computed from the loaded lifts.

## Open Questions

- Exact research cost and prerequisites of the Cable car node (owned by `game-research-tree`).
- How much the Summit view mark is worth to visitors or resort value (a later appeal change).
- Whether the cabin colour should be player-chosen like the gondola's; this change uses one palette colour.
