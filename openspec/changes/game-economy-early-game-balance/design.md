# Design

## Context

See proposal.md for the motivation. Current state on `development`:

- Every money value lives in `Content/Resources/Economy/balance.json` (`balance-parameters`). The visitor arrival numbers live in `VisitorTuning.CreateDefault` and `Content/Settings/VisitorSettings.asset`: `ArrivalShare` 0.24 and `Catchment` 600 since the stopgap in commit 7236728e (was 0.12 and 300). `docs/visitors.md` still quotes 0.12 and 300.
- The economic targets are checked on paper. `EconomyBalanceTests` and `FirstResortPlayThroughTests` assume 100 day visitors a day buying a Tl 45 pass, and count only two Button lifts, a T-bar (24 h) and one mechanic: Tl 2,390 a day against Tl 4,500.
- Costs that a real starter resort pays and the paper check leaves out: the parking lot (Tl 0.135 per space per hour, about Tl 194 a day for 60 spaces), the Lift pass office (Tl 8 an hour), accommodation (a Small Regular apartment Tl 15 an hour; options per day), road upkeep (Tl 0.02 per metre per hour), inspections, and the lifts running all night until #130 lands.
- Income limits at a young resort: reputation starts at 20 (factor 0.54), the season phase demand, the new-resort boost (3.0 on 1 November falling to 1.0 on 30 April), parking capacity (150 day visitors per default lot, turned-away visitors beyond it), and stay guests only from free beds.
- Lift passes have no value-for-money refusal yet: every served day visitor buys a 1-day pass (`lift-pass-sales`). Stay guests refuse nightly prices through the tolerance rule.
- `GameSession` can already be created headless in EditMode tests (for example `BuildCostTests`, `RunningCostTests`, `DemolitionTestWorld`).

## Goals / Non-Goals

**Goals:**
- Measure the early economy in the real simulation, not on paper.
- One reference starter resort and one report that shows where the money goes, per category and per day.
- Targets that make a passive starter resort clearly profitable in its first season without making growth trivial.
- Tune existing values only; keep every existing `balance-parameters` target green.

**Non-Goals:**
- New income sources or cost types, pass value-for-money refusals, dynamic pricing.
- Usage-based upkeep models beyond lifts stopping outside opening hours (#130).
- A player-facing price advisor or difficulty levels.
- Moving the visitor tuning into `balance.json`.

## Decisions

### D1. Measure after #130

`game-play-lift-opening-hours` (#130) stops lifts outside 08:30 to 17:30, which cuts lift running cost by about 60 % on its own. Tuning before it would overcorrect. Task 0.1 checks it is archived before any measurement.

### D2. The starter resort as a fixture on the shipped map

A `StarterResort` fixture in the test support code holds the structure list and world positions on the shipped map (lower slopes and valley next to the main road). The runner places each structure through the same build-tool validation and `CostCalculator` the player's build uses, and charges the ledger. A refused placement fails with the structure and the validation reason, so a map change shows up as a clear message instead of a silently different resort.

*Alternative considered:* inject structures straight into the session state. Rejected: it would skip validation, prices and the road connection, which are part of what is being measured.

### D3. A headless season runner

`StarterResortRun` creates a new `GameSession` with the shipped balance and visitor tuning and a fixed seed, builds the fixture, hires one mechanic, then advances simulated time day by day to 30 April 2027 using the same stepping as play (including the night fast-forward), without views. After each day change it reads the day's totals from `FinanceRecords` (per category), the visitor counts (day visitors, stay guests, turned away) and the reputation, and appends a row. Determinism follows from the session's seeded systems (`visitor-arrivals` "Arrivals are deterministic", seeded weather).

The step size is the largest the simulation allows without changing results ("Same result at any speed" in `running-costs` and `finance-records`). If a full season is too slow for the regular test run, the full run gets its own NUnit category (`Balance`), and the regular suite runs a 14-day January slice (from a run that starts 1 November but only asserts on the slice, or from a saved mid-season state if that proves faster).

### D4. The report

A `StarterResortReport` holds the daily rows, season totals and the target summary. It writes CSV (one header row, one row per day, a totals row, then the targets). An editor menu item, `Mogul ▸ Balance ▸ Run starter resort season`, runs it and writes `Logs/starter-resort-<timestamp>.csv` under the project folder, logging the path. The menu item is editor-only, so no player build carries it.

### D5. Targets in one record

`StarterResortTargets` holds `MinIncomeToCostRatio` 1.5, `MinPositiveDayShare` 0.75, the window 15 December to 15 March, and the upper bound "below the price of a 1,000 m fixed-grip Double" (read from the balance file, Tl 1,300,000 today). Both the test and the report read it, so tightening a target after a playtest is a one-line change.

### D6. Tuning order

Measure first (task 3.1), then adjust in this order, re-running after each step and stopping as soon as the targets hold:

1. Remaining around-the-clock costs that the report shows as the biggest drains (likely parking per space, pass office, small accommodation running costs).
2. Lift running costs per hour, keeping the lift tier order the balance check enforces.
3. Arrivals: `Catchment`, `ArrivalShare`, and the reputation growth rate (how fast a young resort's demand rises).
4. Default pass prices, last, because they also move the resort value's value-for-money factor.

Every step keeps the existing `balance-parameters` checks green (tier order, round prices, affordable start, something to save up for, accommodation targets, new resorts can let their beds). If the upper bound fails (too much profit), pull back the last step instead of adding costs.

### D7. Paper target follows the starter resort

"Pays its way" now counts the starter resort's daily running costs (lifts for the lift opening hours, buildings, parking and road for 24 h, one mechanic) against 60 % of 100 default 1-day passes. It stays a fast paper check next to the slow simulated run, and catches gross mistakes in a balance edit before the season run is done.

## Risks / Trade-offs

- **Run time.** A simulated season with hundreds of visitors may take minutes in EditMode. → Separate `Balance` category for the full run, a short slice in the regular suite (D3).
- **Fixture breaks on map edits.** → Clear failure naming the structure and reason (D2); positions are easy to move.
- **Passive player bias.** The targets describe a resort where the player changes nothing; an active player does better, which is intended.
- **Overfitting to one resort.** Tuning to one layout can make other early layouts worse or too easy. → The upper bound and the existing paper targets limit how far values can move; a playtest follows.
- **Saves.** Rates change for loaded games too; balances are kept (`balance-parameters` "Loaded when a session starts").

## Migration Plan

No save format change. Balance values are read from the file at session start, so existing saves pick up the new rates on load.

## Open Questions

- Should building running costs drop while a building has no guests, the way a stopped lift costs nothing?
- Should `ResortValueTuning.CatchmentPotential` (500) follow the doubled catchment? Unchanged unless the run shows the resort value is off.
- Should the visitor arrival numbers move into `balance.json`?
- Are 1.5 ×, 75 % and the Double's price the right first targets? To be tightened after a playtest.
