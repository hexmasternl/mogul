# Design

## Context

See proposal.md (Why). The relevant code, from `game-play-visitor-spawning`:

- `SeasonDemand.On(date, tuning)` returns the phase demand. It returns 0 from May to October and before the opening day (`OpeningDay(year, OpeningEarliestDecemberDay)`, the first Saturday of December), then 0.3 until 19 December and the later phases after that.
- `VisitorSystem.Generate` runs once a day at 06:00. Stay-guest candidates per accommodation are `floor(free × ArrivalShare × phase × repFactor × saturday + random)`; day visitors are `round(Catchment × phase × weekday × repFactor)`.
- The calendar's epoch is 1 November 2026, 00:00, and a new game always starts there (`GameCalendar`). Game day 0 is 1 November 2026; the first season ends on 30 April 2027 (game day 180).

## Goals / Non-Goals

**Goals:** guests can come from the first day of the game; a new resort draws noticeably more guests in its first season; deterministic and with no new saved state.

**Non-Goals:** an opening-day control, a snow-base rule, guarantees or same-day arrivals, changes to the price check.

## Decisions

### 1. Early season from 1 November

`SeasonDemand.On` drops the opening-day check: 1 November to 19 December returns 0.3. `OpeningDay` and `VisitorTuning.OpeningEarliestDecemberDay` are removed (and their tests); `EasterSunday` stays. May to October stays 0.

*Alternative:* keep an opening day and open early once the resort is ready. Rejected: the game has no opening day, and it would add state, rules and a notification for no player benefit.

### 2. The new-resort boost

`NewResortDemand.Factor(long gameDay, VisitorTuning tuning)`:

- `gameDay` in the first season (0 to `FirstSeasonLastDay`, the game day of 30 April 2027): `start − (start − 1) × gameDay / FirstSeasonLastDay`, with `start = NewResortBoostStart` (3.0). So 3.0 on 1 November, 2.0 around 31 January, 1.0 on 30 April.
- Any later day: 1.0.

The generator multiplies both candidate formulas by it, next to `phase`. `FirstSeasonLastDay` is computed from the calendar (`GameCalendar` day of 30 April 2027) rather than hard-coded as 180.

*Alternative:* a flat ×3 for the whole first season. Rejected: it makes the Christmas peak of a small resort unrealistically full and hides how much reputation matters. The linear fade lets reputation take over gradually.

*Alternative:* a higher start reputation. Rejected: reputation also drives the price check, stay length and the resort value, so it would change much more than arrivals.

### 3. Not saved

The boost is a pure function of the game day, and the game day is already saved. No save format change.

## Risks / Trade-offs

- [A small resort could be overrun around Christmas in the first season] → Candidates are bounded by free beds and the parking catchment; at Christmas the boost is about 2.6 on a 1.0 phase with the low start reputation, which fills the beds a new resort has. That is the intended feeling of a successful first winter.
- [Players may feel a drop in the second season] → The fade ends at 1.0 by the end of season one, and by then reputation should have risen. Tuning value if play shows otherwise.
- [Removing the preparation phase leaves no time to build before guests come] → Guests only come when there is accommodation (stay guests) or a parking lot plus a ski loop (day visitors), so an empty resort stays empty while the player builds.

## Migration Plan

None: no saved state changes. Saves made in November before this change simply start getting arrivals.

## Open Questions

- The start value 3.0, to be tuned in play.
