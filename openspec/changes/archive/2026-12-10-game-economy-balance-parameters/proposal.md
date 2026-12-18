# Proposal

> GitHub issue: [#104 [Game] - Economy balance: a tunable parameters file, a first rebalance and round prices](https://github.com/hexmasternl/mogul/issues/104)

## Why

The economy is out of balance. Three small tow lifts and a few slopes use up the whole starting balance of Tl 2,000,000, and lift-pass income only just covers the lifts' running costs, so there is no room to grow. A 640 m T-bar costs Tl 684,000. Clearing costs Tl 400 a tree and earthworks Tl 25 a m³, so a slope through forest quickly costs six figures. Tow lifts cost their running cost every hour the drive runs, night included.

Every balancing pass today is a code change. The economic numbers sit in many places:

- `DefaultPrices` and `GameSession.StartingBalanceTaler`
- `AccommodationOptionTable` and `ResearchBudgetPresets`
- `MaintenanceSystem.WageTalerPerDay`
- `PassPrices`, `RentalPricing` and `VisitorTuning`
- `AreaUnlockSettings`

Prices are also computed to the Taler, so a lift can cost Tl 681,651. That reads as a calculation rather than a price.

## What Changes

- **Balance file:** one JSON file, `Content/Resources/Economy/balance.json`, holds every economic value of the game, read once when a session starts:
  - the starting balance
  - lift, building, option, clearing, earthworks, slope and land prices
  - running costs, the mechanic wage and research money
  - the money-related visitor numbers
  - default player prices and price limits
  - the rounding steps

  The research tree already works this way (`research-tree.json`). Code reads the values from the parsed file instead of constants.
- **File check:** a validator reports every problem in the file (missing catalogue id, zero or negative price, broken lift-tier or size order, a fixed price that isn't round) in the editor and development builds. An edit-mode test runs it on the shipped file.
- **Overrides:** a partial override document can be merged over the base file. It changes only the values it names, so later resort templates need no full copy. No templates are made in this change.
- **Price rounding:** every one-off price the player sees and pays is rounded once, at the end, to a step that fits its size:
  - nearest 1,000 from Tl 100,000
  - nearest 100 from Tl 1,000
  - nearest 10 below that
  - a price that isn't zero never rounds to Tl 0

  This covers:
  - build quotes (lifts, slopes, flattens, buildings)
  - accommodation options
  - build card prices
  - land prices

  The step bar's parts are shown on the same step and add up to the rounded total. The steps live in the balance file.
- **First rebalance:** tow lifts, slopes, clearing and earthworks become cheaper. Small-lift running costs drop. Higher lift tiers are retuned so the price order still holds and they stay something to save up for. The starting balance stays Tl 2,000,000. An automated reference-resort check guards the targets:
  - two Button lifts, one T-bar and four slopes cost at most 60% of the starting balance
  - their daily running cost (plus one mechanic) is covered by 100 day visitors at the default 1-day pass price
- **Docs:** `docs/financial.md` gets the new numbers, the rounding rule and the balance file.

## Capabilities

### New Capabilities
- `balance-parameters`: the balance file. Covers what it holds, loading it at session start, the file check, partial overrides, and that the economy reads its numbers from the file.
- `price-rounding`: the rounding rule for one-off prices, its steps, and how quotes and their parts are rounded.

### Modified Capabilities
- `build-costs`:
  - the price list comes from the balance file
  - lift, building and terrain-edit prices are rounded at the end
  - the step bar shows rounded parts that add up to the total
  - the starting balance comes from the file
  - the scenarios use the rebalanced numbers

## Impact

- **Code:** `Mogul.Simulation.Economy`:
  - new `BalanceParameters`, `BalanceFile` loader and merge, `BalanceValidator`, `PriceRounding`
  - `DefaultPrices`, `PriceList`, `CostCalculator`, `Quote`, `BuildCardPrices`

  Also `GameSession.Economy`, `AccommodationOptionTable`, `ResearchBudgetPresets`, `MaintenanceSystem.Mechanics`, `PassPrices`, `RentalPricing`, `VisitorTuning` (the money fields) and `AreaUnlockSettings` (land prices). The step bar price text in the build tools changes too.
- **Content:** new `Content/Resources/Economy/balance.json`. The money fields leave `VisitorSettings.asset`, and the land prices leave `AreaUnlockSettings.asset`.
- **Tests:** tests that use price constants read them from the parsed balance file. New edit-mode tests cover the loader, the merge, the validator, rounding and the reference resort.
- **Saves:** no format change. The balance file is a rule of the game, as the price list already is (`NotSaved`). A loaded game keeps its balance and uses the current prices.
- **Other open changes:** changes that add prices (`game-play-lift-upgrades`, `game-play-snowmaking`, `game-play-demolish-move-structures`, `game-play-area-unlocks` and others) should put their values in the balance file and use the rounding helper once this change lands.
- **Related issues:** #46 (finance panel shows the effect), #48 (pass types and peak pricing, out of scope), #47 (loans, out of scope), #98 (T-bar from the start).

## Assumptions & open questions

- **Starting balance** stays Tl 2,000,000. The rebalance lowers costs instead of raising the starting money.
- **Rounding scope:** rounding covers one-off prices only. It does not cover:
  - hourly running costs (accrual rates)
  - income amounts (shop sales, margins)
  - prices the player types in (lift passes, nightly prices, rental), whose defaults are round

  Open: should hourly rates shown in details panels be round as well?
- **Lift upkeep** stays a cost per running hour. A fixed daily part waits for lift opening hours. Open: add opening hours so lifts stop costing at night?
- **Visitor behaviour numbers** (arrivals, speeds, queues) stay in `VisitorSettings.asset`. Only the money-related ones move.
- **Final numbers** come from playtesting. This change ships a first pass plus a check that keeps its targets.
