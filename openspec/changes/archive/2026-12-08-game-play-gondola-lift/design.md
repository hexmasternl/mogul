# Design

## Context

Lifts so far: tow lifts (buildable through `TowLiftBuildTool`), fixed-grip chairlifts and detachable chairlifts (simulated and drawn, set up in sandboxes; no build tool yet). The detachable work (`Lifts/Detachable/`) already has the hard parts a gondola needs: a cable loop on the shared `Lifts/Cable/` core, a station track where carriers detach, slow on a conveyor, turn and re-attach, a speed profile that keeps the interval at the load line constant, and a line designer that raises towers until the carriers clear the ground. `LiftRegistry`, `LiftWearTable`, `DefaultPrices`, the save snapshot and visitor routing know the lift types by name.

The gondola differs from a detachable chairlift in five ways: enclosed cabins with doors, a much lower station speed (walk-in boarding), an optional mid-station the cabins run through, riders in both directions, and a build tool where the player places towers. This design reuses the detachable track where it fits and adds what differs.

## Goals / Non-Goals

**Goals**
- Two gondola types as catalogue data, behaviour on a given line, models, and a build flow base → towers → end station with an optional mid-station.
- Gondolas take part in the economy (price, running cost), maintenance (wear), speed control, saving and visitor routing (both ways).
- A research lock hook that the research system can switch on later.

**Non-Goals**
- Wind closures (weather #43), queues and queue-time feedback (#40), non-skier visitors, angle stations, several mid-stations, cabin garage and changing the cabin count, cable car (#39).
- A tower step for chairlifts. The gondola tool is written so a later chairlift build tool can reuse its tower step, but this change does not add one.

## Decisions

### 1. Catalogue

`GondolaLiftCatalogue` with `Gondola8` and `Gondola10` (stable ids `gondola-8`, `gondola-10`). Values from `specs/gondola-catalogue`. Station speed is line speed ÷ 20 (0.3 m/s at 6 m/s). Section limits are checked per section; total length separately. Each type carries `ResearchId` (`lift.gondola-8`, `lift.gondola-10`) and `RidesBothWays = true`. An `ILiftUnlocks` query answers "is this type unlocked"; the default implementation returns true for everything until the research system replaces it.

*Alternative:* one gondola type with a seat option. Rejected: prices, unlocks and the type choice all key on catalogue ids, as for the detachable Quad/Six/Eight.

### 2. Track with a mid-station

The gondola loop is the detachable loop with an extra kind of station segment: a **through station**. On each side the cabin detaches, decelerates to station speed, runs a straight rail past the platform and accelerates back onto the same side. The end stations keep the detachable turnaround. The track is built from a list of station positions along the line (2 or 3), so the speed profile and cabin spacing code in `DetachableTrack` is generalised rather than copied: it takes a sequence of station segments instead of exactly two. Detachable lifts keep their behaviour (covered by their existing tests).

The cable runs through the mid-station as one loop: the drive stays at the base, the return at the top. Two separate loops (a real-world option) were rejected: they double the stations' logic and add nothing a player sees.

### 3. Doors and riders

Door pose is a function of the cabin's position on the station rail (closed → open after deceleration, open → closed before acceleration), like the detachable bar and cover poses. Riders are stored per cabin as a list of (visitor, destination station). Boarding is possible on both sides of the boarding zone of every station the cabin passes; unloading happens in the unloading zone of the destination station. Capacity is per direction.

### 4. Build tool

`GondolaBuildTool` shares the type choice, step bar, preview rendering and Confirm/Back/Cancel handling with `TowLiftBuildTool` (extracted into a small shared base where needed). Steps:

1. **Base station**: preview with a rotate control; the facing sets the initial line direction suggestion.
2. **Towers**: the first confirmed tower fixes the line's heading; later points are projected onto that line and must be further along it. Each tower's height and head come from the line designer's clearance rule (cabin floor at least 2 m above the ground outside the stations, raised in 1 m steps, 8–40 m). "Mid-station here" places the through station instead of a tower. Undo removes the last support.
3. **End station**: projected onto the line beyond the last support. The full-line checker runs live. "Fill in towers" runs the line designer over the spans that fail (too long or too low) and adds the fewest towers that fix them.

Validation reuses the shared checks (gradient, span, clearance, obstacles, trees, crossings, play area) with gondola limits, plus the section-length check. Messages use the same wording as `docs/lifts.md` §4.

*Alternative:* the tow-lift flow (place two stations, game places all towers). Rejected: the issue and `CLAUDE.md` ask for base station → support poles → end station; for tow lifts the automatic poles are an explicit exception. "Fill in towers" keeps the convenience.

### 5. Economy, wear and speed

`DefaultPrices` gets gondola entries above the detachable Eight in every column; the price list check already fails on missing ids. The lift price uses `stationCount × pricePerStation`. `LiftWearTable` adds 1.4 %/h. The detachable speed rules (running cost and wear factors) are moved behind a "speed-controllable lift" interface that both detachables and gondolas implement.

### 6. Visitor routing

The network graph gets an edge per direction between each pair of gondola stations (up edges for each later station uphill, down edges for each later station downhill). Down edges exist only for lifts with `RidesBothWays`. The "way down" check for choosing a lift accepts a down edge. Stuck detection already re-runs when the network changes; a stopped gondola removes its edges until it runs again.

### 7. Saving

`SaveSnapshot` gets a gondola list: type id, station positions and facing, mid-station position or none, towers (position along the line, height, head), running state, set speed, cabin colour index, condition and per-cabin riders. Save format goes up one version; older saves have no gondolas.

### 8. Models

Built in Blender through the MCP server like the detachable kit, sources in `art/blender/lifts/gondola/` (LFS). Cabin colour uses a per-instance palette offset in the shared atlas material so all six colours share one material (instanced drawing keeps working). Windows use one shared tinted see-through material.

## Risks / Trade-offs

- **Generalising `DetachableTrack`** could change detachable behaviour. Mitigation: the detachable edit-mode tests run unchanged; through stations are a new segment kind.
- **Player-placed towers** are more work than the tow-lift flow. Mitigation: Fill in towers, and the game picks heights.
- **Triangle budget** for long lines with many cabins (about 140 cabins on 5 km). Mitigation: LODs and instanced cabins; budget in `specs/gondola-models`.
- **Both-way riding** can let visitors reach places they cannot ski from; that is intended, but the stuck rules must treat a stopped gondola as no way down.

## Assumptions & open questions

- Station speed of line speed ÷ 20 (0.3 m/s) is a balancing guess.
- Section ≤ 3,500 m and total ≤ 5,000 m reconcile the issue (~3.5 km) with `docs/lifts.md` (1,000–5,000 m).
- One mid-station, on the straight line.
- Wind limit 80 km/h is stored only; the weather change (#43) applies closures and sets the chairlift limits below it.
- Gondolas are unlocked from the start until the research system (#34, #35) exists. Which research item unlocks them is open.
- Walking visitors and non-skiers (who would ride both ways most) are not simulated yet; skiers riding down is what this change delivers.
- Exact Taler prices are tuned during apply; only the ordering is specified.
