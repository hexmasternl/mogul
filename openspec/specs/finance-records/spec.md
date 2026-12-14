# finance-records Specification

## Purpose

Defines how every change of the balance is recorded: its finance category and structure, totals for today, this month and the season year, daily closing balances, monthly results, the lift-pass share per lift, and saving the records.

## Requirements

### Requirement: Finance categories

The game SHALL have one list of finance categories. Income categories: **Lift passes**, **Accommodation**, **Food & drink**, **Ski school**, **Rentals**, **Parking**, **Other income**. Expense categories: **Construction**, **Land & permits**, **Running costs**, **Wages**, **Research**, **Snowmaking**, **Loans**, **Other expenses**. Financing categories: **Loan received** and **Loan repaid**. Each category MUST have a display name and MUST be exactly one of income, expense or financing. Adding a category MUST NOT change how categories in older saves are read.

#### Scenario: Every category is classified
- **WHEN** every finance category is checked
- **THEN** each has a display name and is exactly one of income, expense or financing, Lift passes is income, Parking is income, Construction is an expense, and Loan received is financing

#### Scenario: Older save keeps its categories
- **WHEN** a save from before the Parking category existed is loaded
- **THEN** every saved total is in the same category as before

### Requirement: Every booking has a category

Every change of the balance, except restoring a save, SHALL be recorded with a finance category, its amount and the game date and time it happened. A booking that belongs to one structure MUST also record that structure. The Other income and Other expenses categories MUST only be used where no other category fits.

#### Scenario: Structure recorded
- **WHEN** an hourly running cost is booked for a T-bar
- **THEN** the booking records the Running costs category, the amount, the game date and time, and the T-bar

### Requirement: Existing money flows are tagged

The existing money flows SHALL be tagged as follows:

- a build charged on Confirm or Place: Construction, with the built structure
- buying an accommodation option: Construction, with its building; a refund lowers Construction for that building
- hourly running costs: Running costs, per structure (see `running-costs`)
- mechanic wages: Wages
- lift passes sold: Lift passes
- accommodation paid by guests: Accommodation, with the building

#### Scenario: Building a lift
- **WHEN** the player confirms a T-bar priced Tl 684,000
- **THEN** a Construction booking of Tl 684,000 for that T-bar is recorded

#### Scenario: Guests pay for a room
- **WHEN** a guest pays Tl 150 for a night in a hotel
- **THEN** an Accommodation booking of Tl 150 for that hotel is recorded

#### Scenario: Option refund
- **WHEN** the player removes an accommodation option and gets Tl 2,000 back
- **THEN** Construction for that period is Tl 2,000 lower and income is unchanged

#### Scenario: Nothing falls through
- **WHEN** a resort with lifts, a hotel with an option, apartments, a parking lot and a mechanic runs for one full game day with visitors
- **THEN** no booking in that day is in Other income or Other expenses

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

### Requirement: Totals per structure

For each built structure the game SHALL keep, for today, this month and this season year, its income, its running costs and its build cost. Its **profit** is its income minus its running costs. Parking fees MUST count as income of the lot the car parked at. Resort-wide bookings (wages, research, land and sources without a structure) MUST NOT be spread over structures.

#### Scenario: Hotel profit
- **WHEN** a hotel earns Tl 3,000 from rooms and costs Tl 1,100 in running costs this month
- **THEN** its income this month is Tl 3,000, its costs Tl 1,100 and its profit Tl 1,900

#### Scenario: Lot income
- **WHEN** 50 cars each pay a Tl 3 parking fee at a lot today
- **THEN** the lot's income today is Tl 150, and today's Parking total is Tl 150

### Requirement: Lift-pass share per lift

Each lift SHALL count its rides each day. At the game day change, the day's Lift passes income SHALL be shared over the lifts in proportion to their rides that day times their vertical rise in whole metres. The shares count as that lift's income for the day, month and season year. They MUST NOT change the balance or the category totals. With no rides that day, nothing is shared.

#### Scenario: Two lifts
- **GIVEN** today's Lift passes income is Tl 1,000
- **AND** lift A had 100 rides with a 100 m rise and lift B had 100 rides with a 300 m rise
- **WHEN** the day changes
- **THEN** lift A's income for that day is Tl 250 and lift B's Tl 750, and the balance is unchanged by the sharing

### Requirement: Lift-pass shares add up exactly

The lift-pass shares SHALL add up exactly to the day's Lift passes income. Each lift MUST get its rounded-down share, and the rest MUST go to the lift with the largest weight (on a tie, the lowest id).

#### Scenario: Rounding
- **GIVEN** today's Lift passes income is Tl 100 and three lifts have equal weights
- **WHEN** the day changes
- **THEN** the lifts get Tl 34, Tl 33 and Tl 33, the Tl 34 going to the lowest id

### Requirement: Balance and result history

The game SHALL record the closing balance of every day of the current season year, and the income and expenses of each month of the current season year. For each earlier season year it MUST keep the income and expenses of each of its 12 months.

#### Scenario: Closing balance
- **WHEN** the day changes from 14 to 15 January with a balance of Tl 842,300
- **THEN** the closing balance for 14 January is Tl 842,300

### Requirement: Same results at any game speed

Bookings, period totals, shares and history SHALL depend only on simulated time, never on the frame rate or the game speed.

#### Scenario: Speed
- **WHEN** the same resort runs for 3 game days once at normal speed and once at the highest game speed
- **THEN** every category total, structure total and closing balance is the same in both runs

### Requirement: Finance records survive saving

The finance records (period totals, structure totals, closing balances, monthly results and history, and today's rides per lift) SHALL be saved with the game and restored on load. A save from before this change MUST load with empty records for the save's season year and the loaded balance as today's opening balance.

#### Scenario: Round trip
- **WHEN** the player saves on 20 January, loads the save and opens the finance records
- **THEN** every total, closing balance and monthly result is the same as before saving

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** all totals are zero, the balance is unchanged, and the next booking is recorded normally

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
