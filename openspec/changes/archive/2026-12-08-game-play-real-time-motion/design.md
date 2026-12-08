# Design

## Context

`FixedStepClock` turns real time × speed factor × debug multiplier into whole 0.1 s simulation steps. In each step `GameSession.Step`:

1. advances the calendar by `Clock.StepSeconds`, which the calendar turns into 6 game seconds by day (60×) and more at night;
2. accrues running costs over the calendar interval;
3. moves the three lift systems by `Clock.StepSeconds` (motion time);
4. steps maintenance and resort value over the calendar interval;
5. steps visitors with `(before, now)` in **calendar** seconds.

`VisitorSystem.Move` then loops from `before` to `now` in sub-steps of at most one game second and uses that `dt` for `WalkSpeed`, `SkiSpeed`, the rider's `lift.Speed` and `Board`'s capacity credit (`capacity / 3600 × dt`). So visitors move and board 60× faster than the lifts. A rider is a point lerped from `NetworkLift.Entrance` to `Exit` by `Along`; it is not linked to any carrier, and `ChairLift.SetRiders` / `DetachableLift.SetRiders` are only called by the dev sandboxes.

The `game-hud-time-controls` change (implemented, not archived) multiplies the whole simulation by the speed factor and requires the same result at every speed.

## Goals / Non-Goals

**Goals**
- All movement in motion time: 1 simulation second = 1 real second at Play.
- Riders on real carriers; boarding limited by carriers passing the loading point.
- Determinism at every speed and frame rate preserved.
- Knock-on numbers measured and written down.

**Non-Goals**
- Rebalancing the day length, calendar rate, arrivals or prices.
- Queue lanes, wait estimates, misloads, evacuations, gondolas and cable cars.

## Decisions

### 1. Two time bases, one step

`GameSession.Step` passes the visitor system both the calendar interval `(before, now)` and the step's motion seconds (`Clock.StepSeconds`). Inside `VisitorSystem`:

| Runs in motion seconds | Runs in calendar (game) seconds |
| --- | --- |
| walking, skiing, riding, boarding | fixed hours (06:00 generator, 07:00 departures, 08:30 lifts open, 16:00 home, 18:00 stuck return, 21:00 night) |
| | arrival times, venue stays (45 to 120 game minutes), stuck wait (5 game minutes), retry (30 game seconds), going-out times |

Movement runs once per step with `dt = StepSeconds` (0.1 s), after the fixed-time events crossed in this step have fired, using the step's end time `now` for any decision it makes. The old one-game-second sub-step loop goes away, which also cuts per-step work about sixfold.

*Alternative considered:* keep movement fixed at 1× real time while the speed factor only scales the calendar. Rejected: it breaks "Same result at every speed", makes the number of runs depend on the chosen speed, and needs a second, unscaled accumulator in the runner.

*Alternative considered:* slow the calendar to 1×. Rejected: the player explicitly wants fast days.

### 2. Riders belong to a carrier

A visitor in `Riding` state stores `LiftId` and `Carrier` (carrier index on that lift's `CarrierRing`). The lift systems keep a rider count per carrier: chairs already do (`SetRiders`, `RidersOn`), tow lifts get the same (`TowLift` rider counts, so the ridden pose follows real riders).

Each step, after the lift systems moved, the visitor system:

1. **Unloads** riders whose carrier has passed the unloading point since the previous step (tow: the top end of the up side before the bullwheel; chairs: the existing unloading point where places are cleared). The rider is placed at the lift's exit node and decides as today.
2. **Boards**: for each lift that runs, is open (from `LiftOpenHour`) and has a queue, it finds the carriers that crossed the loading point in this step (from `PreviousOffset` to the current offset on the ring). Each such carrier takes riders from the front of the queue up to its free places (Button 1, T-bar 2, chair seats). A carrier that crosses with no one waiting goes up empty.
3. Riders' positions are read from their carrier's arc position on the lift path, so a rider can never be ahead of or behind the carrier.

Because carriers pass the loading point every `spacing / speed` seconds, throughput equals `places × 3600 / interval`, the lift's catalogue capacity, without a separate capacity credit. `BoardingCredit` is removed from the state and the save.

A lift that stops (`State.Running == false` or speed 0) boards nobody; its riders keep their carrier and so stand still. A lift that is removed while carrying riders sets them down at its top station node (today's behaviour when the ride edge disappears).

The visitor network edge for a ride stays (for routing and lift choice); the ride's travel time comes from the lift's line speed and length as before.

### 3. Positions for drawing

The visitor system keeps a 2D position for every visitor (for overlays, selection and the simple simulation). For riders the presentation layer does not use it: `VisitorRenderSource` asks the lift's view for the carrier's riding point at the current alpha (the T-bar and Button attach points in `VisitorAttachPoints`, and the seat positions of the chair drawers), so the rider and the carrier are drawn from the same interpolated cable offset. Riders face up the line in the existing riding pose of their lift type: `Ride_Button` on a Button lift, `Ride_TBar` on a T-bar and `Ride_Chair` on chairlifts (today Button lift riders wrongly get `Ride_TBar`).

### 4. Saving

A rider's `LiftId` and `Carrier` are saved; carrier rider counts are rebuilt from the riders on load, not saved twice. The save format version goes up by one. Loading an older save: a visitor in `Riding` state is put on the nearest carrier on the up side at or behind their old `Along` with a free place; if there is none, they are set down at the lift's top station.

### 5. Determinism

Boarding order (lifts by id, queue order, carriers in ring order), unloading order and movement all run once per fixed step in a fixed order. Nothing reads frame time. The `time-controls` determinism test (10 game hours at Play and Hyper with different frame sequences) is extended with riders on a tow lift and a chairlift.

### 6. Knock-on effects (expected numbers at Play)

| What | Before | After |
| --- | --- | --- |
| Real seconds between lifts opening (08:30) and heading home (16:00) | 450 | 450 |
| Visitor motion in that window | 7.5 game hours of motion | 7.5 real minutes of motion |
| Riders a 1,080 p/h T-bar can carry per day | about 8,100 | about 135 |
| Ride on the Dorfbahn T-bar (640 m at 3 m/s) | 3.6 real seconds | 213 real seconds (about 3.5 game hours) |
| 150 m walk at 1.2 m/s | 2 real seconds | 125 real seconds (about 2 game hours) |
| Lift-pass and accommodation income per day | paid on arrival | unchanged |
| Visitors outside at the same time | short bursts | most of the day |

Consequences the implementation must handle and record:
- Long queues are normal; visitors in a queue at 16:00 still ride (visitor-day-routine) and are sent home by the 21:00 night sweep if still outside. Nothing new is needed for that.
- More visitors are outside at once, but the per-step cost drops (one sub-step instead of six). The 500-visitor frame budget is re-measured.
- The resort value's Lift service factor is capacity-based and does not change; queue-based factors come with `game-play-lift-queues`, which must use real (motion) minutes for its waits or convert them; recorded as an open question there.

A play-mode or edit-mode balance check runs a reference resort (one T-bar loop, one apartment block, a parking lot) for one game day and records rides per visitor, riders per lift and the peak queue in the task note.

## Risks / Trade-offs

- **Fewer runs per day may feel empty.** Mitigation: numbers are measured and recorded; the calendar rate and walking speed stay tunable for a later balance change.
- **Many visitor tests assume calendar-second movement.** They need new timing; done task by task with the suite green after each.
- **Chairs and riders out of step after load.** Mitigation: rider counts are rebuilt from riders, never stored separately.

## Migration Plan

Save format version +1 with the older-save rule in §4. No settings or asset changes besides the tuning defaults staying the same.

## Open Questions

- Lower the calendar rate or lengthen the day later, to give more runs per day?
- Waits in `game-play-lift-queues`: real minutes or game time?
- Faster walking (for example 1.4 m/s)?
