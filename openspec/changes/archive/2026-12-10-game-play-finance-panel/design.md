# Design

## Context

See proposal.md (Why). What is on `development` today:

- **Money:** `Mogul.Simulation.Economy.Ledger` is the only code that changes the balance. `Charge(Quote)` takes a build price, `Book(long)` an expense that may overdraw, `Receive(long)` income. Bookings carry no category and no structure. Callers: `GameSession.ChargeBuild` (lifts, apartments, hotels, flattens, parking), `OptionCommands` (accommodation options, with a refund through `Receive`), `RunningCosts.Accrue` (one hourly amount for the whole resort), `LedgerWageSink.PayWages` (mechanics), the visitor system's `Receive` (lift passes, accommodation), and the HUD debug `AddToBalance`.
- **Visitor income:** `VisitorIncome` keeps lift-pass and accommodation income for today and the season, and accommodation per structure. It resets the season figures only on `Clear`.
- **Running costs:** `GameSession.RunningCostPerHourTaler()` sums running lifts, apartments, hotels with their options, parking lots and registered `IRunningCostSource`s into one rate; `RunningCosts.Accrue` books whole Taler each game hour and carries the remainder.
- **Structures:** `StructureRef(StructureKind, id)` names any built structure; `WorldSelectionHub.Select(SelectionTarget)` selects one and opens its details panel.
- **UI:** `ResortMenuController.AddEntry` adds Resort menu entries; `ResortValuePanel` and `LiftPassesPanel` are the pattern for an edge-anchored, scrolling Resort panel. The notification drawer's Show me moves the camera smoothly to a world point.
- **Saving:** `SaveSnapshot` plus `SaveFormat.Current` and `Migrations`; a reflection test fails on running state that is neither saved nor marked `[NotSaved]`.

**Goals:** one category list for all money; exact totals per period; per-structure figures; a panel that answers "where does my money go" at a glance, with touch-first charts.

**Non-Goals:** loans, interest, the daily report, the season summary, the pricing panel, export, a "today's income" HUD figure.

## Decisions

### 1. One `FinanceCategory` enum, tagged on every ledger call

```csharp
public enum FinanceCategory
{
    // Income
    LiftPasses, Accommodation, FoodAndDrink, SkiSchool, Rentals, OtherIncome,
    // Expenses
    Construction, LandAndPermits, RunningCosts, Wages, Research, Snowmaking, Loans, OtherExpenses,
}
```

`FinanceCategories.IsIncome(c)` and a display-name table live next to it. The ledger signatures become:

- `Charge(Quote quote, FinanceCategory category = Construction, StructureRef? structure = null)`
- `Book(long expense, FinanceCategory category, StructureRef? structure = null)`
- `Receive(long income, FinanceCategory category, StructureRef? structure = null)`

`Book` and `Receive` have no default category, so every caller is updated in this change and a new caller can't forget one. A refund is a `Receive` with an **expense** category: it lowers that expense rather than counting as income (accommodation option refunds lower Construction). `Set` (restore, tests) books nothing. After every change of the balance the ledger raises `Booked(FinanceBooking)` with the amount (signed: + income, − expense), the category and the structure.

*Alternative:* separate income and expense enums, as `game-play-research-panel` proposes with `ExpenseCategory`. One enum keeps refunds and the panel's ordering simple. If the research change lands first, its `ExpenseCategory` is renamed to `FinanceCategory` and extended; its `Booked(category, amount)` event is replaced by this one. If this lands first, the research change uses `FinanceCategory.Research`.

### 2. `FinanceRecords` listens to `Booked`

`Mogul.Simulation.Economy.Finance.FinanceRecords` is owned by `GameSession` and subscribes to `Ledger.Booked`. It keeps:

- **Period totals:** for `Today`, `ThisMonth` and `Season`, a total per category and, per structure, income, running costs and build cost. Arrays indexed by category; structures in a `SortedDictionary<StructureRef, StructureTotals>` so iteration order is stable.
- **Daily closing balances** for the current season year (at most 366 `long`s, index = day of the season year).
- **Monthly results** (income, expenses) for the 12 months of the current season year, and for every earlier season year a row of 12 monthly results.

The date of a booking is the game calendar date at the moment it is booked. `FinanceRecords.OnDayChanged(date, closingBalance)` runs from the existing day-change hook in `GameSession` before anything else books on the new day: it stores yesterday's closing balance, rolls Today, rolls ThisMonth on the 1st, and on 1 November moves the season's months to history and clears Season. Bookings never look at the frame time, so results are the same at any game speed.

### 3. Running costs per structure

`GameSession.RunningCostPerHourTaler()` becomes `CollectRunningCostRates(List<RunningCostRate>)` filling `(StructureRef? structure, FinanceCategory category, double perHour)` entries into a reused list (no allocation per step); the old method stays as the sum. `RunningCosts.Accrue` keeps a remainder per entry key (structure + category) in a dictionary, and books at each full game hour one `Ledger.Book` per key with a non-zero whole amount. The balance thus still changes once per hour in visible steps (the `BalanceChanged` event is raised once per hour by batching: the ledger exposes `BookMany` which applies all parts and raises `BalanceChanged` once and `Booked` per part). Parking lots and `IRunningCostSource`s that don't name a structure book resort-wide (`structure = null`). Snowmaking (#42) books its own amount with the Snowmaking category.

The saved accrual state becomes the per-key remainders; the migration puts an older save's single remainder on a resort-wide key.

### 4. Lift-pass share per lift

Each lift's operation counts boardings today (`RidesToday`, reset at the day change). At `OnDayChanged`, before rolling Today, `FinanceRecords` takes today's Lift passes income `P` and, for each lift, weight `w = RidesToday × verticalRise` (whole metres, from the station heights). Lift `i` gets `floor(P × w_i / Σw)`, and the remainder goes to the lift with the largest weight (ties: lowest id), so the shares add up to `P`. With no rides, nothing is shared. These shares only go into the per-structure income for Today, ThisMonth and Season; the category total and the balance are not touched again. As a consequence a lift's income for Today shows 0 until the day is over; the panel says so ("Lift-pass share is added at the end of each day").

### 5. Finance panel

`Mogul.UI.Hud.FinancePanel` (uxml/uss/cs), edge-anchored on the right inside the safe area like `ResortValuePanel`, scrolling, with a Close button. Order of content:

1. Tab row: Today · This month · Season (a `RadioButtonGroup` styled as tabs, each tab ≥ 44×44 reference px, the selected one marked by an underline and bold text, not colour alone).
2. Summary: Income, Expenses, Result (with a `+`/`−` sign and the word "Profit" or "Loss").
3. Income rows, then expense rows: category name and amount in tabular figures, hidden when zero for the period.
4. Balance chart (Season tab and others alike: always the season year so far).
5. Profit per month chart (November to October; future months empty).
6. Structures list.

Charts are `VisualElement`s drawing with `generateVisualContent` / `Painter2D`, at least 160 reference px tall, with a y-axis of 4 rounded ticks labelled in short Taler (`Tl 1.2 M`) at the `label` size, and month initials on the x-axis. Points and bars are hit-tested on pointer down over a column at least 44 reference px wide (for the balance line, the nearest day in that column); the selected value shows in a caption under the chart ("12 Jan · Tl 842,300"; "Feb · Loss −Tl 31,200"). Keyboard: the chart is focusable, Left/Right move the selection. Loss bars go below the zero line and carry a hatched fill, so they don't depend on colour.

Structures list rows show name, kind icon, income, costs, profit and build cost; whole row is a button ≥ 44 reference px tall. A sort button toggles "Best first" / "Worst first". Choosing a row closes the panel, calls `WorldSelectionHub.Select`, and moves the camera with the same focus move Show me uses. Lift-pass shares are noted as end-of-day in a caption.

The panel subscribes to `Ledger.Booked` and the day change while open and refreshes at most once per real second.

### 6. Saving

`FinanceSnapshot` holds the period totals, the per-structure totals, the daily closing balances, the monthly results and history, the season-year start, and today's rides per lift (in the lift snapshots). Migration from older saves: empty records, the season year of the save date, today's opening balance set to the loaded balance, so the chart starts at load.

## Risks / Trade-offs

- [Changing every ledger call site touches many files] → No default category on `Book` / `Receive` makes the compiler find each one; a scenario test plays a full day with lifts, accommodation, options and a mechanic and fails if anything books into `OtherIncome` / `OtherExpenses`.
- [Signature clash with `game-play-research-panel`] → Decision 1 says who adapts; the enum already contains Research.
- [Per-key remainders change running-cost rounding] → The total per hour may differ by up to one Taler per key from today's single rounding. The `running-costs` spec scenarios (two lifts, half hour, same at any speed) still hold; the modified spec states the per-part rounding.
- [Many structures make the list long] → The list is in the scrolling panel; the sort makes the interesting ends visible first. Filtering can follow later.
- [Lift share is end-of-day only] → Stated in the panel; simpler and stable compared with sharing every pass at sale time.
- [Save size] → At most 366 longs plus 12 per past season; small.

## Open Questions

- Should Land & permits (#36) be its own line or count as Construction?
- Should milestone Taler rewards (#37) get a Grants income category instead of Other income?
- Should the Today tab also offer Yesterday?
- How many past seasons should be kept once a season comparison exists?
