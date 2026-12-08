# Proposal

> GitHub issue: [#40 [Game] - Lift queues: visible queues, wait times and queue-aware lift choice](https://github.com/hexmasternl/mogul/issues/40)

## Why

Lift capacity does not matter to the player yet. The visitor simulation keeps an ordered queue per lift and boards riders at the lift's capacity, but every queued visitor is drawn on one spot at the base station, no wait is computed or shown, visitors choose lifts by walking distance alone, and the resort value counts only uphill capacity. Game plan §6 and §9, `docs/lifts.md` §5 and `docs/visitors.md` §7–§8 make queue time a core feedback loop: a busy lift should be visible, steer visitors elsewhere and cost reputation, which gives the player a reason to build a second lift in the MVP.

## What Changes

- **Visible queues:** queued visitors stand one behind the other in lanes in front of the base station's loading point, in queue order, and move up as riders board. When the queue area (a fixed number of places per lift type) is full, the line continues behind its entrance.
- **Wait estimate per lift:** people in the queue ÷ capacity at the current line speed, in whole minutes; "Stopped" while the lift is not running. The game also keeps each lift's peak wait today (reset when the lifts open) and the day's ride-weighted average wait.
- **Lift details panel:** new rows *Queue*, *Wait now* and *Peak wait today*, updated while the panel is open.
- **Wait badge:** a world-anchored badge above the base station of each lift with a wait of 5 min or more, showing the minutes with an icon and a band (5–9, 10–19, 20+). Tapping or clicking it selects the lift.
- **Queue-aware lift choice:** a visitor who can reach several allowed lifts picks the lowest walk time plus wait; a lift with 20 min or more is only picked when every alternative is at 20 min or more too.
- **Long-queue notification:** one Warning "Queue at <lift>: <N> min" with Show me when a lift's wait stays at 20 min or more for one game hour; re-armed once the wait drops below 10 min.
- **Resort value:** the previous day's average wait multiplies the Lift service factor (1.0 up to 5 min, 0.9 at 10, 0.7 at 20, 0.5 at 30 or more, linear between), and a new Lift service reason text "Lift queues are too long (average wait N min)" is used when the queue multiplier is what costs Lift service most.
- **Saving:** peak waits, the day's wait totals and notification state are saved; older saves load with empty statistics.
- **Docs:** `docs/lifts.md` §5 and `docs/resort-value.md` (Lift service formula and reason texts) are updated.

Out of scope: a visitor mood and patience model and visitors leaving a queue (visitors.md §8), fence or maze models for the queue area, enlarging the queue area, single-rider lanes, group boarding, the wait board at the queue entrance, the queue-closing time before the lift closes, spilled queues blocking skiers, and the queue-time map overlay (#59).

## Assumptions & open questions

Carried over from the issue:

- Visitors have no mood yet, so "long waits lower satisfaction" works through the Lift service factor of the resort value (and through it reputation and arrivals), not per visitor.
- Thresholds: 10 min is long, 20 min is very long; the badge shows from 5 min; the notification needs 20 min held for a game hour and re-arms below 10 min.
- The Lift service queue multiplier uses the previous day's ride-weighted average wait; before the first complete day it is 1.0.
- The queue area holds a fixed number of places per lift type (tow lifts 40, chairlifts 60, detachable chairlifts 80); beyond that the line continues behind the entrance without blocking skiers.
- The wait uses the lift's capacity at its current line speed, not a measured boarding rate.
- Open: should small waits also be visible on demand, or is that left to the map overlays of #59?
- Open: should the player be able to change the thresholds per lift later?

## Capabilities

### New Capabilities

- `lift-queues`: the queue at each lift's base station as players see it: queue positions and lanes, the wait estimate, peak and daily average waits, the wait badge, the long-queue notification and saving of the wait statistics.

### Modified Capabilities

- `object-details-panel`: the Lift details requirement adds the Queue, Wait now and Peak wait today rows.
- `visitor-movement`: visitors choose among reachable lifts by walk time plus wait instead of distance alone.
- `resort-value`: the Lift service factor is lowered by long average waits, with a matching reason text.

## Impact

- Simulation: `Simulation/Visitors` (queue statistics, wait estimate, lift choice, queue positions, saving), `Simulation/Economy/ResortValue` (Lift service queue multiplier, reason text, tuning), notifications feed.
- Presentation/UI: `Presentation/Visitors/VisitorRenderSource` (queue positions), a new wait-badge layer, `UI/Details/LiftDetailsContent`.
- Save format: version bump for the new statistics.
- Docs: `docs/lifts.md` §5, `docs/resort-value.md`.
- Related: #59 map overlays (queue-time overlay builds on the wait estimate defined here), #60 inspect a visitor.
