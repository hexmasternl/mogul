# Proposal

> GitHub issue: [#132 Early-game economy: making money is far too hard (lift-pass income barely covers upkeep)](https://github.com/hexmasternl/mogul/issues/132)

## Why

A small, sensibly built starter resort ends most days at about zero, so the player never saves up to grow and the core loop (game plan §4: build, earn, expand) stalls. The only economic targets today are on paper: `balance-parameters` "Pays its way" assumes 100 day visitors and counts only three lifts and a mechanic, so it misses the parking, pass office, accommodation and road costs a real starter resort carries and the visitor numbers the simulation actually produces. Doubling arrivals (commit 7236728e) was a stopgap; the economy needs a measured balance pass with a target that holds in the real simulation.

## What Changes

- **Reference starter resort.** One definition of a small, sensible first resort: the reference first resort (two 400 m Button lifts, one 640 m T-bar, four 600 m slopes) plus one default Parking lot on the main road, one Lift pass office, one Small Regular apartment and one hired mechanic, at default prices, research budget None.
- **First-season run.** An automated run builds the starter resort on the shipped map through the normal build rules and runs the real simulation from 1 November 2026 to 30 April 2027, deterministically, without player actions.
- **Daily money report.** Per day: income and expense per finance category, day visitors, stay guests, turned-away visitors and reputation; plus season totals. Developers run it from an editor menu and get a CSV file.
- **Profit targets.** Checked from the run: season income at least 1.5 × running costs and wages; at least 75 % of the days from 15 December to 15 March positive; the season result below the price of a 1,000 m fixed-grip Double, so bigger lifts stay a goal.
- **Tuning.** `balance.json` and the visitor tuning are adjusted (lift and building running costs, parking and road upkeep, catchment, reputation growth, default pass prices) until the targets hold, without breaking the existing `balance-parameters` targets. The doubled `ArrivalShare` (0.24) and `Catchment` (600) are the starting point.
- **Paper target updated.** "Pays its way" counts the lifts for the lift opening hours instead of 24 game hours, and the starter resort's full running costs instead of the lifts alone.
- **BREAKING** (balance): prices, running costs or visitor numbers change; existing saves keep their balance but earn and pay at the new rates.

## Capabilities

### New Capabilities
- `starter-resort-economy`: the reference starter resort, the simulated first-season run, its daily money report and the profit targets it must meet.

### Modified Capabilities
- `balance-parameters`: "First balance targets" — "Pays its way" uses the lift opening hours and the starter resort's full running costs.

## Impact

- **Code:** a starter-resort fixture and a headless season runner over `GameSession` (build tools' validation, `VisitorSystem`, weather, reputation, running costs, finance records); an editor menu that writes the report as CSV; EditMode tests for the targets (`EconomyBalanceTests`, `FirstResortPlayThroughTests` updated).
- **Data:** `Content/Resources/Economy/balance.json`, `VisitorTuning.CreateDefault` and `Content/Settings/VisitorSettings.asset`; possibly `ResortValueTuning` (reputation growth).
- **Docs:** `docs/financial.md` §11 (a first season, roughly) and `docs/visitors.md` (arrival share and catchment numbers).
- **Dependencies:** apply after `game-play-lift-opening-hours` (#130), which stops lifts outside 08:30 to 17:30 and so removes about 60 % of lift running cost; the balance is measured with that in place. The "Pays its way" delta refers to its `lift-opening-hours` capability.
- **Tests:** the full-season run is slow, so it runs in its own test category; a short January slice runs in the regular suite.

## Assumptions & open questions

- **Assumption:** applied after #130; lifts stand still and cost nothing outside the opening hours.
- **Assumption:** one Small Regular apartment is the starter resort's accommodation, because the start money does not stretch to several chalets next to the lifts and slopes.
- **Assumption:** the doubled arrival values are the starting point of the tuning and may move again.
- **Assumption:** the player changes nothing during the run, so the targets describe a passive starter resort; an active player should do better.
- **Assumption:** the target numbers (1.5 ×, 75 %, below a Double's price) are first values, kept in one place so the team can tighten them after a playtest.
- **Open question:** should building running costs (hotels, apartments) drop while a building has no guests, the way a stopped lift costs nothing? Not part of this change.
- **Open question:** should `ResortValueTuning.CatchmentPotential` (500) follow the doubled catchment? Left unchanged unless the run shows the resort value is off.
- **Open question:** should the visitor arrival numbers move into `balance.json` with the other money values? Left in the visitor tuning for now.
