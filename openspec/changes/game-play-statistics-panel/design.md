# Design

## Context

The simulation keeps only current figures: `LiftQueueStats` (wait, peak today, today's and yesterday's wait totals), `Reputation` (value plus a 7-night ring), `ResortValueService` (value, reasons), `LiftCondition` (status). The visitor generator creates stay guests and day visitors each morning; the agents ride lifts and ski slopes over the resort network. Nothing is kept beyond yesterday. `game-play-finance-panel` (#46) introduces the season year, a per-lift ride count and `Painter2D` charts with tap captions; this change builds on the same ideas.

**Goals:** a compact daily history of visitors, satisfaction and lift and slope use; a size that stays bounded over many seasons; a panel that shows trends and ranks lifts and slopes, fully usable by touch.

**Non-goals:** money (finance panel), per-visitor history, slope condition, reports and export.

## Decisions

### 1. Records: `ResortStatistics` in `Mogul.Simulation.Statistics`

A per-session `ResortStatistics` owns:

- `Today`: a `DayEntry` being filled.
- `Days`: the completed `DayEntry`s of the current season year (at most 366).
- `Weeks`: `WeekEntry`s of earlier season years, grouped per season year; at most 10 season years (oldest dropped first).
- `SeasonTotals`: per season year, per lift and per slope totals (rides or runs, wait sum, boardings, operating and carrying minutes, complaints per kind), for the kept season years.

`DayEntry` (a struct with fixed fields plus small per-structure arrays):

| Field | Source |
| --- | --- |
| Date | game clock day index |
| StayArrivals, DayArrivals | visitor generator, when a visitor is created |
| ArrivalsBySkill[5] | same, by `VisitorSkill` |
| PeakInResort | max of visitors present, sampled each simulation step (cheap: a count kept by `VisitorRegistry`) |
| Reputation, ResortValue | after the nightly update (`ResortValueService` raises `Changed` after `Night`) |
| DayRatingSum, RatedVisitors | `RecordDayRating` (no caller yet; the line shows only when RatedVisitors > 0) |
| Rides, Runs | totals |
| Per lift: Rides, Boardings, WaitSeconds, PeakWait, OperatingMinutes, CarryingMinutes | queues and lift operation |
| Per slope: Runs | visitor agents |
| Complaints: list of (kind, place, count) | complaint counter |

`WeekEntry` holds the same totals summed over 7 days (Monday–Sunday weeks, the first and last week of a season year may be short), with Reputation and ResortValue as the value of the last day of the week, and PeakInResort as the week's maximum.

Per-structure figures inside day entries are keyed by `StructureRef`, kept in sorted small arrays so a day with no activity on a lift stores nothing for it.

### 2. Day boundary

The game day runs 08:00 to 21:00 (`game-clock`). The day entry is closed at the nightly update, after the reputation update, so reputation and value belong to the day they judged. `ResortStatistics.OnNight(date)` is called from the session's nightly work after `ResortValueService.Night`. It appends `Today` to `Days`, and when the new day is 1 November it compacts `Days` into weeks for that season year, moves them to `Weeks`, rolls `SeasonTotals`, and drops season years beyond 10. Fast-forwarding many days calls it once per day.

Days outside the season are still recorded (zeros for visitors and rides), so This season covers the whole season year.

### 3. Complaints

`ComplaintKind` is an enum that is only ever appended to (saved by name). This change adds `LongWait` and `LiftStopped`. `ResortStatistics.Complain(kind, place, count = 1)` increments today's counter. Sources:

- `LongWait`: when a visitor boards after more than `LongWaitMinutes` (15, tuning) in the queue, place = the lift.
- `LiftStopped`: when a lift's status leaves Running for Broken down or Closed for safety, count = visitors in its queue plus riders on it, place = the lift.

The top complaints list sums the range by (kind, place), sorts by count, and shows the top 5 with plain text ("Waited over 15 min at Dorfbahn — 42").

### 4. Lift uptime

Operating minutes: game minutes in which the lifts are open (resort open, in season, within lift opening hours). Carrying minutes: the subset in which the lift's status lets it carry visitors (`lift-queues`: not Stopped). Uptime = carrying ÷ operating, shown as a percentage, or "—" with no operating minutes. Counted on the minute clock in the lift step so the cost is one comparison per lift per step.

### 5. Ranges

| Range | Points | Source |
| --- | --- | --- |
| This week | the last 7 days, today so far as the last point | `Days` + `Today`; in the first days of a season year it shows fewer than 7 points |
| This season | one per day from 1 November to today | `Days` + `Today` |
| All seasons | one per week over every kept season year | `Weeks` + current `Days` summed into weeks |

Tables and top complaints sum over the same range; for All seasons they use `SeasonTotals`.

### 6. Panel

`StatisticsPanel` (uxml/uss/cs) in `Mogul.UI.Hud`, registered through `ResortMenu.AddEntry` after Finances. It is edge-anchored like the resort value panel, scrolls inside the safe area, closes with Close, tapping outside, or Escape, and follows the one-top-popup rule of `resort-menu`.

- Tabs and range buttons: segmented controls with 44×44 targets; the selection is marked by more than colour (underline and bold).
- Charts: the line and bar chart elements from #46 (`generateVisualContent` / `Painter2D`, at least 160 reference px tall, 4 labelled y ticks, x labels of day numbers or month initials). If #46 has not landed, this change creates them in `Mogul.UI.Charts` and #46 reuses them. Stacked bars get a pattern on one part so stay/day does not depend on colour; multi-line charts get a legend with line styles (solid, dashed).
- Hit-testing: on pointer down, the column under the pointer (at least 44 reference px wide; with more points than fit, the nearest point in the column) is selected and the caption under the chart reads "Tue 14 Jan · 312 arrivals (198 stay, 114 day)". Keyboard: focusable, Left/Right move the selection.
- Tables: header buttons sort; tapping the sorted column flips direction, shown by an arrow glyph. Rows are 44 px tall; tapping one closes the panel and selects the structure through `WorldSelectionHub.Select` with the Show me camera move.
- Live: while open, the panel redraws once per game hour and when the day closes, not every frame.

### 7. Saving

`StatisticsSnapshot` in `SaveSnapshot`: today's entry, `Days`, `Weeks`, `SeasonTotals`, with structures saved by `StructureRef` and complaint kinds by name. `SaveFormat.Current` goes to the next free version; the migration gives older saves empty history with `Today` starting at the load moment. Size bound: 366 day entries plus 10 × 53 week entries plus per-structure totals; a large resort (50 lifts, 100 slopes) stays well under 1 MB uncompressed, checked by a test.

## Risks / Trade-offs

- **Per-step cost:** sampling the visitor count and the lift minutes every step adds a little work; both are counters with no allocation. A test runs a busy day at the highest speed and checks no allocation in the step.
- **Two charts implementations:** if #46 and this change are applied in parallel, they could both create chart elements. Mitigation: the tasks tell whichever lands second to reuse the first.
- **Demolished structures:** their per-structure data stays in the day entries (needed for exact totals) but is hidden from tables; season totals for removed structures are dropped at the season-year change.
- **Day ratings do not exist yet:** the line is hidden until there is data, rather than showing a flat zero.

## Open Questions

- Weekly or monthly points for All seasons.
- Weather per day on the Visitors tab.
- The 15 min long-wait threshold.
