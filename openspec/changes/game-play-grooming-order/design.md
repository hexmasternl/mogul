# Design

## Context

See proposal.md. Current state on `development` (`game/Assets/Mogul/Simulation/Grooming/`):

- `GroomingSystem.Candidates()` lists the slopes with grooming on. `GroomingCandidate.Compare` sorts them by `LastGroomedDay`, then higher `MogulLevel`, then lower `SlopeId`. The mogul level follows from `LastGroomedDay`, so it never breaks a tie.
- `NightGroomingPlanner.Plan` walks the candidates in order and gives each one to the able groomer that finishes it earliest and can still get home by its `HomeBySeconds`. Otherwise the candidate goes into `SkippedSlopeIds`.
- `ApplyFinished` sets `LastGroomedDay = run.NightDay` and `GroomedAtSeconds` (the ceiling of the leg's end) for each finished leg. `GroomedAtSeconds` is already saved.
- `Sync()` re-tracks slopes only when `_slopes.Count != network.Slopes.Count`.
- `MarkMissedForLackOfDriver` flags skipped slopes for the mogul warning reason. Other skip reasons are worked out only at 08:00 for the warning.
- A night is 19:00 to 08:00, 13 h. A winch groomer does 1.5 ha/h, and slopes can be up to 80 m wide, so a black slope longer than about 2.4 km can never fit one winch groomer.

## Goals / Non-Goals

**Goals:** only grooming-off slopes are left out on purpose, the order is groomed longest ago first, no slope is starved for good by its size, and the player can see why a slope was skipped. Everything stays deterministic, the same at every game speed and save-safe.

**Non-Goals:** player-set priorities, new groomer kinds, changing speeds or the night window, or changing the mogul warning texts.

## Decisions

### D1. Sort key: the last groomed moment

`GroomingCandidate` gets `LastGroomedSeconds`:
- `GroomedAtSeconds` when the slope was ever groomed;
- otherwise the slope's build moment from `BuildDates` (structure kind Slope);
- otherwise (old saves, unknown build) `AtLocal(LastGroomedDay, 0)`.

`Compare` orders by `LastGroomedSeconds`, then `SlopeId`. Within a night, a slope finished at 20:10 sorts ahead of one finished at 03:40. That spreads the next night's order out instead of always favouring low ids.

*Alternative:* keep the day and add the id rotation. Rejected: the exact moment already exists and matches "groomed longest ago" literally.

### D2. Shared slopes

For each candidate in order:
1. As today, try every able groomer alone and pick the earliest finish that still gets home in time.
2. If none fits, try teams. Sort the able groomers by the time they could arrive at the slope's start (then garage id, then index). For k = 2 .. n, take the first k. Each grooms `area / k` starting from its own arrival, so its finish is its arrival + its share. The team fits when every member gets home in time. Use the smallest k that fits.
3. If no team fits, skip the slope with reason `NoTimeLeft`.

Each member gets a leg with a `Lane` (0..k-1) and a `LaneCount` k. The slope counts as groomed when the last member's leg ends; `ApplyFinished` waits until every leg of the slope has ended. Determinism holds because the sort keys are total.

*Alternative:* carry partial progress over nights. Rejected: it needs partial surface states and corduroy, and still leaves the slope ungroomed for several nights.

### D3. Fair turns

D1 already gives it: a skipped slope keeps its older moment, while every slope groomed tonight gets a moment from tonight. No extra state is needed. A test asserts that with capacity for m of n equal slopes, every slope is groomed at least once in every ceil(n/m) nights.

### D4. Night result per slope

New enum `GroomingNightResult { None, Groomed, GroomingOff, NoGarage, NeedsWinch, NoDriver, NoTimeLeft }` on `SlopeGrooming.LastNightResult`. It is set at 19:00 when the run is planned, from the plan:
- grooming off → `GroomingOff`;
- in the plan → `Groomed`, set when its grooming actually ends (until then the panel shows "Tonight: Planned");
- skipped: no garage → `NoGarage`; black with no winch groomer in the fleet → `NeedsWinch`; an able groomer stood parked without a driver → `NoDriver` (replaces `MissedForLackOfDriver`, which becomes `LastNightResult == NoDriver` for the warning); otherwise `NoTimeLeft`.

The mogul warning keeps its texts but reads the reason from the result where it can.

Panel texts: "Last night: Groomed", "Last night: Not groomed – grooming off", "Last night: Skipped – no maintenance garage", "Last night: Skipped – needs a winch groomer", "Last night: Skipped – no mechanic to drive", "Last night: Skipped – no groomer had time left". `None` (new slope, old save) hides the line.

### D5. Sync by id

`Sync()` compares id sets, not counts: it tracks every built slope without a record and drops records whose slope is gone. A cheap version check on `SlopeNetwork` (a counter bumped on add and remove) keeps it O(1) when nothing changed.

### D6. Lanes on screen

`GroomerReplay.PositionAt` offsets a shared leg sideways from the centre line by `((lane + 0.5) / laneCount - 0.5) × width`. The drive to the start goes to the lane's start point. Corduroy appears when the slope counts as groomed (the last lane ends).

### D7. Saving

Save per slope: `LastNightResult`. Save per leg: `Lane`, `LaneCount`. `SaveFormat.Current` + 1. Old saves load with `None` and single-groomer legs (lane 0 of 1). `MissedForLackOfDriver` from old saves maps to `NoDriver`.

## Risks / Trade-offs

- **Teams pull groomers off smaller slopes** → acceptable: the oldest slope has first claim, as the issue asks. Smaller slopes still fill any time left.
- **Old saves' ordering** → slopes without `GroomedAtSeconds` count from midnight of their last groomed date, which can tie. The id tie-break keeps it deterministic.
- **The reported cause may be something else** → task 1 reproduces the reported case before any fix.

## Open Questions

- Should never-groomed slopes go before all groomed slopes? Assumed no: they count from their build moment.
