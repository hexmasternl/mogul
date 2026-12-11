# bank-loans Specification

## Purpose

Defines how the resort borrows from the bank: the collateral value the bank lends against, the credit limit, taking voluntary loans with a term and a rate, the monthly annuity payments, early repayment, and keeping loans across saves.

## Requirements

### Requirement: Collateral value

The game SHALL keep a **collateral value** in whole Taler: the sum of the build cost paid for every standing structure, including upgrades and options bought for it, plus everything paid for land. Demolishing or replacing a structure MUST remove its build cost from the collateral value at once. Refunds MUST lower it by the refunded amount. There is no depreciation.

#### Scenario: Building raises collateral
- **GIVEN** the collateral value is Tl 0
- **WHEN** the player builds a T-bar for Tl 363,000
- **THEN** the collateral value is Tl 363,000

#### Scenario: Demolishing lowers collateral
- **GIVEN** a collateral value of Tl 625,000 that includes a Button lift built for Tl 131,000
- **WHEN** the player demolishes that Button lift
- **THEN** the collateral value is Tl 494,000

#### Scenario: Land counts
- **WHEN** the player buys an area for Tl 400,000
- **THEN** the collateral value rises by Tl 400,000

### Requirement: Credit limit

The **credit limit** SHALL be the starter credit, plus the collateral share times the collateral value, plus the profit multiple times the average monthly result of the last 3 complete months when that average is above zero, minus the principal still owed on all loans. It MUST be rounded down to Tl 10,000 and MUST NOT be below zero. With fewer than 3 complete months, the complete months so far are averaged; with none, the profit term is zero.

#### Scenario: New game
- **GIVEN** a new game with no structures and no complete month
- **WHEN** the credit limit is computed with the default tuning
- **THEN** it is Tl 500,000

#### Scenario: Grown resort
- **GIVEN** a collateral value of Tl 2,000,000, an average monthly result of +Tl 50,000 over the last 3 months and Tl 300,000 principal owed
- **WHEN** the credit limit is computed with the default tuning
- **THEN** it is Tl 1,500,000

#### Scenario: Losses do not count against the limit
- **GIVEN** a collateral value of Tl 1,000,000, an average monthly result of −Tl 20,000 and nothing owed
- **WHEN** the credit limit is computed with the default tuning
- **THEN** it is Tl 1,000,000

### Requirement: Bank tuning in the balance file

Every bank number SHALL be read from the economy balance file: starter credit, collateral share, profit multiple, the yearly rate per term, the amount step, the maximum number of voluntary loans, the early-repayment fee, the overdraft rate, the rescue loan's extra points, term and top-up, the administration rate and term, and the debt-rule day counts. The defaults MUST be those in the design. A missing or invalid value MUST fail the balance file check.

#### Scenario: Tuned starter credit
- **GIVEN** the balance file sets the starter credit to Tl 800,000
- **WHEN** a new game computes its credit limit with no structures
- **THEN** the credit limit is Tl 800,000

### Requirement: Loan terms and rates

A voluntary loan SHALL have a term of 1, 2, 3 or 5 seasons, where a season is 12 monthly payments, and the yearly interest rate that the balance file gives for that term. The default rates MUST be 5 %, 5.5 %, 6 % and 7 %.

#### Scenario: Longer term costs more
- **WHEN** the rates for the 1-season and the 5-season term are compared
- **THEN** the 5-season rate is higher

### Requirement: Taking a voluntary loan

The player SHALL be able to take a voluntary loan of any multiple of Tl 50,000, from Tl 50,000 up to the credit limit, unless 3 voluntary loans are already active, the resort is under a bankruptcy warning, or it is in administration. The amount MUST be added to the balance at once as a financing movement, and the loan MUST be listed with its amount, rate, term, monthly payment and remaining principal.

#### Scenario: Take a loan
- **GIVEN** a balance of Tl 300,000 and a credit limit of Tl 1,500,000
- **WHEN** the player takes a loan of Tl 1,200,000 over 1 season
- **THEN** the balance is Tl 1,500,000, a loan of Tl 1,200,000 at 5 % with 12 payments left is listed, and the credit limit is Tl 300,000

#### Scenario: Above the limit
- **GIVEN** a credit limit of Tl 500,000
- **WHEN** the player tries to take a loan of Tl 550,000
- **THEN** no loan is taken and the balance is unchanged

#### Scenario: Too many loans
- **GIVEN** 3 voluntary loans are active
- **WHEN** the player tries to take another loan
- **THEN** no loan is taken and the reason given is that at most 3 loans can run at a time

### Requirement: Monthly annuity payment

Every loan SHALL have a fixed monthly payment `P × r / (1 − (1 + r)^−n)`, with P the amount, r the yearly rate divided by 12 and n the number of payments, rounded to whole Taler. Each payment's interest part MUST be the remaining principal times r, rounded to whole Taler; the rest is principal. The last payment MUST pay off exactly the remaining principal plus its interest.

#### Scenario: Payment of a one-season loan
- **WHEN** a loan of Tl 1,200,000 at 5 % over 1 season is taken
- **THEN** its monthly payment is Tl 102,729 and its total interest over the 12 payments is Tl 32,747

#### Scenario: First payment split
- **WHEN** the first payment of that loan is taken
- **THEN** Tl 5,000 is interest and Tl 97,729 is principal, and Tl 1,102,271 remains

### Requirement: Payments on the first of the month

At the game day change into the 1st of each month, every active loan taken before that day change SHALL take one payment. The interest part MUST be booked as a Loans expense and the principal part as a financing movement. Payments MUST be taken even when they take the balance below zero. A loan with no principal left MUST be closed and removed from the list.

#### Scenario: Paid on the 1st
- **GIVEN** a loan taken on 14 January
- **WHEN** the day changes from 31 January to 1 February
- **THEN** its first payment is taken, its interest shows in February's Loans expense, and 11 payments are left

#### Scenario: Off-season
- **WHEN** the day changes into 1 July with an active loan
- **THEN** the payment is taken as on any other 1st

#### Scenario: Payment overdraws
- **GIVEN** a balance of Tl 40,000 and a monthly payment of Tl 102,729
- **WHEN** the payment is taken
- **THEN** the balance is −Tl 62,729

#### Scenario: Last payment
- **WHEN** the twelfth payment of a one-season loan is taken
- **THEN** the remaining principal is Tl 0 and the loan is no longer listed

### Requirement: Early repayment

The player SHALL be able to repay any loan in full at any time when the balance is at least its remaining principal plus the early-repayment fee (the fee share times the remaining principal, rounded to whole Taler; 0 % by default). The principal MUST be booked as a financing movement and the fee as a Loans expense. No interest is charged for the rest of the term.

#### Scenario: Repay early
- **GIVEN** a balance of Tl 1,500,000 and a loan with Tl 1,102,271 remaining
- **WHEN** the player repays it
- **THEN** the balance is Tl 397,729, the loan is no longer listed, and no further payments are taken for it

#### Scenario: Not enough money
- **GIVEN** a balance of Tl 500,000 and a loan with Tl 1,102,271 remaining
- **WHEN** the player tries to repay it
- **THEN** nothing is repaid and the reason says Tl 1,102,271 is needed

### Requirement: Same results at any game speed

Loan payouts, payments, repayments and the credit limit SHALL depend only on simulated time and the player's actions, never on the frame rate or the game speed.

#### Scenario: Fast forward through a month change
- **WHEN** the same resort with one loan runs from 25 January to 5 February once at normal speed and once at the highest game speed
- **THEN** the balance, the remaining principal and the Loans totals are the same in both runs

### Requirement: Loans survive saving

All loans (kind, amount, rate, term, monthly payment, remaining principal, payments left, date taken) and the collateral value's inputs SHALL be saved with the game and restored on load. A save from before this change MUST load with no loans, and each standing structure MUST enter the collateral value at its price from the current price list (without clearing costs).

#### Scenario: Round trip
- **WHEN** a game with two loans is saved and loaded
- **THEN** both loans are listed with the same remaining principal and payments left, and the next 1st takes the same payments as before saving

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** no loans are listed, a standing T-bar adds its current list price to the collateral value, and the game runs on
