# Design

## Context

See proposal.md for the motivation. What exists today:

- `play-area-bounds` (`Simulation/Viewing/PlayArea.cs`): named map areas with outlines and a revealed set; `game-play-area-unlocks` moves the revealed set into the session.
- `slope-network` (`Simulation/Slopes`): built slopes with a centre line, outline and colour from the steepest 30 m stretch. Slopes have no name, are not selectable and have no details panel.
- `lift-condition` and `object-details-panel`: lifts stop only when broken down or closed for safety, with a smooth stop and start; the lift panel shows condition and status.
- `visitor-movement` (`Simulation/Visitors/ResortNetwork.cs`): visitors plan the next lift and slope at each decision point over a network built from slopes and lifts; stuck visitors are handled there.
- `Ledger` books expenses (`Book`), `RunningCosts` books hourly; `Reputation` updates nightly towards a target.
- `game-play-weather` (#43, open change) adds the weather service (temperature, wind, snowfall by height and hour, saved seed) and the weather panel behind the weather pill. `game-play-snowmaking` (#42, open change) adds a thin-snow closure to `ResortNetwork`.

## Goals / Non-Goals

**Goals:**
- One closure model for slopes and lifts that avalanche rules, the player and later systems (thin snow, wind holds) share.
- A deterministic, testable danger rating driven only by weather history and the calendar.
- Keep all new rules in one simulation module, with UI and presentation reading from it.

**Non-Goals:**
- Staff, vehicles or animations for the control team; visible avalanches.
- Per-cell snowpack or slab simulation; the area rating is a coarse daily number.
- A general overlay framework (#59).

## Decisions

### 1. Apply after `game-play-weather`
The rating reads new snow, wind and temperature at a height and hour. These exist only once the weather service lands. The change reads them through a small `IAvalancheWeather` interface (new snow over the last N hours at a height, max mean wind over the last 24 h at a height, max temperature over the last 24 h at a height), implemented by an adapter over the weather service. Tests use a scripted implementation.
*Alternative:* a placeholder weather source like snowmaking's temperature placeholder. Rejected: the issue lists the weather service as a prerequisite and the weather panel is needed for the danger display anyway.

The weather service keeps no history. The adapter keeps a rolling 72-hour buffer of hourly samples at each revealed area's top height, filled on every hourly weather step (including the night fast-forward) and saved with the avalanche state, so a reload rates the next morning the same way.

### 2. Area of a slope or lift = area of its highest point
Areas may overlap; the highest point is where avalanche terrain is. Ties pick the first area in reveal order. Computed with exposure and cached.

### 3. Exposure from a terrain scan, cached
For each slope (centre line samples every 10 m) and lift (stations and line samples every 10 m), scan height-field cells within 50 m and test the steepness of each cell against 30°. The result (exposed or not) and the area id are cached per slope and lift and recomputed when the slope or lift is built or changed, or a terrain edit touches its bounds. The 30° and 50 m values live in an `AvalancheTuning` asset with the rating thresholds, the incident chances, the control price and duration and the reputation penalty.

### 4. One closure set per slope and lift
A `Closures` component holds, per slope id and lift id, a set of reasons: `Player`, `AvalancheDanger`, `Avalanche`, `AvalancheControl` (snowmaking's `ThinSnow` joins the same set if that change lands first; otherwise it adds it). "Open" is "no reasons". The highest-priority reason gives the status text. Each rule only adds or removes its own reason, so auto-close can never clear a player closure and vice versa.
*Alternative:* one `IsOpen` flag. Rejected: auto-close reopening a player-closed slope is exactly the bug the issue warns about.

The player cannot clear `Avalanche` or `AvalancheControl`; Open is disabled while they are present. `AvalancheDanger` is cleared by the player's Open (after the danger confirmation) as well as by auto-close.

### 5. Lifts wind down through the existing stop
Closing sets a "no boarding" flag the lift operation already has for the end of day (queue closes, last rider reaches the top, smooth stop). The lift's state machine gets a `Closed` state next to `BrokenDown` and `ClosedForSafety`; condition states win when both apply. Wear is already tied to the cable running, so a stopped lift does not wear.

### 6. Visitors read open state from the network
`ResortNetwork` edges for lifts and slopes carry an "open" flag read from `Closures` when a visitor plans. A change in `Closures` raises `Changed`; visitors queued at a lift that closed are told to re-plan, the same path used when a lift breaks down. Skiers on a slope finish it because the check happens only at decision points.

### 7. Daily order of events at 06:00
In one step at 06:00: (1) rate each revealed area; (2) drop `controlled` where the new level is above the level it was controlled at; (3) apply auto-close and auto-reopen; (4) raise the warning notification. This runs before visitor arrivals at 06:00 so the day starts with the right closures.

### 8. Incidents on the hourly tick, seeded
Each game hour inside lift opening hours, every open exposed slope and lift with effective danger ≥ 4 rolls against its chance with the session's seeded random stream, so a replay of a save gives the same incidents. Caught visitors are those on the slope, riding or queueing for the lift; they get the lowest day rating and switch to "go home". Reputation gets a one-off `ApplyPenalty(5)` that clamps at 0; the nightly update continues from there.

### 9. Control queue as a simple job list
`AvalancheControl` holds an ordered list of jobs (target kind and id) and the running job's remaining minutes, advanced on the simulation tick. Starting a job books Tl 4,000 through `Ledger.Book` with an "Avalanche control" label and adds the `AvalancheControl` closure reason. Finishing removes it, clears `Avalanche` and `AvalancheDanger`, marks the target controlled with the area's current level, and raises the info notification. A demolished slope or lift drops its job.

### 10. Slope selection and panel
`WorldSelectionHub` gets a slope hit test (ray to terrain, point inside a slope outline, nearest slope wins) that is skipped while a build tool is active. Slopes get the display name "Slope <id>". The slope panel reuses the details panel layout (`UI/Details`). Its selection mark is the outline drawn thicker with a dashed edge, so it does not rely on colour.

### 11. UI pieces
- Weather panel: an "Avalanche danger" section (rows "<area>: <n> <word>", the auto-close toggle, the overlay toggle), all from the design system's panel styles.
- Overlay: a projector over the terrain shading each revealed area with the level colour at low opacity, with a world-space label "<n>" at the area's centre, plus a small badge with the effective danger above every exposed slope and lift. It is a standalone toggle until #59 provides an overlay manager.
- Confirmations use the existing confirm dialog used by demolish.

### 12. Saving
New snapshot sections: avalanche (area levels and previous levels, weather history buffer, controlled targets with their level, job queue and running minutes, auto-close) and closures (reasons per slope and lift). `SaveFormat.Current` goes up by one to the next free version at apply time; the migration fills level 1 everywhere, auto-close on, empty history, no jobs and no closures.

## Risks / Trade-offs

- [Several open changes (#42, #43, #40, #59) touch the same files] → closure reasons, weather adapter and overlay are kept behind small interfaces; whichever lands later adapts. The lift-panel requirements are added, not modified, to avoid clashing with `game-play-lift-queues`.
- [Exposure scan may be slow for long lifts on a large height field] → sample every 10 m, test cells only within the 50 m band, cache per slope and lift.
- [Auto-close on by default may hide the system from players] → the morning warning still names closed terrain; the panel line says why.
- [An incident's harshness (visitors go home, −5 reputation) is a guess] → all numbers are in `AvalancheTuning`.
- [Weather history buffer grows saves] → 72 hourly samples × 4 values × at most 6 areas is small.

## Migration Plan

Save format goes up by one with a migration as in Decision 12. No rollback beyond the usual: an older build can't load the newer save, as with every format bump.

## Open Questions

- Should avalanche control become a ski patrol job once #54 exists (staff, travel time, patrol hut)? The job queue is built so that a patrol member can later claim jobs instead of the abstract team.
- Should clearing forest raise exposure (`docs/slopes.md`)? It would change only the exposure scan.
- Should a conditions policy refund visitors when much terrain is closed (`docs/financial.md`)?
