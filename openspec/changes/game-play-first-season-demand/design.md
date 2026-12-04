# Design

## Context

See proposal.md (Why). The relevant code, from `game-play-visitor-spawning`:

- `Mogul.Simulation.Visitors.SeasonDemand.On(date, tuning)` returns the phase demand. It works out the opening day itself as the first Saturday of December (`OpeningDay(year, OpeningEarliestDecemberDay)`) and returns 0 before it.
- `VisitorSystem` runs `Generate(world, time)` once a day at `VisitorTuning.GenerateHour` (06:00), as one of the timed events in its tick. Stay guests are generated per accommodation with `floor(free × ArrivalShare × phase × repFactor × saturday + random)` candidates; day visitors need a parking lot and `world.Network.HasSkiLoop`.
- `VisitorSystem.SyncNetwork` rebuilds the `ResortNetwork` when lifts, slopes or buildings change (a hash over them in `GameSession.Visitors`), and exposes `HasSkiLoop`.
- A new game starts on 1 November 2026 at 08:00. Start reputation is 20 (factor 0.54).

## Goals / Non-Goals

**Goals:** open the resort as soon as it is ready, generate the first arrivals on that same day, and give a new resort a guaranteed trickle of guests for a week, all deterministic and saved.

**Non-Goals:** a player-facing opening-day control, a snow-base rule, a readiness hint in the HUD, retuning `ArrivalShare` or reputation.

## Decisions

### 1. A `SeasonOpening` state owned by `VisitorSystem`

A small saved record `SeasonOpening { int SeasonYear; bool Open; long OpeningDay; int GuaranteeDaysLeft; bool Announced; }`. `SeasonDemand.On` gets an overload `On(date, openingDay, tuning)`: before `openingDay` it returns 0; from `openingDay` to 19 December it returns 0.3; after that the existing table. The old overload stays and passes the first Saturday of December, so existing tests and callers keep working.

*Alternative:* lower `OpeningEarliestDecemberDay` or move the fallback into November. Rejected: it would open an empty resort and not follow the issue's "as soon as it is built".

### 2. When readiness is checked

Readiness = `Network.HasSkiLoop && (world.Accommodations.Count > 0 || world.ParkingLots.Count > 0)`. It is checked:

- right after `SyncNetwork` rebuilds the network (any lift, slope or building change), and
- at the start of each `Generate` (06:00), to catch loads and the fallback date.

If the resort is not open and is ready (or the date has reached the first Saturday of December), it opens: `Open = true`, `OpeningDay = today`, `GuaranteeDaysLeft = GuaranteeDays` (7). A new season (`SeasonYear` changes) resets the record to closed.

*Alternative:* check every tick. Rejected: readiness can only change when the network or the building lists change, and the network hash already tracks that.

### 3. Same-day generation

When the resort opens at time `t` and the day's 06:00 generation has already passed (it found demand 0), `VisitorSystem` calls `Generate(world, t)` with an arrival window starting at `t`: stay-guest arrival hours are drawn from `max(StayArrivalFromHour, hour(t))` to `StayArrivalToHour`; day visitors only when `hour(t) < DayArrivalToHour`, drawn from `hour(t)`. When `hour(t) ≥ StayArrivalToHour` (20:00) nothing is generated; the next 06:00 run creates the first arrivals. Opening before 06:00 needs nothing special, the normal run handles it.

The window is passed as parameters to `Generate` rather than stored, so the 06:00 path is unchanged. Everything uses the existing generator random stream, so a replay of the same actions gives the same visitors.

### 4. The guarantee

At the end of `Generate`, while `GuaranteeDaysLeft > 0`: if no stay-guest group was created in this run, pick the accommodation with the most free beds (ties by id), draw one candidate with the normal rules (group size, stay, tolerance, price check) and add it if it fits and accepts. Then decrement `GuaranteeDaysLeft`. The same-day run on opening counts as that day's run; the next day's 06:00 run is day 2.

*Alternative:* a demand boost for a new resort. Rejected for now: one group a day is enough to start the loop and is easy to reason about; the open question keeps the boost on the table.

### 5. Opening notification

On opening, set `Announced = false`. The first group created after that (stay guest or day visitor) raises one Info notification "<Resort name> is open: the first guests are on their way", with its `WorldFocus` at the group's accommodation or parking lot, and sets `Announced = true`. If the opening happens after 20:00 the notification comes with the next morning's first group.

### 6. Saving and migration

`SeasonOpening` goes into the visitors part of `SaveSnapshot`; the format version is bumped. Migration of an older save: `SeasonYear` from the date, `Open` when the date is on or after the first Saturday of December or the loaded resort is ready, `OpeningDay` = the first Saturday of December when that has passed, otherwise the load day, `GuaranteeDaysLeft` = `max(0, 7 − (today − OpeningDay))`, `Announced = true` (no announcement for an old game).

## Risks / Trade-offs

- [A player can open in November with a minimal resort and earn early] → Demand is only 0.3 with a start reputation of 20, so income stays small; that is the point of the issue.
- [The guarantee can put guests in an accommodation far from the lift] → They walk as usual; if they get stuck, the existing stuck notification tells the player.
- [Same-day generation adds a second code path to the generator] → It is the same `Generate` with a window parameter; tests cover both the 06:00 and the mid-day path.
- [seasons.md says the player chooses the opening day] → Recorded as an open question; this rule is the automatic default a later opening-day control can override.

## Migration Plan

Save format version bump with the migration above. No rollback beyond the usual: a newer save does not load in an older build.

## Open Questions

- Whether the opening notification should also mention the parking lot when the resort has none (day visitors missing). Can be added later without changing the rules.
