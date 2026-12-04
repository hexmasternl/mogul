# Design

## Context

- `GameSession` already holds `BalanceTaler` (starting at Tl 1,000,000, `GameSession.Saving.cs`) and saves it in `EconomySnapshot`. The HUD money pill reads an `IResortStatusSource`; in the Game scene a placeholder source still supplies the balance and the development debug panel nudges it.
- Builds go through the session: `PlanTowLine` and the tow lift build (`TowLiftBuilt`, `TreesCleared`), `CheckApartment` and the apartment build (`ApartmentBuilt`), and `PlanFlatten` / `CoverToClear` / `Flatten` for the terrain editor. Each tool shows a `BuildStepBar` with Confirm/Place and Cancel.
- Simulated time comes from `FixedStepClock` (0.1 s steps); `SimulationRunner` advances it by `deltaTime × GameSpeed`. Issue #16 proposes a day clock running 60 times faster than real time; until then, one simulated second is one game second.
- The Resort menu (`ResortMenuController`) has a Settings entry and is meant to take more entries.
- `docs/financial.md` gives reference figures and a first-season example (§11) to check the numbers against.

## Goals / Non-Goals

**Goals**
- Money changes with what the player builds and runs, deterministically and testably.
- One price list that is easy to tune, covering every type in the catalogues today.
- One affordability rule shared by all build tools, present and future.
- Pass prices set and saved, ready for the visitor simulation to sell.

**Non-Goals**
- Income, ticket sales, visitor price decisions (`docs/financial.md` §7).
- Staff, wages, energy per rider, maintenance, insurance, loans, interest, bankruptcy, demolition refunds.
- Final balancing.

## Decisions

### 1. Price list as plain data in `Mogul.Simulation.Economy`

A `PriceList` record keyed by the catalogues' stable ids, filled from one static table (`DefaultPrices`) in code, not a ScriptableObject. The simulation assembly stays free of `UnityEngine.Object` assets and edit-mode tests can read it directly. A test walks every catalogue and fails on a missing entry (build-costs "Missing entry is caught") and checks the ordering rules. Moving the table to a data asset later is an internal change.

Alternative considered: a ScriptableObject for designers. Rejected for now: there is no designer workflow yet and it would need a loader in Presentation.

### 2. Placeholder prices

Lifts (build = 2 × station + metres × per metre):

| Type | Per station | Per metre | Running / game hour |
| --- | --- | --- | --- |
| Button lift | Tl 50,000 | Tl 250 | Tl 60 |
| T-bar | Tl 150,000 | Tl 600 | Tl 90 |
| Fixed-grip Double | Tl 400,000 | Tl 1,200 | Tl 200 |
| Fixed-grip Triple | Tl 500,000 | Tl 1,500 | Tl 240 |
| Fixed-grip Quad | Tl 600,000 | Tl 1,800 | Tl 280 |
| Detachable Quad | Tl 2,500,000 | Tl 4,000 | Tl 500 |
| Detachable Six | Tl 3,000,000 | Tl 4,800 | Tl 650 |
| Detachable Eight | Tl 3,600,000 | Tl 5,600 | Tl 800 |

A 640 m T-bar costs Tl 684,000 plus trees, close to the Tl 700,000 of `docs/financial.md` §11; a 500 m Button lift Tl 225,000; a 1,200 m Double about Tl 2.2 M; a 1,500 m detachable Quad Tl 11 M, all inside `docs/lifts.md` §9.

Buildings:

| Design | Build Regular / Luxurious | Running / game hour Regular / Luxurious |
| --- | --- | --- |
| Hotel Small | Tl 4,000,000 / 6,500,000 | Tl 120 / 200 |
| Hotel Medium | Tl 9,000,000 / 14,000,000 | Tl 260 / 420 |
| Hotel Large | Tl 22,000,000 / 35,000,000 | Tl 600 / 950 |
| Apartment Small | Tl 400,000 / 650,000 | Tl 15 / 25 |
| Apartment Medium | Tl 600,000 / 950,000 | Tl 25 / 40 |
| Apartment Double | Tl 900,000 / 1,400,000 | Tl 35 / 55 |
| Apartment Large | Tl 1,300,000 / 2,000,000 | Tl 50 / 80 |

Clearing and terrain: Tl 400 per tree, Tl 1,500 per boulder or outcrop, Tl 25 per m³ of earth moved, Tl 4 per m² reshaped.

Check against §11: a T-bar running 13 hours a day for 140 days costs about Tl 164,000 a season, in line with the operators, energy and parts lines of that example. With #16's 60× clock and no day/night split yet, a lift that runs all day and night costs 24 hours a day; that is accepted until opening hours exist (open question 2).

### 3. Quotes and the ledger

- `CostCalculator` turns a plan into a `Quote`: a total and labelled parts (stations, line, building, earthworks, clearing). `QuoteTowLine(plan)`, `QuoteApartment(design, placement)`, `QuoteFlatten(plan)`. Tree and rock counts come from the clearing the session already computes, so the price and the removal always agree.
- `Ledger` is the only code that changes the balance: `CanAfford(quote)` (price ≤ balance and balance ≥ 0), `Charge(quote)`, `Book(runningCosts)`. The session's build methods take the quote, re-check `CanAfford` and charge in the same call that builds, so a tool cannot build without paying.
- An `Affordability` result (ok, too expensive with the amount, negative balance) is what tools show; it ranks after placement validity (build-costs "Other problems come first").

### 4. Running cost accrual

Each step, the session adds `stepSeconds × Σ(running cost per hour of running assets) / 3600` to an accrued `double`. When the clock passes a full game hour (3,600 game seconds since the last booking), the accrued amount is rounded to whole Taler and booked; the rounding remainder carries into the next hour so nothing is lost. Lifts count only while their drive is running. Because accrual uses steps, not frames, the result is the same at any game speed. The accrued amount and the seconds into the hour are saved.

Alternative considered: book every step. Rejected: the money pill would change every frame and rounding to whole Taler per step would lose money.

### 5. HUD balance from the session

The Game scene's status source reads `BalanceTaler` from the session instead of the placeholder's own field; the debug panel's nudge goes through the ledger. A decrease does not flash (game-hud spec), so build charges and bookings show as plain updates.

### 6. Lift passes

`PassPrices` holds four entries keyed by stable ids (`pass-1d`, `pass-3d`, `pass-5d`, `pass-7d`), clamped to 0–999. The Lift passes panel is a UXML panel opened from a new Resort menu entry, built like the Resort settings panel: edits are local until Apply; Cancel and closing discard them. The price field uses the same text-input focus guard as the resort name field to suspend game shortcuts. Nothing reads the prices yet except the save.

### 7. Other open changes

- `game-play-terrain-editor` says "Flattening is free for now". If it is archived first, this change adds a REMOVED delta for that requirement before archiving; if this change is archived first, that change's requirement is dropped before it is archived. The implementation simply charges the quote on Confirm.
- `game-play-build-appartments`: the apartment tool's Place charges the quote and is disabled when unaffordable, under build-costs. No delta is written against an unarchived capability.
- `game-play-build-service-buildings` and `assets-restaurants-and-bars` say their buildings are free. Whichever is applied after this change adds price list entries for its types (the missing-entry test will force it).
- `game-hud-resort-menu` owns the Resort menu; this change adds an entry through the menu's existing entry list.

## Risks / Trade-offs

- **[Prices make the game too hard or too easy]** → All numbers live in one table; tuning is a data change. The §11 example is checked in a unit test as a sanity bound, not a hard target.
- **[Running costs 24 hours a day before #16]** → Accepted as a placeholder; open question 2 decides how opening hours change it.
- **[Balance drifts from rounding]** → Accrual keeps the fractional remainder; a test runs 1,000 game hours and compares with the exact sum.
- **[A build tool forgets to charge]** → Charging happens inside the session's build call, not in the tool.

## Migration Plan

The save version goes up by one. The migration adds default pass prices and zero accrued running cost to `EconomySnapshot`. The balance field is unchanged.

## Open Questions

1. What happens after a long negative balance (forced loan, game over)? Later loans change.
2. Should running costs follow opening hours, or have a lower closed rate, once the day clock (#16) exists?
3. Do mechanics' wages (#19) become running costs of the maintenance building, or a separate staff line?
4. Should the price per tree depend on the tree kind or the altitude (`docs/lifts.md` §9 says altitude costs more)?
