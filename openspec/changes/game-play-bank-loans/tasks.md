# Tasks

## 1. Finance records: financing

- [x] 1.1 Append `LoanReceived = 14` and `LoanRepaid = 15` to `FinanceCategory`, add the financing kind and `IsFinancing` to `FinanceCategories`, and audit every `IsIncome` use so financing never counts as expense (design §5). Verify with the edit-mode test for "Every category is classified".
- [x] 1.2 Add financing bookings to `Ledger` and keep their period totals in `FinanceRecords` outside the result, monthly results and structure totals. Verify with edit-mode tests for "Totals add up with a loan" and "Loan month".

## 2. Bank state and tuning

- [x] 2.1 Add the `bank` section to `balance.json`, read it into `BankTuning`, and extend the balance-file check (design §8). Verify with an edit-mode test for "Tuned starter credit" and a failing check for a missing key.
- [x] 2.2 Add `Mogul.Simulation.Economy.Banking` with `Bank`, `Loan`, `LoanKind` and `DebtStatus`, created in a new `GameSession.Banking.cs` partial (design §1).
- [x] 2.3 Add `CollateralRegister` fed by Construction and Land & permits bookings, `AssignBuildCost`, and demolition and replacement (design §3). Verify with edit-mode tests for "Building raises collateral", "Demolishing lowers collateral" and "Land counts".
- [x] 2.4 Add `CreditLimit.Compute` and the bank ceiling (design §6). Verify with edit-mode tests for "New game", "Grown resort" and "Losses do not count against the limit".

## 3. Loans

- [x] 3.1 Implement the annuity schedule and `TakeLoan` with its limits and reasons (design §4). Verify with edit-mode tests for "Payment of a one-season loan", "First payment split", "Take a loan", "Above the limit", "Too many loans" and "Longer term costs more".
- [ ] 3.2 Add `Bank.OnDayChanged` after `Finance.OnDayChanged` in `GameSession.Step` and take payments on the 1st (design §2). Verify with edit-mode tests for "Paid on the 1st", "Off-season", "Payment overdraws", "Last payment" and "A monthly payment".
- [ ] 3.3 Implement `Repay` with the fee. Verify with edit-mode tests for "Repay early" and "Not enough money".

## 4. Debt rules

- [ ] 4.1 Overdraft interest and the negative-day count in `Bank.OnDayChanged`. Verify with edit-mode tests for "A day below zero", "Positive day", "Counting" and "Reset".
- [ ] 4.2 Debt warnings with the Open Bank action through `player-notifications`. Verify with edit-mode tests for "First negative day" and "Ten days left".
- [ ] 4.3 Rescue loan against the bank ceiling. Verify with edit-mode tests for "Rescue on day 30" and "Rescue loans ignore the voluntary limit".
- [ ] 4.4 Bankruptcy warning, administration and the rules in administration. Verify with edit-mode tests for "No rescue possible", "Recovered in time", "Administration", "No new loans" (simulation side) and "Leaving administration".
- [ ] 4.5 Confirm the existing build and research blocks apply from the first negative day. Verify with an edit-mode test for "Building on the first negative day".
- [ ] 4.6 Determinism tests at normal and highest game speed for "Fast forward through a month change" and "Fast forward through 31 days below zero".

## 5. Saving

- [ ] 5.1 Add `BankSnapshot` to `SaveSnapshot`, take the next free `SaveFormat.Current`, and add the migration with the price-list collateral (design §7). Verify with edit-mode tests for both "Round trip" scenarios, "Round trip during a warning" and "Older save", and that the unsaved-state reflection test passes.

## 6. UI

- [ ] 6.1 Add the Bank button and the Financing group to `FinancePanel`. Verify with edit-mode UI tests for "Open the bank", "Marked while overdrawn", "A month with a loan" and "No financing".
- [ ] 6.2 Add `BankPanel` (uxml/uss/cs) with the credit summary, debt status and loan list, opened from the Finance panel and the notification action (design §9). Verify with edit-mode UI tests for "From the Finance panel", "From a notification", "Summary with one loan", "Overdrawn", "Bankruptcy warning" and "Two loans".
- [ ] 6.3 Add the New loan form with steppers, term buttons, the live preview and the confirm row. Verify with edit-mode UI tests for "Preview", "Limits of the stepper", "Confirm", "Cancel", "Disabled with a reason" and "No new loans".
- [ ] 6.4 Add Repay per row with its confirm row. Verify with edit-mode UI tests for "Repay a loan" and the row's "Not enough money".
- [ ] 6.5 Layout, input and live updates. Verify with edit-mode UI tests for "Small window", "Keyboard" and "Payment while open".

## 7. Docs

- [ ] 7.1 Update `docs/financial.md` §3, §9 and §12 with the implemented loan and debt rules, the default numbers and the Bank panel.
