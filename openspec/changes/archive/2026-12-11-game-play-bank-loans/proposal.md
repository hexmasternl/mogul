# Proposal

> GitHub issue: [#47 [Game] - Bank loans, overdraft interest and debt rules](https://github.com/hexmasternl/mogul/issues/47)

## Why

The balance can only go up through income and down through spending: there is no way to borrow for a big project such as a chairlift or a gondola, and a negative balance has no consequence beyond blocking new builds. `docs/financial.md` §3 promises bank loans that grow with the resort, overdraft interest, and a forced loan after 30 days below zero, and the `Loans` finance category has been reserved for it since the finance panel landed. Loans give the player a real choice (build now and pay interest, or save up) and debt rules make bad finances felt without ending the game (game plan §13: no hard end).

## What Changes

- **Collateral value and credit limit (new):** the bank values the resort by what it is built of: the build cost of every standing structure plus land bought. The credit limit is a starter credit, plus a share of the collateral value, plus a multiple of the recent average monthly result when it is positive, minus the principal still owed, rounded down to Tl 10,000. Every factor lives in `balance.json`.
- **Voluntary loans (new):** the player picks an amount (Tl 50,000 steps up to the available credit) and a term of 1, 2, 3 or 5 seasons; the yearly rate follows the term. The amount is paid out at once. At most 3 voluntary loans at a time.
- **Monthly payments (new):** at the day change into the 1st of every month each loan takes a fixed annuity payment. The interest part is a **Loans** expense; the principal part is a financing movement. Payments may overdraw.
- **Early repayment (new):** a loan can be repaid in full when the balance covers the remaining principal (fee 0 % by default, tunable).
- **Overdraft interest (new):** every day that closes below zero is charged overdraft interest at a high yearly rate, as a Loans expense.
- **Debt rules (new):** the game counts consecutive days that close below zero, warns on the first one and with 10 days left, and on day 30 the bank forces a **rescue loan** on worse terms that brings the balance back to a small positive amount, as long as total debt stays within the bank's ceiling. If it can't, a 30-day **bankruptcy warning** starts; still negative at its end, the resort goes **into administration**: all loans and the overdraft become one administration loan at a penalty rate, the balance is set to zero, and no voluntary loans are possible until that loan is repaid. The game never ends.
- **Financing movements in the finance records:** loan payouts and principal repayments change the balance but are neither income nor expense, so profit and loss stay honest. The per-period totals rule accounts for them.
- **Bank panel (new):** opened from a new **Bank** button in the Finance panel and from the debt notifications' **Open Bank** action. Shows credit limit, available credit, debt status with days below zero or the countdown, active loans with rate, monthly payment, remaining principal and payments left, and a New loan form with a live payment and total-interest preview and an explicit confirm step. Touch-first: 44×44 reference-pixel targets, no hover, no right-click, edge-anchored and scrolling.
- **Saving:** loans, the negative-day counter, the debt status and the land-bought total are saved; the save format goes up one version and older saves load with no loans and a counter of zero.

Out of scope: partial early repayment, refinancing, difficulty levels and sandbox mode, a hard game over, selling assets, changing rates over time, collateral depreciation, the daily report and season summary. Loans and overdraft are under **Later** in `docs/financial.md` §12, so this is beyond the MVP list (game plan §15).

## Capabilities

### New Capabilities

- `bank-loans`: the collateral value, the credit limit, voluntary loans (amount, term, rate, annuity), monthly payments, early repayment, the loan limit, and saving the loans.
- `debt-rules`: overdraft interest, the negative-day counter, the debt warnings, the forced rescue loan, the bankruptcy warning, administration, and saving the debt state.
- `bank-panel`: the Bank panel UI (credit summary, debt status, loan list, New loan form, early repayment, confirm steps, touch and keyboard rules, live updates) and how it is opened.

### Modified Capabilities

- `finance-records`: financing movements (loan received, loan principal repaid) that change the balance without being income or expense; the per-period totals rule includes them; loan interest, overdraft interest and early-repayment fees are tagged Loans.
- `finance-panel`: a Bank button that opens the Bank panel, and a line for financing movements in the summary so the totals still explain the balance.

## Impact

- **Code (simulation):** new `Mogul.Simulation.Economy.Banking` (`Bank`, `Loan`, `LoanKind` (Voluntary, Rescue, Administration), `CreditLimit`, `DebtStatus`, `BankTuning`), created per `GameSession` (a new `GameSession.Banking.cs` partial) and stepped at the day change next to `Finance.OnDayChanged`. `Ledger` gains a financing booking path; `FinanceCategory` gains the two financing kinds. Collateral needs the lifetime build cost of each standing structure (a small asset register fed by Construction bookings and demolition) and the total paid for land.
- **Balance file:** a `bank` section in `Content/Resources/Economy/balance.json` with the starter credit, shares, rates, terms, limits and debt-rule days.
- **Code (UI):** `Mogul.UI.Hud.BankPanel` (uxml/uss/cs), a Bank button in `FinancePanel`, notification actions through `player-notifications`.
- **Saving:** a bank snapshot in `SaveSnapshot`; `SaveFormat.Current` goes to the next free version (29 today) with a migration to no loans.
- **Tests:** edit-mode tests for the credit limit, annuity maths and rounding, payments on the 1st, early repayment, overdraft interest, the counter, rescue loan, bankruptcy warning and administration, finance-record totals, determinism at any speed and the save round trip; UI tests for the Bank panel and the Finance panel button.
- **Docs:** `docs/financial.md` §3, §9 and §12 get the implemented rules and numbers.
- **Related:** `game-economy-balance-parameters` (owns `balance.json`; whichever lands second merges the `bank` section), #46 finance panel (landed), #48 pass types (independent). Other open changes also bump the save format; whichever lands second takes the next free version.

## Assumptions & open questions

- **Assumption:** the issue's "negative balance for more than 30 days blocks construction and research" is already stricter in the game: `build-costs` blocks every build from the first negative Taler and `research-budget` never overdraws. Those rules stay unchanged; day 30 triggers the forced rescue loan of `docs/financial.md` §3 instead.
- **Assumption:** no hard game over (game plan §13, and the issue asks for a warning flow instead). Administration is the end of the flow. Difficulty levels and sandbox mode are out of scope.
- **Assumption:** the bank's "resort value" is the new collateral value, not the visitors' resort value score of `resort-value`; there is no depreciation, and demolishing a structure lowers it at once.
- **Assumption (starting numbers, to be balanced):** starter credit Tl 500,000; 50 % of collateral; 6× the average monthly result of the last 3 complete months when positive; yearly rates 5 %, 5.5 %, 6 % and 7 % for 1, 2, 3 and 5 seasons (a season is 12 months); overdraft 18 % a year; rescue loan 2 seasons at the 2-season rate plus 6 points, topping the balance up to Tl 100,000; bank ceiling = starter credit + collateral value; administration loan 15 % over 5 seasons; at most 3 voluntary loans; early-repayment fee 0 %.
- **Assumption:** loan payouts and principal repayments are financing movements, not income or expense.
- **Open question:** should early repayment carry a fee?
- **Open question:** should the rescue loan or administration hurt reputation?
- **Open question:** how harsh should bankruptcy be in a future normal difficulty (`docs/financial.md` §13)?
