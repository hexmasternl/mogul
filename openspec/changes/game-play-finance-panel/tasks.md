# Tasks

## 1. Categories and the ledger

- [x] 1.1 Add `Mogul.Simulation.Economy.Finance.FinanceCategory` with the 6 income and 8 expense categories, `IsIncome` and display names (design §1). If `game-play-research-panel` has landed, fold its `ExpenseCategory` into this enum and update its callers. Verify with an edit-mode test for the "Every category is classified" scenario.
- [x] 1.2 Give `Ledger.Charge`, `Book` and `Receive` a category and an optional `StructureRef`, add `BookMany` and the `Booked(FinanceBooking)` event, with no default category on `Book` and `Receive` (design §1, §3). Verify that the existing economy tests pass after updating their calls, and a new test sees one `BalanceChanged` and three `Booked` events for a `BookMany` with three parts.
- [x] 1.3 Tag every existing caller: `ChargeBuild` (Construction with the built structure), `OptionCommands` (Construction, refund as negative Construction), `LedgerWageSink` (Wages), the visitor system (Lift passes; Accommodation with the building), the HUD debug path (Other income / Other expenses). Verify with edit-mode tests for the "Building a lift", "Guests pay for a room" and "Option refund" scenarios.

## 2. Running costs per structure

- [x] 2.1 Replace the single rate with `CollectRunningCostRates` filling a reused list of (structure, category, per hour) entries for lifts, apartments, hotels with their options, parking lots and `IRunningCostSource`s; keep `RunningCostPerHourTaler()` as their sum (design §3). Verify with an edit-mode test that the sum matches the old method for a mixed resort and that a step allocates nothing.
- [x] 2.2 Make `RunningCosts.Accrue` keep a remainder per key and book all parts once per game hour through `BookMany` in the Running costs category. Verify with edit-mode tests for every scenario in the modified `running-costs` spec, including "Parts add up", and that the existing running-cost tests still pass.

## 3. Finance records

- [x] 3.1 Implement `FinanceRecords`: period totals per category for today, this month and the season year, per-structure income / running costs / build cost, subscribed to `Ledger.Booked` (design §2). Verify with edit-mode tests for "Totals add up" and "Hotel profit".
- [x] 3.2 Implement `OnDayChanged`: closing balance, Today roll-over, month roll-over on the 1st, season-year roll-over on 1 November with monthly history, called from the session's day change before other daily work. Verify with edit-mode tests for "New month", "New season year" and "Closing balance", and for a leap-year February.
- [x] 3.3 Count rides per lift per day in tow, chair and detachable lift operation, and share the day's Lift passes income at the day change by rides × vertical rise with the remainder rule (design §4). Verify with edit-mode tests for "Two lifts", "Rounding" and a day without rides.
- [x] 3.4 Add the "Nothing falls through" scenario test: a scripted resort with lifts, a hotel with an option, apartments, a parking lot and a mechanic runs one game day with visitors and no booking lands in Other income or Other expenses. Add the "Speed" test comparing normal and highest speed over 3 game days.

## 4. Saving

- [x] 4.1 Add `FinanceSnapshot` (totals, structure totals, closing balances, monthly results and history, per-key running-cost remainders, today's rides per lift) to `SaveSnapshot`, take the next free `SaveFormat.Current`, and add a migration for older saves (design §6). Verify with edit-mode tests for "Round trip" and "Older save", a running-cost remainder that survives a mid-hour save, and that the not-saved reflection test passes.

## 5. Finance panel

- [x] 5.1 Add `FinancePanel` (uxml/uss/cs) in `Mogul.UI.Hud` with the tabs, summary, category rows and Close, and register the Finances entry through `ResortMenu.AddEntry` in `GameSceneController` (design §5). Verify with edit-mode UI tests for "Open the panel", "Switch to Season", "A day with sales", "Close" and "Sales while open".
- [x] 5.2 Add the balance line chart and the month result bar chart as `Painter2D` elements with axis labels, zero line, loss pattern, tap columns of at least 44 reference pixels, the value caption and Left/Right keyboard selection. Verify with edit-mode UI tests for "Mid-season", "A loss month", "Tap a bar" and "Hover does nothing".
- [x] 5.3 Add the per-structure list with the sort button and the end-of-day caption; choosing a row closes the panel, calls `WorldSelectionHub.Select` and moves the camera with the Show me focus move. Verify with edit-mode UI tests for "Sorted list", "Flip the order" and "Tap a lift".
- [x] 5.4 Check the panel at 1280×720 at the largest UI scale and at 3840×2160 in both themes, by mouse, by touch simulation and by keyboard only. Verify the "Small window" scenario with a play-mode UI test and screenshots.

## 6. Docs

- [ ] 6.1 Update `docs/financial.md` §9 (Finance panel, per-asset profit) and §12 (implemented so far) with the categories, periods, lift-pass share and panel as built. Verify that the text matches `specs/finance-records` and `specs/finance-panel` and that the links resolve.

## Notes

- Coordinate with `game-play-research-panel` (#34) on the category enum and the `Booked` event, with `game-play-snowmaking` (#42) on the Snowmaking booking, with `game-play-area-unlocks` (#36) on Land & permits, and with `game-play-milestones` (#37) on reward income. Other open changes also bump the save format; whichever lands second takes the next free version.
