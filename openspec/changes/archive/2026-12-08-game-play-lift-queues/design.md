# Design

## Context

See proposal.md for the motivation. What exists today (observed in `game/Assets/Mogul`):

- `VisitorSystem.Queues` is a `SortedDictionary<int, List<int>>` of lift id → visitor ids, front first. `Join` appends, `LeaveQueue` removes, and `Board` takes riders from the front at `CapacityPerHour / 3600 × dt` using a per-lift `BoardingCredit` (with `Tuning.DefaultLiftCapacity` 600 as fallback). Queues and boarding credit are saved in `VisitorsSnapshot.Queues`.
- A queued visitor keeps `Node` = the lift's base node and is drawn by `VisitorRenderSource` at its position with the `Stand_Hold` pose, so all queued visitors stack on one point.
- Lift choice: at a `LiftBase` node the visitor joins that lift; at a zone or lift exit `ChooseOnMountain` prefers slopes and otherwise takes the shortest `Connect`/`Walk` edge to an allowed lift base. From a building or lot the nearest allowed lift base or zone is chosen by walking distance (line ~735).
- Visitors have no mood. `ResortValue` computes Lift service from capacity and comfort; the reasons table in `docs/resort-value.md` picks one text per factor.
- `LiftDetailsContent` builds labelled rows through `DetailsRows.Row` and refreshes every frame the panel is open. Notifications go through `INotificationFeed` with severity and an optional world location (Show me).

## Goals / Non-Goals

**Goals:**
- One place that owns per-lift wait statistics, readable by UI, visitors and the resort value, deterministic and saved.
- Queue positions cheap enough for 500 visitors at the frame-rate target.

**Non-Goals:**
- Per-visitor patience, mood or leaving a queue.
- Real queue geometry (fences, mazes) or blocking skiers with spilled queues.

## Decisions

### 1. `LiftQueueStats` in the simulation, updated in the visitor step

A new simulation class (`Simulation/Visitors/LiftQueueStats.cs`) keeps per lift: current wait (minutes or Stopped), peak wait today, the start time of the current ≥ 20 min spell, and a `Warned` flag; and per day: sum of waited minutes and number of boardings (today and yesterday). `VisitorSystem` updates it at the end of each step after `Board`.

- Wait now = `ceil(queue.Count / capacity × 60)`; capacity is the lift's capacity at its current line speed (the same value `Board` uses). The lift is Stopped when the maintenance/operation state says it is not carrying visitors or before `LiftOpenHour`.
- Each visitor gets a `QueuedAt` time on `Join`; `Board` adds `t − QueuedAt` to today's sum. This measures real waits for the daily average rather than estimates.
- At lift opening (`LiftOpenHour`) the day rolls: today's sums move to yesterday's, peaks reset. Rolling at lift opening, not midnight, keeps a full skiing day together.

Alternative: compute waits in the presentation layer from queue counts. Rejected because visitor choice and the resort value need the same numbers and must stay deterministic.

### 2. Queue places as a polyline of lanes

The base station's loading point and its "back" direction (away from the line, along the station's axis) define lanes: places 1.2 m apart along a lane of 10 places, lanes 1.5 m apart, snaking (boustrophedon) away from the loading point. Places beyond the type's queue-area size (tow 40, chair 60, detachable 80, in `VisitorTuning`) continue in a single line behind the entrance. A pure function `QueuePlaces.Position(liftEnds, index)` returns the place for a queue index; the simulation sets `v.Position` for queued visitors to their place each step (cheap: index lookup), and the renderer already interpolates positions so visitors shuffle forward smoothly. Terrain height comes from the existing ground sampling used for walking.

Alternative: a navmesh-like crowd. Too expensive and not needed for an ordered line.

### 3. Lift choice by cost

Where visitors currently pick the nearest allowed lift (zone/exit choice and from a building or lot), they compute `cost = travelTime + waitMinutes` with travel time from the edge length and the visitor's walking or skiing speed. Lifts at ≥ 20 min or Stopped are filtered out unless all candidates are; ties go to the shorter distance, then the lower lift id, which keeps it deterministic. The slope-first rule of `ChooseOnMountain` is unchanged: lift choice only applies where the visitor would already go to a lift.

### 4. Badge as a UI Toolkit overlay

A `LiftWaitBadges` controller in `UI/Game` creates one pooled `Button` per lift with a badge, positioned each frame by projecting the base station's position (plus a height offset) to the panel; hidden when behind the camera. The button is 44×44 reference pixels minimum, shows an icon per band and the "N min" text, uses design-system tokens (`ember` for 20+, neutral surfaces otherwise), and on click calls the same selection path as tapping the lift. Badges are refreshed from `LiftQueueStats` at most a few times per second.

Alternative: world-space 3D text. Rejected: harder to keep at a constant touch size and to theme.

### 5. Notification

`LiftQueueStats` raises the Warning through `INotificationFeed` when `t − spellStart ≥ 1 h` and not `Warned`; it sets `Warned`. `Warned` and the spell start clear when the wait falls below 10 min. Stopped counts as below 20 min for the spell (a stopped lift has its own status notifications).

### 6. Resort value

`ResortValueTuning` gets the queue curve (5 → 1.0, 10 → 0.9, 20 → 0.7, ≥ 30 → 0.5). The resort-value input contract receives yesterday's average wait (`null` before the first complete day → multiplier 1.0). Lift service = base × multiplier. For the reason text: queue loss = base × (1 − m), capacity/comfort loss = 100 − base; when queue loss is larger the long-queue text is used. The nightly recalculation already happens after the day roll, so no new trigger is needed.

### 7. Saving

`VisitorsSnapshot` gains `QueuedAt` per visitor and a `LiftQueueStatsSnapshot` (per lift: peak, spell start, warned; per day: sums and counts for today and yesterday). `SaveFormat.Current` is bumped to the next free version; older saves load with empty statistics and `QueuedAt` = load time.

## Risks / Trade-offs

- [Queue places cross slopes, buildings or steep ground] → Lanes follow the station axis; a later change can add a real queue-area footprint to placement validity. Accepted for now and noted in docs.
- [Choice by wait makes all visitors flip between two lifts at once] → Waits update every step and visitors decide one by one, so the queues balance; the 20-min filter is a hard rule only at the extremes.
- [Off-screen simple simulation (visitors.md §9) later] → `LiftQueueStats` works on counts and boarding times, so it keeps working when queues become plain lists.
- [Save format bump collides with other open changes] → Take the next free version when implementing and rebase.

## Open Questions

- Whether small waits should be shown on demand is left to #59 (map overlays); it does not change this design.
- Player-adjustable thresholds per lift can be added later as tuning without changing the specs here.
