# Proposal

> GitHub issue: [#78 [Game] - Statistics panel: visitor, satisfaction, lift and slope history charts and rankings](https://github.com/hexmasternl/mogul/issues/78)

## Why

The player only ever sees the resort's state **now**: the resort value panel shows today's value, reputation and a 7-night trend, the lift queues keep today's and yesterday's waits, and nothing remembers how many visitors came last week, which lift carries the most riders or which slope nobody skis. Without history the player cannot see trends or find weak spots, and cannot tell whether a new lift or a price change helped. `docs/visitors.md` §11 asks for visitors-per-day charts and skill-level distributions, and game plan §9 makes satisfaction and reputation the driver of arrivals. The finance panel (#46, `game-play-finance-panel`) covers money; this change covers everything else.

## What Changes

- **Statistics records (new):** the game records one **day entry** per game day: arrivals of stay guests and day visitors, the peak number of visitors in the resort, the skill-level mix of arrivals, the reputation and resort value after the nightly update, the average visitor day rating when visitors produce ratings, total lift rides and slope runs, and per lift (rides, boardings' total wait, peak wait, minutes carrying visitors of its operating minutes) and per slope (runs). Days outside the season are recorded with zero visitors, so a season's shape is visible.
- **Complaints (new):** a complaint counter per kind and place (lift or slope) per day. This change feeds two kinds the game already simulates: **long wait** (a boarding after more than 15 min in the queue) and **lift stopped** (each visitor queueing at or riding a lift when it breaks down or closes for safety). Later changes (visitor mood #60, reviews #79) add kinds through the same counter.
- **Bounded history:** daily entries are kept for the current season year (1 November – 31 October); at the season-year change they are compacted into weekly entries; at most the last 10 earlier season years are kept. Per-lift and per-slope totals are kept per season year.
- **Resort menu ▸ Statistics** opens a new **Statistics panel** with tabs **Visitors**, **Satisfaction**, **Lifts** and **Slopes**, and a range selector **This week / This season / All seasons**:
  - Visitors: stacked bars of arrivals per day (stay guests / day visitors), a line of the peak visitors in the resort, the skill-level mix of the range.
  - Satisfaction: lines of reputation and resort value per day, a line of the average day rating once ratings exist, and the top complaints of the range by kind and place.
  - Lifts: bars of total rides per day and a sortable table of every lift (rides, average wait, peak wait, uptime, complaints).
  - Slopes: bars of total runs per day and a sortable table of every slope (colour, runs, complaints).
- **Touch-first charts:** tapping or clicking a point or bar shows its date and value in a caption; charts are keyboard-focusable with Left/Right. Table headers sort on tap (tap again flips the order); tapping a row closes the panel, selects the lift or slope and moves the camera to it like Show me. No hover, no right-click, 44×44 reference-pixel targets, edge-anchored and scrolling inside the safe area.
- **Saving:** the statistics records are saved; the save format goes up one version and older saves start with empty history.

Out of scope: money charts (#46), the daily report and season summary, CSV export, slope condition and snow-base history (needs snowmaking/grooming), complaints from visitor mood and thoughts (#60) and reviews (#79), weather per day, comparing seasons side by side. This is beyond the MVP list (game plan §15).

## Capabilities

### New Capabilities

- `resort-statistics`: the daily statistics records (visitors, satisfaction, lift and slope use), the complaint counter, the season-year roll-over and compaction, the size limits, and saving them.
- `statistics-panel`: the Resort menu Statistics entry and the Statistics panel UI (tabs, range selector, charts with tap captions, sortable lift and slope tables, selecting a structure, touch and keyboard rules, live updates).

### Modified Capabilities

None. Saving the records follows the existing `save-game` rule that new state is added to the save.

## Impact

- **Code (simulation):** new `Mogul.Simulation.Statistics` (`ResortStatistics`, `DayEntry`, `WeekEntry`, `ComplaintKind`, `ComplaintCounter`). Hooks: arrivals in the visitor generator, boardings and waits in `VisitorSystem.Queues`/`LiftQueueStats`, rides in lift operation (shared with #46's ride count), slope runs in the visitor agents, lift status changes in `Maintenance.LiftCondition`, the nightly reputation update in `ResortValueService`, the day change in `GameSession`.
- **Code (UI):** `Mogul.UI.Hud.StatisticsPanel` (uxml/uss/cs) registered through `ResortMenu.AddEntry` in `GameSceneController`; line and bar chart elements drawn with `Painter2D`, shared with the finance panel (whichever change lands first puts them in a shared `Mogul.UI.Charts` place); row selection through `WorldSelectionHub.Select` and the Show me camera focus.
- **Saving:** a statistics snapshot in `SaveSnapshot`; `SaveFormat.Current` goes to the next free version with a migration to empty history.
- **Tests:** edit-mode tests for recording, complaints, roll-over and compaction, the size cap and the save round trip; UI tests for the panel, tabs, ranges, chart captions and table sorting and selection.
- **Docs:** `docs/visitors.md` §11 and `docs/simulator.md` §11 get a pointer to the statistics panel and the complaint kinds.
- **Related changes:** `game-play-finance-panel` (#46: charts and per-lift ride count, season year definition), `game-play-visitor-inspect` (#60: mood and thoughts can feed complaints and day ratings later), `game-ui-map-overlays` (#59: live queue times), #79 guest reviews feed. Other open changes also bump the save format; whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** "by segment" in the issue means by visitor kind (stay guest / day visitor) plus a skill-level mix; the 21 resort-value segments are too fine for a chart.
- **Assumption:** the satisfaction "score" is the reputation and the resort value; the average day rating line appears only once visitors produce day ratings (`ResortValueService.RecordDayRating` has no caller yet).
- **Assumption:** top complaints come from events the game already simulates (long wait over 15 min, lift stopped); mood, thoughts and reviews add kinds later.
- **Assumption:** lift uptime is the share of the lift's operating minutes (lifts open, in season) in which it carried visitors, so breakdowns, safety closures and servicing lower it.
- **Assumption:** a slope run is counted when a visitor reaches the end of a slope they skied; slope condition history waits for snowmaking/grooming.
- **Assumption:** the season year runs 1 November – 31 October, as in #46.
- **Assumption:** demolished lifts and slopes leave the tables; their rides, runs and complaints stay in the resort totals.
- **Assumption:** This week is the last 7 days including today so far; All seasons shows one point per week over every kept season year, the current one included (its days summed into weeks when drawn).
- **Open question:** should All seasons use monthly instead of weekly points for earlier season years?
- **Open question:** should the Visitors tab show the weather per day (`docs/visitors.md` §11)?
- **Open question:** is 15 min the right "long wait" threshold for a complaint? It matches the long-queue notification in `docs/simulator.md` §10.
