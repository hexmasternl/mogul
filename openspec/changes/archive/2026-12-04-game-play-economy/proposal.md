# Proposal

> GitHub issue: [#17 [GAME] - Economy: build costs, running costs and lift-pass prices](https://github.com/hexmasternl/mogul/issues/17)

## Why

Money has no effect on the game yet. The session holds a balance (Tl 1,000,000 at the start) and the HUD shows it, but building is free and nothing costs anything to run, so the core loop of the game plan (§4: build, earn, spend) has no pressure at all. The MVP (§15 item 6) needs money to matter: building lifts must cost money and lifts must cost upkeep. Pricing passes now, before visitors exist, lets the later visitor simulation sell them without another round of UI work.

## What Changes

- A **price list**: one tunable data table that gives every buildable type a build cost and a running cost per game hour. Bigger and more luxurious types cost more to build and to run. It covers the Button lift and T-bar, the three fixed-grip and three detachable chairlift types, the 6 hotel designs and the 8 apartment designs, plus a price per tree and per rock cleared and prices for terrain editing.
- **Lift build cost** = two stations at the type's station price plus the type's price per metre of line, plus the trees in the corridor.
- **Terrain edit cost**: a flatten costs a price per m³ of earth moved plus a price per m² of ground reshaped, plus the trees and rocks it clears. This replaces "Flattening is free for now" from the open `game-play-terrain-editor` change.
- **Charging builds**: every build preview shows its total price and the parts of it; the price is taken from the balance when the player confirms. If the price is more than the balance, or the balance is negative, Confirm/Place is disabled with a text reason. This applies to the tow lift tool, the apartment tool and the terrain editor today, and through a shared rule to every build tool added later.
- **Running costs**: each built lift (while running) and each building costs its hourly running cost, booked from the balance once per game hour. Running costs may take the balance below zero.
- **Lift passes**: the resort sells 1-, 3-, 5- and 7-day passes. A **Lift passes** entry in the Resort menu opens a panel where the player sets each price in whole Taler with − / + buttons or by typing, with Apply and Cancel. Prices start at defaults and are saved with the game.
- **Saving**: pass prices and the part of the current game hour already accrued are saved; older saves load with default prices.

Assumptions carried over from the issue (it left them open):
- Placeholder prices follow `docs/financial.md` and `docs/lifts.md` §9 (a 640 m T-bar about Tl 0.7 M, a 20-room hotel about Tl 4 M), so the first-season example in `docs/financial.md` §11 still roughly holds. Final balancing comes later.
- "Running cost per hour" is per game hour of simulated time. Until the day clock of issue #16 exists, every simulated game hour counts.
- A lift costs running money only while it runs; a building always does.
- Builds need the money up front (no overdraft for building); running costs may push the balance negative (`docs/financial.md` §3).
- Trees "close to the lift" are the trees the tow lift tool already clears in the corridor; no extra clearing distance is added.
- The 3-, 5- and 7-day passes stand in for the multi-day passes of `docs/financial.md` §6.
- Selling passes and earning income need visitors at a ticket office, which do not exist yet: this change only sets and stores the prices.

Open questions for the team:
- What happens after a long negative balance (forced loan, game over)? Left to a later loans change.
- Should running costs follow opening hours once the day clock (#16) exists?
- Mechanics' wages (issue #19) are not part of these running costs; they come with that issue.
- The open `game-play-build-service-buildings` and `assets-restaurants-and-bars` changes say their buildings cost nothing. Whichever of those is applied after this change adds its entries to the price list (design §7).

Out of scope: income and pass sales, staff and wages per role, energy per rider, maintenance and insurance, loans, overdraft interest, bankruptcy, demolition refunds, price periods and discounts, the finance panel and daily report.

## Capabilities

### New Capabilities

- `build-costs`: the price list for building (per type, per station, per metre, per tree and rock, per m³ and m² of terrain), how a build's price is calculated and shown before Confirm, when it is charged, and when a build cannot be afforded.
- `running-costs`: the hourly running cost of built lifts and buildings and how it is booked from the balance over game time.
- `lift-pass-pricing`: the pass types the resort sells, their default prices and limits, the Lift passes panel in the Resort menu, and saving the prices.

### Modified Capabilities

- `tow-lift-build-tool`: "Confirm builds the lift" now charges the lift's price, and Confirm is disabled when the player cannot afford it; the live line preview shows the price.

## Impact

- **Code:** `Mogul.Simulation` gains an `Economy` area (price list, cost calculator, ledger that changes the balance, hourly running-cost accrual, pass prices) hooked into `GameSession` building and stepping. `Mogul.Tools` tow lift, apartment and terrain editor tools ask for a quote and pass it to the session on confirm. `Mogul.UI` shows the price in the step bars, adds the Lift passes entry and panel to the Resort menu, and the HUD balance follows the session instead of the placeholder source.
- **Save format:** `EconomySnapshot` gains pass prices and the accrued part of the hour; the save version goes up with a migration that fills in defaults.
- **Related changes:** `game-play-terrain-editor` (its free-flatten requirement is replaced), `game-play-build-appartments` (Place charges the price), `game-hud-resort-menu` (new menu entry), issue #16 time pill (game hours), issue #19 mechanics (wages later).
- **Docs:** `docs/financial.md` §12 (MVP scope) gains the price list and pass prices as implemented.
- **Tests:** edit-mode tests for the price list ordering, cost calculation, affordability, hourly booking and save round-trip; play-mode tests for the step-bar price and the Lift passes panel with touch-sized controls.
