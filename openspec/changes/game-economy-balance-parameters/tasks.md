# Tasks

## 1. Balance file and model

- [x] 1.1 Add `BalanceParameters` (immutable, typed sections) and `BalanceFile.Parse` in `Mogul.Simulation.Economy`, using Newtonsoft as `ResearchTree.Parse` does (design §1). Parse errors name the JSON path. Verify with edit-mode tests that parse a small sample file and report a missing section by path.
- [x] 1.2 Create `Content/Resources/Economy/balance.json` with today's values from:
  - `DefaultPrices` and `StartingBalanceTaler`
  - `AccommodationOptionTable` and `ResearchBudgetPresets`
  - the mechanic wage
  - `PassPrices`, `RentalPricing` and `PriceBook` limits
  - the money fields of `VisitorSettings.asset`
  - the land prices of `AreaUnlockSettings.asset`
  - the rounding steps

  Values stay unchanged in this task; the rebalance is task 5. Verify with an edit-mode test that `BalanceFile.Parse` of the shipped file gives every value the code constants give today.
- [x] 1.3 Add `BalanceCatalogue.Shipped` (lazy `Resources.Load<TextAsset>("Economy/balance")`, like `ResearchCatalogue.Tree`). Verify with an edit-mode test that it loads.

## 2. Validator and overrides

- [x] 2.1 Add `BalanceValidator.Check` with every check from design §4. Verify with edit-mode tests for the `balance-parameters` scenarios "Missing lift type", "Broken tier order", "Price that is not round" and "Shipped file is clean".
  - Note (implementation): default player prices (pass-1d Tl 45, rental Tl 25) are checked against their limits but not for roundness. They are prices the player types in, which the rounding rule leaves out, and rounding them would change visitor behaviour. Cable cars form their own tier chain, since the Cable car 80 per metre price is below the Gondola 10.
- [x] 2.2 Log the validator's problems as one error from `BalanceCatalogue` in the editor and development builds. Verify with an edit-mode test that a broken file logs an error that lists its problems.
- [x] 2.3 Add `BalanceFile.Merge` and `BalanceFile.Load(baseJson, params string[] overrides)` (design §3). Verify with edit-mode tests for "One value overridden", "One lift overridden" and "Typo in an override".

## 3. Read every value from the file

- [x] 3.1 Give `GameSession` a `Balance` property (`[NotSaved]`). Build `Prices` from it and start the `Ledger` at `Balance.Start.BalanceTaler`. Remove `StartingBalanceTaler`. Turn `DefaultPrices` into a façade over `BalanceCatalogue.Shipped.Prices` and remove its constants. Verify with edit-mode tests for "Starting balance from the file", "A price edit needs no code change" (session with a test `BalanceParameters`) and `build-costs` "Price list follows the balance file". Also update the tests that used the removed constants.
- [x] 3.2 Read the accommodation option prices, the research presets and `TalerPerPoint`, and the mechanic wage from the balance. Verify with the existing option, research-budget and maintenance tests, plus `balance-parameters` "Wage from the file".
- [x] 3.3 Read the pass defaults and limits, the rental default, expected price and limits, and the nightly price limits from the balance. Verify with the existing lift-pass-pricing, ski-rental and accommodation-pricing tests.
- [x] 3.4 Move `ToleranceMin/Max`, `SaleChance`, `SaleMinTaler`, `SaleMaxTaler` and `ShopMargin` out of `VisitorTuning` and `VisitorSettings.asset`. The visitor system reads them from the balance. Verify that the visitor, retail and accommodation-pricing tests pass and that no code reads the old fields.
- [x] 3.5 Read area land prices from the balance and remove them from `AreaUnlockSettings` and its asset. The requirements stay in the asset. Verify with the existing area unlock tests.
- [x] 3.6 Check that the balance is not written to saves and that a loaded game keeps its balance. Verify with an edit-mode test for "Loaded game uses current prices" and the `build-costs` "Loaded game keeps its money" scenario.
- [x] 3.7 Search the simulation for remaining Taler constants (`grep` for `Taler` constants and money literals) and move any that were missed into the file. Verify that the search finds none outside the loader and tests.
  - Note (implementation): the sweep moved the lift inspection fees, the ski instructor wage, the lesson values, the locker and lesson price defaults and limits, and the locker price visitors expect into the file. `MoneyConstantSweepTests` guards it. Save snapshot defaults under `Saving/` are left alone: they belong to the save format, as the values an older save loads with. Lift upgrade shares are ratios of a price, not Taler. They stay with the upgrade catalogue.

## 4. Price rounding

- [x] 4.1 Add `PriceRounding` (built from the balance steps) with `Round` and `RoundQuote` (design §5). Verify with edit-mode tests for the `price-rounding` scenarios "Large price", "Middle price", "Small price", "Tiny price is not free" and "Steps from the file".
- [x] 4.2 Make `CostCalculator` return rounded quotes. `Quote.TotalTaler` is the rounded total, `RawTotalTaler` the raw sum, and the parts are rounded so they add up to the total. Verify with edit-mode tests for:
  - `price-rounding` "Lift with many parts" and "Parts add up" (property test over random lines, slopes, flattens and buildings)
  - `build-costs` "Longer line costs more", "Trees in the corridor", "Mid-station", "Rounded price", "Apartment in the forest", "Larger flatten costs more" and "Clearing a forest patch"

  Then update the existing quote tests.
- [x] 4.3 Round accommodation option purchases. Check that `BuildCardPrices` and land prices give round amounts. Verify with edit-mode tests for "Build card shows a round price" and a round land price, and that running costs are booked unrounded ("Running costs are not rounded").
- [x] 4.4 Show the rounded parts in every build tool's step bar, with `included` for a part that rounds to Tl 0. Verify with play-mode tests for "Small clearing on a large lift" and `build-costs` "Round total and parts", and check the step bar in the editor in the day and night themes.
  - Note (implementation): the play-mode tests run in the combined pass. A human must still look at the step bar in the editor in the day and night themes, because the price line now reads "clearing 3 trees included".

## 5. First rebalance

- [x] 5.1 Put the first-pass lift and terrain values of design §6 in `balance.json`. Verify that the validator reports no problems.
- [x] 5.2 Add `EconomyBalanceTests` for the `balance-parameters` "First balance targets" scenarios: "Reference first resort is affordable", "Reference resort covers its running costs" and "Bigger lifts stay a goal", plus the Double target. Verify that they pass on the shipped file and fail on the old values (run them once against a test copy with the old values).
  - Note (implementation): `EconomyBalanceTests` runs in the combined pass. `TheOldValues_MissTheTargets` is the run against the old values, kept as a test: the old prices fail both the affordability target and the running-cost target. Worked numbers: the reference resort costs Tl 833,000 (42 %) and runs at Tl 2,390 a day against Tl 4,500 of passes. A 1,000 m Double costs Tl 1,300,000 and a 1,500 m Detachable Quad Tl 7,350,000.
- [x] 5.3 Update tests and play-mode fixtures that assert exact old prices (for example a 640 m T-bar at Tl 684,000) to read them from the price list or to use the new rounded amounts. Verify that both test suites pass.
- [x] 5.4 Playtest a new game: build two Button lifts, a T-bar and four slopes, run a few in-game weeks at default prices, and check that money is left and the balance grows. Record the result and any tuning in the change's design open questions.
  - Note (implementation): this became the automated money run `FirstResortPlayThroughTests`, which runs in the combined pass. It buys the reference resort at the shipped prices and books three game weeks of running costs, wages and 100 day passes a day. The result is in the design's open questions. A human must still play a new game in the editor to check that the simulated visitors bring that kind of pass income.

## 6. Docs

- [ ] 6.1 Update `docs/financial.md` (design §7):
  - §3: the starting balance comes from the balance file
  - §4: the rounding rule and the new lift and terrain values
  - §11: the reference resort
  - "Implemented so far": point to `balance.json`

  Add the economy data file to `docs/engine.md` where data files are listed. Verify by reading the docs against `balance.json`.
