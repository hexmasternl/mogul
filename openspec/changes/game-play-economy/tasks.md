# Tasks

## 1. Price list

- [x] 1.1 Add `Mogul.Simulation.Economy` with `PriceList`, `LiftPrice`, `BuildingPrice` and the `DefaultPrices` table from design §2, keyed by catalogue ids
- [x] 1.2 Edit-mode tests: every tow, chair, detachable, hotel and apartment type has an entry; the ordering rules of build-costs "Bigger and more luxurious costs more" hold

## 2. Quotes and ledger

- [x] 2.1 Add `Quote` (total and labelled parts) and `CostCalculator` with `QuoteTowLine`, `QuoteApartment` and `QuoteFlatten`, using the session's tree and rock clearing counts
- [ ] 2.2 Add `Ledger` (`CanAfford`, `Charge`, `Book`) and the `Affordability` result; move `BalanceTaler` behind it
- [ ] 2.3 Session build methods (tow lift, apartment, flatten) take the quote, re-check affordability and charge in the same call
- [ ] 2.4 Edit-mode tests: lift price grows with length by the per-metre price; trees and rocks are counted; a larger flatten costs more; charging takes exactly the quote; unaffordable and negative-balance builds are refused

## 3. Running costs

- [ ] 3.1 Accrue running costs per simulation step for running lifts and standing buildings; book whole Taler each game hour with remainder carry
- [ ] 3.2 Edit-mode tests: one-hour booking of two lifts; half-hour share for a lift built mid-hour; stopped lift costs nothing; same balance at two game speeds; booking may overdraw; 1,000-hour drift test

## 4. Build tools

- [ ] 4.1 `BuildStepBar` shows a price line with parts and the affordability reason (warning icon and text), after placement reasons
- [ ] 4.2 Tow lift tool: quote on every preview change, show it, disable Confirm when unaffordable, pass the quote on Confirm
- [ ] 4.3 Apartment tool: the same for Place
- [ ] 4.4 Terrain editor: the same for Confirm; drop the free-flatten behaviour (see design §7 for the spec)
- [ ] 4.5 Play-mode tests: step-bar price follows the T-bar top station; Confirm disabled with too little money; balance drops by the shown price

## 5. HUD

- [ ] 5.1 Game scene status source reads the balance from the session; debug panel nudges go through the ledger
- [ ] 5.2 Play-mode test: building a lift updates the money pill without a flash; an hourly booking updates it

## 6. Lift passes

- [ ] 6.1 Add `PassPrices` with the four stable ids, defaults and 0–999 clamping
- [ ] 6.2 Add the Lift passes entry to the Resort menu and the Lift passes panel (UXML/USS from design-system tokens): name, price field, − / + buttons, price per day, Apply and Cancel, 44 × 44 px targets
- [ ] 6.3 Suspend game shortcuts while a price field has focus
- [ ] 6.4 Edit-mode tests for clamping and price per day; play-mode tests for touch-only editing, Apply and Cancel

## 7. Saving

- [ ] 7.1 Extend `EconomySnapshot` with pass prices, accrued running cost and seconds into the hour; capture and restore them
- [ ] 7.2 Bump the save version with a migration that fills defaults
- [ ] 7.3 Tests: pass prices and mid-hour accrual survive a save and load; an older save loads with default prices

## 8. Docs and wrap-up

- [ ] 8.1 Update `docs/financial.md` §12 to list the price list, running costs and pass prices as implemented
- [ ] 8.2 Before archiving, resolve the terrain editor's "Flattening is free for now" requirement as design §7 describes
- [ ] 8.3 Profile one simulation step with 50 lifts and 50 buildings: running-cost accrual stays under 0.05 ms and allocates nothing
