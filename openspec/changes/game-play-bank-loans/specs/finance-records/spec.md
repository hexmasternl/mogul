## MODIFIED Requirements

### Requirement: Finance categories

The game SHALL have one list of finance categories. Income categories: **Lift passes**, **Accommodation**, **Food & drink**, **Ski school**, **Rentals**, **Other income**. Expense categories: **Construction**, **Land & permits**, **Running costs**, **Wages**, **Research**, **Snowmaking**, **Loans**, **Other expenses**. Financing categories: **Loan received** and **Loan repaid**. Each category MUST have a display name and MUST be exactly one of income, expense or financing.

#### Scenario: Every category is classified
- **WHEN** every finance category is checked
- **THEN** each has a display name and is exactly one of income, expense or financing, Lift passes is income, Construction is an expense, and Loan received is financing

### Requirement: Totals per period

The game SHALL keep, per finance category, the total for **today**, **this month** and **this season year**. The season year runs from 1 November to 31 October. Today starts at the game day change, this month on the 1st, and the season year on 1 November. For each period, total income minus total expenses plus Loan received minus Loan repaid MUST equal the balance at the end of the period (or now) minus the balance at its start.

#### Scenario: Totals add up
- **GIVEN** the balance was Tl 500,000 at the start of today
- **WHEN** today Tl 12,000 of lift passes are sold, Tl 3,400 of running costs and Tl 460 of wages are booked
- **THEN** today's Lift passes total is Tl 12,000, Running costs Tl 3,400, Wages Tl 460, and the balance is Tl 508,140

#### Scenario: Totals add up with a loan
- **GIVEN** the balance was Tl 500,000 at the start of today
- **WHEN** today the player takes a loan of Tl 1,200,000 and Tl 3,400 of running costs are booked
- **THEN** today's Loan received total is Tl 1,200,000, the result is a loss of Tl 3,400, and the balance is Tl 1,696,600

#### Scenario: New month
- **WHEN** the game date changes from 31 January to 1 February
- **THEN** this month's totals start again at zero, and the season year's totals still contain January

#### Scenario: New season year
- **WHEN** the game date changes from 31 October to 1 November
- **THEN** the season year's totals start again at zero and the ended season year's monthly results are kept as history

## ADDED Requirements

### Requirement: Financing does not change the result

Loan received and Loan repaid SHALL NOT count as income or expense: they MUST NOT change any period's result, any monthly result in the history, or any structure's totals.

#### Scenario: Loan month
- **GIVEN** January ends with Tl 400,000 income and Tl 300,000 expenses, and the player took a loan of Tl 1,000,000 in January
- **WHEN** January's monthly result is recorded
- **THEN** it is a profit of Tl 100,000

### Requirement: Loan money flows are tagged

Loan money flows SHALL be tagged as follows: a loan paid out (voluntary, rescue or administration): Loan received; the principal part of a payment or an early repayment: Loan repaid; the interest part of a payment, overdraft interest and early-repayment fees: Loans. None of them MUST belong to a structure.

#### Scenario: A monthly payment
- **WHEN** a payment of Tl 102,729 with Tl 5,000 interest is taken
- **THEN** a Loans booking of Tl 5,000 and a Loan repaid booking of Tl 97,729 are recorded, both without a structure
