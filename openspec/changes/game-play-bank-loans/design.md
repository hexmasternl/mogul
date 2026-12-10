# Design

## Context

Money runs through `Ledger` (`Mogul.Simulation.Economy`): `Charge` for builds, `Book` and `Receive` for expenses and income, `BookMany` for the hourly running costs. Every booking raises `Ledger.Booked`, and `FinanceRecords` keeps per-category totals for today, this month and the season year, per-structure totals, closing balances and monthly results. `FinanceCategory.Loans` (12) is reserved and unused; category values are saved and may only be appended. `GameSession.Step` calls `Finance.OnDayChanged` when the calendar crosses midnight. All economic numbers live in `Content/Resources/Economy/balance.json`. A negative balance already blocks every build (`Ledger.CanAfford`, `build-costs`) and pauses research (`research-budget`). The save format is at version 29.

See proposal.md for the why; the specs (`bank-loans`, `debt-rules`, `bank-panel`, and the `finance-records` and `finance-panel` deltas) hold the rules.

**Goals:** deterministic loan and debt bookkeeping driven by the day change, one place for bank state, honest profit figures, and a touch-first Bank panel.

**Non-goals:** difficulty levels, a game-over screen, interest-rate changes over time, collateral depreciation, a loan history after a loan closes.

## Decisions

### 1. `Bank` in `Mogul.Simulation.Economy.Banking`

One `Bank` per `GameSession` (new partial `GameSession.Banking.cs`) owns:

- `Loans`: a list of `Loan` (id, `LoanKind` Voluntary/Rescue/Administration, amount, yearly rate in basis points, payments total, payments left, monthly payment, remaining principal, date taken).
- `NegativeDays`, `Status` (`DebtStatus`: Normal, BankruptcyWarning, Administration), `WarningDaysLeft`, and flags for the notifications already raised in the current episode.
- `CollateralRegister` (decision 3).

Commands (`TakeLoan(amount, term)`, `Repay(loanId)`) return a result with a reason, like `Ledger.CanAfford` does for builds, so the UI shows the same text the simulation uses. Rates are stored as basis points (500 = 5 %) to keep the maths integer-friendly and the save exact.

*Alternative:* put loans into `Ledger`. Rejected: the ledger is a booking primitive used by every system; the bank is a game system with its own rules and state.

### 2. Day-change order

`GameSession.Step` on a day change calls, in order:

1. `Finance.OnDayChanged(date, closingBalance, …)` (closes the day as today).
2. `Bank.OnDayChanged(date, closingBalance)`: overdraft interest for the closed day if `closingBalance < 0`; update `NegativeDays` from `closingBalance`; warnings at 1 and 20; at 30 rescue or start the bankruptcy warning; count down a running warning and go into administration when it runs out; if the new date is the 1st, take every loan's payment (loans taken before this day change only).

All of `Bank.OnDayChanged`'s bookings fall into the new day. The negative-day logic uses the closing balance passed in, not the balance after this day change's own payments, so a payment on the 1st is judged at the next day change. This order makes the results independent of game speed, because everything happens in the same simulation step that crosses midnight.

### 3. Collateral register

`CollateralRegister` keeps a lifetime build cost per `StructureRef` and a land total. It listens to `Ledger.Booked`: a Construction booking with a structure adds to that structure (a refund subtracts), a Land & permits booking adds to land. The build cost booked resort-wide and moved later with `FinanceRecords.AssignBuildCost` is handled the same way (the register gets the same call). Demolishing or replacing a structure removes its entry (hook in `GameSession.Structures`). The collateral value is the sum.

*Alternative:* re-price standing structures from the price list on demand. Rejected for new games because it ignores clearing and terrain costs the player actually paid and moves with balance changes; it is used only to migrate old saves (decision 7).

### 4. Annuity maths

Monthly rate `r = rateBp / 10000 / 12` in `double`, payment `round(P × r / (1 − (1 + r)^−n))` (away from zero), computed once at payout and stored. Each payment: `interest = round(remaining × r)`, `principal = payment − interest`; on the last payment `principal = remaining`. Rounding happens on stored integers only, so a saved and loaded loan takes identical payments. Total interest for the preview is computed by running the same schedule.

### 5. Financing categories

`FinanceCategory` gets `LoanReceived = 14` and `LoanRepaid = 15` (appended, values saved). `FinanceCategories` gets `IsFinancing` and a kind enum; `IsIncome` keeps its meaning for 0–5. `Ledger` gets `ReceiveFinancing(amount)` and `PayFinancing(amount)` that change the balance and raise `Booked` like other bookings. `FinanceRecords` keeps their totals per period but leaves them out of the result, monthly results and structure totals. Existing code that loops over all categories and asks `IsIncome` must be checked so financing does not fall into expenses (the finance panel and any sums in tests).

### 6. Credit limit

`CreditLimit.Compute(collateral, lastMonthlyResults, owed, tuning)` is a pure function: starter + collateralShare × collateral + profitMultiple × max(0, average of up to the last 3 complete months from `FinanceRecords`), minus owed, floored to Tl 10,000, at least 0. The bank ceiling for rescue loans is starter + collateral (no profit term, no owed term); the rescue is allowed when owed + rescue amount ≤ ceiling. Both are recomputed on demand; nothing is cached across steps.

### 7. Saving and migration

A `BankSnapshot` in `SaveSnapshot` holds the loans, the debt state, the notification flags and the collateral register. `SaveFormat.Current` goes to the next free version with a migration that creates an empty bank: no loans, count 0, status Normal, and a register built from the standing structures at their current price-list quote (no clearing) and the prices of bought areas. The reflection test for unsaved state must pass.

### 8. Tuning

A `bank` section in `balance.json`, read into `BankTuning`:

| Key | Default |
| --- | --- |
| `starterCreditTaler` | 500,000 |
| `collateralShare` | 0.5 |
| `profitMultiple` | 6 |
| `amountStepTaler` | 50,000 |
| `maxVoluntaryLoans` | 3 |
| `termRatesBp` | 1: 500, 2: 550, 3: 600, 5: 700 |
| `earlyRepaymentFeeBp` | 0 |
| `overdraftRateBp` | 1800 |
| `rescueExtraBp`, `rescueTermSeasons`, `rescueTopUpTaler` | 600, 2, 100,000 |
| `administrationRateBp`, `administrationTermSeasons` | 1500, 5 |
| `forcedLoanDay`, `secondWarningDay`, `bankruptcyWarningDays`, `finalWarningDaysLeft` | 30, 20, 30, 10 |
| `creditRoundingTaler` (credit limit rounds down, rescue loan rounds up) | 10,000 |

The balance-file check validates the section. `game-economy-balance-parameters` also edits `balance.json`; whichever change lands second merges the section.

### 9. Bank panel

`Mogul.UI.Hud.BankPanel` (uxml/uss/cs) with the design-system tokens, opened through a method the Finance panel's Bank button and the notification action both call. It reads `Bank` and `Ledger` and refreshes on `Ledger.BalanceChanged`, a `Bank.Changed` event and `FinanceRecords.DayChanged`, throttled to once a real second like the Finance panel. Confirmations are an inline confirm row inside the panel (Confirm / Cancel), not a separate modal, so the one-top-popup rule holds. Notifications use the existing `player-notifications` action button with the label **Open Bank**.

## Risks / Trade-offs

- [Loans make the early game trivial: borrow the starter credit and build at once] → the starter credit is half a T-bar resort and interest bites in the off-season; numbers are in the balance file for playtesting.
- [Financing categories break code that assumes "not income = expense"] → task to audit every `IsIncome` use; finance-record tests cover the totals invariant with a loan.
- [A payment on the 1st that overdraws immediately starts the negative count] → intended; the warning on day 1 tells the player, and the Bank panel shows the next payment date in advance.
- [Rescue loans could loop: rescue, overdraw, rescue] → the ceiling stops it; then the bankruptcy warning and administration end the loop.
- [Old saves get a collateral value from today's prices] → acceptable; it only shapes the credit limit.
- [Save format bump collides with other open changes] → the second to land takes the next free version.

## Migration Plan

Save format migration as in decision 7. No rollback beyond loading a `.bak` save.

## Open Questions

- Exact default numbers will move in playtesting; they do not change the specs' structure.
- Should a loan's history (closed loans) be kept for the season summary? Not needed by any current spec.
