# Proposal

> GitHub issue: [#46 [Game] - Finance panel: income and expenses by category, balance and profit charts, per-structure profit](https://github.com/hexmasternl/mogul/issues/46)

## Why

The game plan (§10) promises "a simple finance panel" with income, expenses and trends, and `docs/financial.md` §9 and §12 put it in the MVP. Today the player sees only the balance in the HUD. The `Ledger` books every change of the balance, but without a category or a structure: running costs are one hourly amount for the whole resort, so the player can't tell what costs money, what earns it, or which lifts and buildings pay for themselves. Several open changes (research #34, area unlocks #36, milestones #37, snowmaking #42) already add new bookings and wait for a category list; adding it now keeps them from each inventing their own.

## What Changes

- **Categorised bookings:** every booking in the `Ledger` carries a **finance category** and, when it belongs to one, a **structure**. Income: Lift passes, Accommodation, Food & drink, Ski school, Rentals, Other income. Expenses: Construction, Land & permits, Running costs, Wages, Research, Snowmaking, Loans, Other expenses. Every existing money flow is tagged: builds and accommodation options (Construction, refunds lower it), running costs (Running costs, per structure), mechanic wages (Wages), lift passes and accommodation (income).
- **Running costs split per structure:** the hourly running-cost booking stays one balance change, but is recorded as one part per structure (and one for resort-wide sources), with rounding remainders carried so the parts add up exactly.
- **Finance records:** a new `FinanceRecords` keeps totals per category and per structure for today, this month and the season year (1 November to 31 October), the closing balance of every day of the season year, and monthly totals of earlier season years. It is saved with the game; the save format goes up one version.
- **Lift-pass share per lift:** each lift counts its rides weighted by its vertical rise. At the end of each day, that day's lift-pass income is shared over the lifts in that proportion, for the per-structure figures only (the balance is not touched again).
- **Resort menu ▸ Finances** opens a new **Finance panel**: tabs Today, This month and Season; income and expense rows per category with totals and the result; a line chart of the daily closing balance; a bar chart of the result per month; and a per-structure list (income, costs, profit, build cost), sorted by profit with a flip button. Tapping a chart point or bar shows its value in a caption. Tapping a structure row closes the panel, selects the structure and moves the camera to it like **Show me**.
- Everything works by mouse, touch and keyboard: no hover, no right-click, 44×44 reference-pixel targets, edge-anchored and scrolling inside the safe area.

Out of scope: loans and overdraft interest (the Loans category is reserved, nothing books into it), the nightly daily report, the season summary and last-season comparison, the pricing panel and market band, CSV export, a "today's income" HUD figure.

## Capabilities

### New Capabilities

- `finance-records`: finance categories, tagging every booking with a category and an optional structure, the period totals (today, month, season year), daily closing balances and monthly history, the lift-pass share per lift, and saving the records.
- `finance-panel`: the Resort menu Finances entry and the Finance panel UI (tabs, category rows, the two charts, the per-structure list, selecting a structure, touch and keyboard rules, live updates).

### Modified Capabilities

- `running-costs`: the hourly booking is recorded per structure and in the Running costs category, with exact rounding.

## Impact

- **Code (simulation):** `Mogul.Simulation.Economy.Ledger` gets a `FinanceCategory` and an optional `StructureRef` on `Charge`, `Book` and `Receive`, and a `Booked` event. New `Mogul.Simulation.Economy.Finance` (`FinanceCategory`, `FinanceRecords`, `FinancePeriod`). `RunningCosts` accrues per source. Callers in `GameSession.Economy`, `OptionCommands`, `LedgerWageSink`, the visitor system and the HUD debug path pass categories. Lift operation counts rides.
- **Code (UI):** `Mogul.UI.Hud.FinancePanel` (uxml/uss/cs) with two chart elements drawn with `Painter2D`, registered through `ResortMenu.AddEntry` in `GameSceneController`. Selecting a row goes through `WorldSelectionHub.Select` and the camera focus used by Show me.
- **Saving:** a finance snapshot in `SaveSnapshot`; `SaveFormat.Current` goes to the next free version, with a migration that starts older saves with empty records except today's opening balance.
- **Tests:** edit-mode tests for tagging, exact totals, period roll-over at day, month and season-year boundaries, the lift-pass share, the save round trip, and a scenario check that no existing flow books into Other. UI tests for the panel, the charts' tap captions and the structure row selection.
- **Docs:** `docs/financial.md` §9 and §12 describe the categories and the panel as built.
- **Related:** `game-play-research-panel` (#34) adds an `ExpenseCategory` to `Ledger.Book`; whichever change lands second merges into one `FinanceCategory` list (Research is in it). `game-play-snowmaking` (#42) tags its hourly booking as Snowmaking, `game-play-area-unlocks` (#36) its land charge as Land & permits, `game-play-milestones` (#37) its Taler rewards as Other income. Other open changes also bump the save format; whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** "Season" is the season year from 1 November to 31 October, so off-season costs count in the season they prepare for. The profit chart shows November to October.
- **Assumption:** per-structure profit is operating profit: income minus running costs. The build cost is shown in its own column but not subtracted.
- **Assumption:** resort-wide costs (mechanic wages, research, land) are not spread over structures; they show only in the category totals.
- **Assumption:** a lift's share of lift-pass income is worked out once per day, at the day change, from its rides × vertical rise that day.
- **Assumption:** categories with nothing booked in the shown period are hidden, so not-yet-built systems (rentals, loans) don't show empty rows.
- **Assumption:** daily records are kept for the current season year only; earlier seasons keep monthly totals.
- **Assumption:** this change introduces the category list; if `game-play-research-panel` lands first, its `ExpenseCategory` is folded into `FinanceCategory`.
- **Open question:** should land purchases (#36) stay a separate Land & permits line, or count as Construction?
- **Open question:** should milestone Taler rewards (#37) get their own Grants income category?
- **Open question:** should the Today tab also show yesterday, so a player who checks in the morning sees a full day?
