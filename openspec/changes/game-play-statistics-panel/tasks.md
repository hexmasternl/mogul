# Tasks

## 1. Statistics records

- [x] 1.1 Add `Mogul.Simulation.Statistics` with `ResortStatistics`, `DayEntry`, `WeekEntry` and `ComplaintKind` (`LongWait`, `LiftStopped`), create it per `GameSession`, and add `OnNight(date)` that closes today's entry, called after `ResortValueService.Night` in the nightly work (design §1, §2). Verify with edit-mode tests for "Off-season day" and "Fast-forward".
  - Notes: `ResortStatistics` is created lazily per session (`GameSession.Statistics`); `StepStatistics` runs right after `ResortValue.Step` and closes one entry per night crossed. Per-structure figures are keyed by lift id / slope id (`StatPlace`), not `StructureRef`, because slopes have no `StructureKind`. Tests written (`ResortStatisticsTests`), run in final session pass.
- [x] 1.2 Record arrivals (stay / day, per skill) in the visitor generator and the peak visitors present per step from a `VisitorRegistry` count, without allocation. Verify with an edit-mode test for the arrival part of "A busy day".
  - Notes: Arrivals are recorded from `VisitorSystem.GroupArrived` (the moment a generated visitor appears) through `GameSession.RecordArrivals`. Visitors present = `VisitorRegistry.CountPresent()` (every visitor not Expected), sampled once per game minute crossed instead of every step to keep the step cheap. Tests written (`ArrivalStatisticsTests`), run in final session pass.
- [x] 1.3 Record reputation and resort value after the nightly update, and the day rating sum and count from `RecordDayRating`. Verify with edit-mode tests for "No ratings yet" and a day with two ratings.
  - Notes: Reputation and resort value are taken in `OnNight` right after `ResortValue.Step` ran the night; day ratings come from `Visitors.DayRated`. Tests written (`SatisfactionStatisticsTests`), run in final session pass.
- [x] 1.4 Record per-lift rides, boardings, queue wait and peak wait (reuse the per-lift ride count from `game-play-finance-panel` if it has landed, otherwise add it in lift operation so #46 can reuse it), and per-slope runs when a visitor reaches the end of a slope. Verify with edit-mode tests for "A busy day" and "Run on the Wiese".
  - Notes: `game-play-finance-panel` has landed: rides reuse its `VisitorSystem.LiftRide` event (the one `FinanceRecords.RecordRide` counts). New events `LiftBoardedAfter(liftId, waitedSeconds)` and `SlopeRunFinished(slopeId)` feed boardings, waits and slope runs. Tests written (`LiftSlopeStatisticsTests`, on the recorder API), run in final session pass.
- [x] 1.5 Count operating and carrying minutes per lift in the lift step (design §4). Verify with an edit-mode test for "Breakdown" (uptime 75 %).
  - Notes: Counted in `GameSession.SampleStatistics` on every game minute crossed (after the visitors' queue update): operating when the resort is open to the public, on a season day and between the lift opening and homeward hours; carrying when the lift's wait is not Stopped. Tests written (`LiftUptimeStatisticsTests`), run in final session pass.
- [x] 1.6 Add the complaint counter and its two sources: boardings after more than 15 game minutes (tuning value), and lift status changes to Broken down or Closed for safety counting queue plus riders. Verify with edit-mode tests for "Long wait" and "Breakdown with a queue".
  - Notes: Long wait: `RecordBoarding` complains when the wait is over `ResortStatistics.LongWaitMinutes` (15, a settable tuning value). Lift stopped: the session subscribes to `MaintenanceSystem.LiftBrokeDown` and `LiftClosedForSafety` (wired where the maintenance system is created) and counts `VisitorSystem.PeopleAtLift` (queue plus riders). Tests written (`ComplaintStatisticsTests`), run in final session pass.

## 2. Roll-over and limits

- [x] 2.1 Implement the season-year roll-over on the night closing 31 October: sum days into Monday–Sunday weeks, roll the per-structure season totals, drop season years beyond 10 (design §2). Verify with edit-mode tests for "New season year", "Eleven seasons" and "Demolished lift".
  - Notes: `OnNight` rolls over when the next date is in another season year: days are summed into Monday–Sunday `WeekEntry`s (no per-structure lists; those go to the season's `SeasonTotals`), places for which `Exists` is false (`GameSession.StatPlaceExists`: lift or slope no longer built) are dropped from the season totals while the resort totals keep them, and at most 10 earlier season years are kept. Tests written (`SeasonRollOverTests`), run in final session pass.
- [x] 2.2 Add the range queries the panel uses (This week, This season, All seasons as weekly points; table and top-complaint sums over a range). Verify with edit-mode tests that weekly sums equal daily sums and that This week has fewer points in the first days of a season year.
  - Notes: `ResortStatistics.Range(range)` gives the chart points (This week: up to 6 closed days of the current season year plus today; This season: every day plus today; All seasons: kept weeks plus the current season year summed into weeks), `Sum(range)` the table figures (All seasons from the season totals) and `TopComplaints(range, 5)`. Tests written (`StatisticsRangeTests`), run in final session pass.
- [x] 2.3 Add a size test: a resort with 50 lifts and 100 slopes run through 11 season years of scripted entries stays under 1 MB uncompressed in the save, and a step allocates nothing (scenario "Same result after reload" for determinism).
  - Notes: Size: `StatisticsSizeTests` scripts 50 lifts and 100 slopes with figures and complaints on every season day over 11 season years (10 kept earlier years plus a nearly full current year) and checks the serialised `StatisticsSnapshot` is under 1 MB. Allocation: a whole session step already allocates elsewhere (e.g. `FireFixedTimes`), so the test checks that the statistics recording calls of a step allocate nothing once the structures have figures today. Determinism ("Same result after reload") is covered by `StatisticsSaveTests` (3.1). Tests written, run in final session pass.

## 3. Saving

- [x] 3.1 Add `StatisticsSnapshot` (today so far, days, weeks, per-structure season totals, complaint kinds by name) to `SaveSnapshot`, take the next free `SaveFormat.Current`, and add a migration to empty history (design §7). Verify with edit-mode tests for "Round trip", "Older save" and "Same result after reload", and that the not-saved reflection test passes.
  - Notes: Took format **38** (identity migration `V37ToV38`; a null `Statistics` loads as empty history with today at the load date). Per-structure figures and counts are saved as packed `int[]` (`PackedArrayConverter`), complaint kinds through a name table. Added the v38 fixture with the explicit `WriteFixtures` (Refused fixtures rewritten as at every version; newer-v99 left as it was), `GameSession._statistics` mapped in `SaveCompletenessTests`, docs/engine.md versioning updated. Done before 2.3, whose size test needs the snapshot. Tests written (`StatisticsSaveTests`), run in final session pass.

## 4. Charts

- [ ] 4.1 If `game-play-finance-panel` has landed, move its line and bar chart elements to `Mogul.UI.Charts` (if not already there) and extend them; otherwise create them there. Add stacked bars with a pattern on one part, multi-line charts with line styles and a legend, a 44 reference px hit column, the value caption, Left/Right keyboard selection and an empty-history message (design §6). Verify with edit-mode UI tests for "Tap a bar", "Hover does nothing" and "First day of a new game".

## 5. Statistics panel

- [ ] 5.1 Add `StatisticsPanel` (uxml/uss/cs) in `Mogul.UI.Hud` with the tabs, range selector and Close, and register the Statistics entry through `ResortMenu.AddEntry` in `GameSceneController` after Finances. Verify with edit-mode UI tests for "Open the panel", "Switch range" and "Close".
- [ ] 5.2 Build the Visitors and Satisfaction tabs: arrivals stacked bars, peak visitors line, skill mix, reputation and value lines, day rating line only with ratings, top complaints list. Verify with edit-mode UI tests for "Season so far", "Complaints listed" and "No ratings".
- [ ] 5.3 Build the Lifts and Slopes tabs with their charts and sortable tables, and row selection through `WorldSelectionHub.Select` with the Show me camera move. Verify with edit-mode UI tests for "Ranked by use", "Unused slope", "Rank by complaints" and "Tap a lift".
- [ ] 5.4 Add live updates (once per game hour and at night, keeping tab, range, sort and selection). Verify with an edit-mode UI test for "Night passes while open".
- [ ] 5.5 Check the panel at 1280×720 at the largest UI scale and at 3840×2160 in both themes, by mouse, by touch simulation and by keyboard only. Verify the "Small window" scenario with a play-mode UI test and screenshots.

## 6. Docs

- [ ] 6.1 Add a pointer to the statistics panel and the complaint kinds in `docs/visitors.md` §11 and `docs/simulator.md` §11.
