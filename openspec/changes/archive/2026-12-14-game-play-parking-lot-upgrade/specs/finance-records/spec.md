## MODIFIED Requirements

### Requirement: Finance categories

The game SHALL have one list of finance categories. Income categories: **Lift passes**, **Accommodation**, **Food & drink**, **Ski school**, **Rentals**, **Parking**, **Other income**. Expense categories: **Construction**, **Land & permits**, **Running costs**, **Wages**, **Research**, **Snowmaking**, **Loans**, **Other expenses**. Financing categories: **Loan received** and **Loan repaid**. Each category MUST have a display name and MUST be exactly one of income, expense or financing. Adding a category MUST NOT change how categories in older saves are read.

#### Scenario: Every category is classified
- **WHEN** every finance category is checked
- **THEN** each has a display name and is exactly one of income, expense or financing, Lift passes is income, Parking is income, Construction is an expense, and Loan received is financing

#### Scenario: Older save keeps its categories
- **WHEN** a save from before the Parking category existed is loaded
- **THEN** every saved total is in the same category as before

### Requirement: Totals per structure

For each built structure the game SHALL keep, for today, this month and this season year, its income, its running costs and its build cost. Its **profit** is its income minus its running costs. Parking fees MUST count as income of the lot the car parked at. Resort-wide bookings (wages, research, land and sources without a structure) MUST NOT be spread over structures.

#### Scenario: Hotel profit
- **WHEN** a hotel earns Tl 3,000 from rooms and costs Tl 1,100 in running costs this month
- **THEN** its income this month is Tl 3,000, its costs Tl 1,100 and its profit Tl 1,900

#### Scenario: Lot income
- **WHEN** 50 cars each pay a Tl 3 parking fee at a lot today
- **THEN** the lot's income today is Tl 150, and today's Parking total is Tl 150
