# Tasks

## 0. Dependency

- [x] 0.1 Check that `game-play-lift-opening-hours` (#130) is archived, so lifts stand still outside 08:30 to 17:30 and the `lift-opening-hours` spec exists on `development`. If it is not, apply and archive it first. Verify by finding `openspec/specs/lift-opening-hours/spec.md` on `development`.

## 1. Reference starter resort

- [x] 1.1 Add the `StarterResort` fixture (D2): structure list and positions on the shipped map for two 400 m Button lifts, one 640 m T-bar, four 600 m slopes, a default Parking lot with road to the main road, a Lift pass office and a Small Regular apartment, plus one mechanic, default prices and research None. Verify with EditMode tests for *Contents* and *Affordable* (`starter-resort-economy`).
- [x] 1.2 Build the fixture into a new headless `GameSession` through the normal build validation and pricing, failing with the structure name and reason on a refused placement. Verify with EditMode tests for *Valid placements* and *Map changed* (move one station to a spot that is too steep).

## 2. Season run and report

- [x] 2.1 Add `StarterResortRun` (D3): seeded new game, build the fixture, hire the mechanic, step simulated time to 30 April 2027 and collect a row per day from finance records, visitor counts and reputation. Verify with EditMode tests for *Whole season* and *Deterministic*, the full run in the `Balance` category and a 14-day January slice in the regular suite; record the run time in the PR.
- [x] 2.2 Add `StarterResortReport` and `StarterResortTargets` (D4, D5): daily rows, season totals, the target summary and CSV output. Verify with EditMode tests for *One row per day*, *Totals add up* and *Target summary*.
- [x] 2.3 Add the editor menu item `Mogul ▸ Balance ▸ Run starter resort season` that runs the season and writes the CSV under `Logs/`, logging the path. Verify with an EditMode test for *Export from the editor* (calls the menu method and checks the file exists and has a row per day), and a compile of the editor assembly.

## 3. Measure and tune

- [x] 3.1 Run the season with the current shipped values and record the baseline in the PR: season totals per category, positive-day share, income-to-cost ratio, reputation curve and the biggest cost drains. Verify by attaching the CSV summary to the PR description.
- [x] 3.2 Tune `balance.json`, `VisitorTuning.CreateDefault`, `VisitorSettings.asset` and, if needed, the reputation growth rate, in the order of D6, until the targets hold. Verify with EditMode tests for *Season income*, *High-season days* and *Not a cash machine* (`starter-resort-economy`, `Balance` category) and the full existing `EconomyBalanceTests` suite (tier order, rounding, affordable start, accommodation targets, new resorts can let their beds).
- [x] 3.3 Keep the code defaults and the settings asset in step for every visitor tuning value changed. Verify with the existing test that compares `VisitorTuning.CreateDefault` with `VisitorSettings.asset` (or add one if none exists).

## 4. Paper target

- [ ] 4.1 Update the "Pays its way" check in `EconomyBalanceTests` and the money run in `FirstResortPlayThroughTests` to the starter resort's daily running costs with lifts counted for the lift opening hours (D7). Verify with EditMode tests for *Reference resort covers its running costs* and *Lifts count only their opening hours* (`balance-parameters`).

## 5. Docs

- [ ] 5.1 Update `docs/financial.md` §11 (a first season, roughly) with the starter resort, the tuned numbers and the simulated targets, and `docs/visitors.md` with the current arrival share and catchment. Verify by reading both against `balance.json` and `VisitorTuning.CreateDefault`.

## 6. Check

- [ ] 6.1 Run the full EditMode suite including the `Balance` category, and a short hand playtest of the starter resort into January to confirm the money pill rises day by day. Verify by noting both results in the PR.
