# Design

## Context

See proposal.md for the motivation. Current state on `development`:

- The game day runs 08:00 to 21:00 with a night fast-forward to 08:00 (`game-clock`).
- A built lift's cable runs continuously. Only breakdowns, safety closures, servicing, inspections and works stop it (`IsLiftClosed` in `VisitorSystem`, the lift condition and works code). Running cost and wear are charged per running hour (`running-costs`, `lift-condition`).
- Boarding is held back before `VisitorTuning.LiftOpenHour` (8.5) in `VisitorSystem.Board`; `UpdateQueueStats` passes `open` to `QueueStats.Update` so the wait reads Stopped before opening; `NoteBoardingLifts` ignores stops before opening.
- `VisitorTuning`: `LiftOpenHour 8.5`, `GoOutLatestHour 11`, `HomewardHour 16`, `DayLeaveFromHour 16`, `DayLeaveToHour 18`, `StuckReturnHour 18`, `NightHour 21`, `DepartureHour 7`. `HomewardHour` is also the end of pass sales (`VisitorSystem.Passes`), rentals (`VisitorSystem.Retail`), comfort accrual (`VisitorSystem.Comfort`), the inspect text "Skiing until 16:00" and a day event in `VisitorSystem.cs`.
- `GameSession.LiftOpeningHour 8.5`, `LiftClosingHour 16.5`, `IsLiftOpeningTime` decide when lift works reopen (`GameSession.LiftWorks.cs`). `LiftWorks` already has an "emptying" state: queue closed, run until riders are off, then stop.
- `GameSession.Statistics.LiftsOpenAt` counts operating minutes from `LiftOpenHour` to `HomewardHour`.
- The visitor day keeps visitors who queued before 16:00 in the queue until they ride ("In the queue at four"), so "queue closes to newcomers" already exists, keyed to `HomewardHour`.

## Goals / Non-Goals

**Goals:**
- One source of truth for early queueing, opening and closing, read by every system.
- A lift's cable physically stops outside the hours and restarts smoothly at opening.
- No visitor is ever stranded by the hours: queues close to newcomers, lifts run until empty.
- Deterministic and save-safe at every game speed.

**Non-Goals:**
- Per-lift or player-set hours, night skiing, staff shifts.
- Rebalancing running cost or wear rates (open question, separate change).
- Changing the sports shop hours or the "late arrivals stay in" cut-off.
- Twilight lighting or floodlights.

## Decisions

### D1. `LiftHours` as one tuning record

Add a small `LiftHours` record (`EarlyQueueHour 8.0`, `OpenHour 8.5`, `CloseHour 17.5`) owned by the simulation tuning and exposed through `VisitorTuning` (which the visitor system already threads everywhere) and to `GameSession`. Helpers: `IsOpen(t)`, `IsEarlyQueueing(t)`, `NextOpening(t)`. `GameSession.LiftOpeningHour` / `LiftClosingHour` / `IsLiftOpeningTime` and `VisitorTuning.LiftOpenHour` / `HomewardHour` are replaced by reads of `LiftHours`. `DayLeaveFromHour` becomes `CloseHour`, `DayLeaveToHour` 19, `StuckReturnHour` 19.

*Alternative considered:* move the hours into `balance.json`. Rejected for now: the visitor timings are code tuning today, and moving one set would split them; can follow with the balance-file work.

### D2. An hours gate per lift, separate from fault states

Each lift gets an operating state derived each step, in priority order: fault or works states (existing) → `Open` (inside the hours) → `Emptying` (after closing, or a late restart, while its queue or line has visitors) → `ClosedForHours`. The lift's motion driver is asked to run for `Open` and `Emptying`, and to stop for `ClosedForHours`, using each type's existing smooth start/stop. Fault states keep their own stop and take precedence in status and wait text.

`Emptying` is entered at the closing crossing for every running lift with visitors queued or riding, and on any transition from a fault/works state to able-to-run after closing when visitors are queued or riding. It ends when the queue is empty and no rider is on the line (the same "riders off" check `LiftWorks` uses), then the lift stops. Only `Emptying` is saved (a per-lift flag); everything else is derived from the clock and fault state on load.

*Alternative considered:* reuse the `LiftWorks` emptying path. Rejected: works empty the queue at once (visitors choose again), whereas closing keeps the queue; sharing would couple two different rules. The "riders off" check is shared.

### D3. Queues: open from early queueing, closed at closing

Lift choice allows joining a queue from `EarlyQueueHour` regardless of whether the lift is running, as long as it is not in a fault/works state (visitors avoid broken lifts as today). From `CloseHour` nobody joins any queue. While the lift is `ClosedForHours` before opening, the choice uses queue length ÷ capacity as the expected wait for comparing lifts, but the reported wait is Closed.

### D4. Waits counted from opening

The boarding wait used for mood and the day's average wait is `boardTime − max(joinTime, today's OpenHour)`. The long-queue timer and peak only run while the wait is a number, so a closed lift never warns and the peak still resets at opening.

### D5. Statuses

`QueueStats` gets a third wait kind, Closed, next to a number and Stopped. The lift panel status adds "Closing" (`Emptying`) and "Closed – opens 08:30" (`ClosedForHours`, text built from `OpenHour`). The wait badge hides for Closed as for Stopped. A lift stopping for the hours does not raise the "lift stopped" mood or complaint events (`NoteBoardingLifts` and `OnLiftStopped` skip `ClosedForHours`).

### D6. Visitor day

`GoOutAt` is drawn between `EarlyQueueHour` and `GoOutLatestHour`. Every use of `HomewardHour` moves to `CloseHour`: stop joining queues, head home, end of pass sales and rentals, the inspect text "Skiing until 17:30", comfort accrual and the day event. Pass sales points and rentals open from `EarlyQueueHour`. `LateArrival` stays 16:00 (its own constant, no longer tied to `HomewardHour`).

### D7. Statistics

`LiftsOpenAt` uses `OpenHour`–`CloseHour`. Minutes spent `Emptying` after closing are not operating minutes (counting carrying minutes outside the operating window could push uptime above 100 %), so the window stays the published hours.

## Risks / Trade-offs

- **Economy shift:** lifts run about 9 instead of 24 hours a day, so running costs fall to roughly 38 % and wear slows by the same factor. Inspections, breakdown odds per running hour and income balance will drift. → Flagged as an open question; a balance pass follows once playtested.
- **Visitor test churn:** many EditMode/PlayMode tests assume 16:00 or lifts that always run. → Update them in the task that changes the behaviour, not in a final sweep.
- **Twilight skiing:** in December and January sunset is about 16:47, so the last 40 minutes are in dusk. → Accepted; the scene stays readable at night (`daylight-cycle`).
- **Conflict with open changes:** the `visitor-arrivals` delta is based on `game-play-main-road-cars` (#120) wording; archive that first. `game-play-statistics-panel` reads the hours through `LiftsOpenAt`, which this change updates.
- **Interaction with #129** (car speed): only arrival travel time changes; the leaving window here is independent.

## Migration Plan

Old saves have no emptying flag: on load, lifts derive their state from the clock. A save made at, say, 16:45 under the old rules loads with lifts open until 17:30. A save made at night loads with every idle lift stopped (they were running before). No data conversion is needed.

## Open Questions

- Should running cost and wear rates be rebalanced now lifts run about 9 hours a day? (Assumed: not in this change.)
- Should the sports shop or the "late arrivals stay in" cut-off follow the new closing time? (Assumed: no.)
