## MODIFIED Requirements

### Requirement: One balance file holds every economic value

The game SHALL keep every economic value in one data file, `Content/Resources/Economy/balance.json`. The file MUST hold:

- the starting balance
- per lift type: the price per station, the price per metre and the running cost per game hour
- per building design: the build cost and the running cost per game hour (hotels, apartments, lodging, retail, parking)
- per accommodation option: the build cost and the running cost per game hour
- the prices per tree, per rock, per m³ of earth moved, per m² of ground reshaped and per metre of slope
- per mountain area: its land price
- the research budget presets and the Taler per research point
- the mechanic wage per day
- the money numbers of visitors: the price tolerance range, the price reputation weight, the rental price they expect, and the shop sale chance, range and margin
- the nightly value per guest per star of every accommodation type: hotel, apartment, guesthouse, hostel, and chalet per size
- the default prices and the price limits of lift passes, rental and nightly prices
- the price rounding steps

The simulation MUST read these values from the file and MUST NOT keep its own copy of them as code constants.

#### Scenario: A price edit needs no code change
- **GIVEN** the balance file gives the T-bar a price per station of Tl 100,000
- **WHEN** the file is changed to Tl 120,000 and a new game is started
- **THEN** a T-bar line is priced with Tl 120,000 per station

#### Scenario: Starting balance from the file
- **GIVEN** the balance file gives a starting balance of Tl 2,000,000
- **WHEN** the player starts a new game
- **THEN** the balance is Tl 2,000,000 before anything is built

#### Scenario: Wage from the file
- **GIVEN** the balance file gives a mechanic wage of Tl 230 per day
- **WHEN** a day passes with one hired mechanic
- **THEN** the wage booked for that mechanic is Tl 230

#### Scenario: Nightly value from the file
- **GIVEN** the balance file gives a 2-star Small chalet a nightly value of Tl 40 per guest
- **WHEN** the file is changed to Tl 45 and a new game is started
- **THEN** a newly built Small chalet with no options shows a nightly value of Tl 45 and a nightly price of Tl 45

## ADDED Requirements

### Requirement: Accommodation price targets

The shipped balance file SHALL meet these accommodation targets, checked by an automated test from the file and the accept rule: a bare Small chalet is worth about Tl 40 per guest, a fully built-out one about double, a 5-star Large chalet about Tl 200; and each type's top value keeps the order hostel < guesthouse < apartment < hotel < chalet.

#### Scenario: Chalet anchors
- **WHEN** the chalet tables are read from the shipped file
- **THEN** a 2-star Small chalet is worth Tl 35 to Tl 45, a 5-star Small chalet Tl 70 to Tl 90 and a 5-star Large chalet Tl 180 to Tl 220 per guest

#### Scenario: Type order
- **WHEN** the highest value of each type's table is compared
- **THEN** hostel < guesthouse < apartment < hotel < chalet

#### Scenario: More stars never cost less
- **WHEN** any table is read from the shipped file
- **THEN** each star's value is higher than the star below it

### Requirement: New resorts can let their beds

The shipped balance file SHALL let a new resort fill beds at default prices: at the start reputation, with the shipped tolerance range and price reputation weight, at least 45% of the possible tolerances MUST accept a price equal to the nightly value, and at reputation 50 at least 55%.

#### Scenario: Start reputation
- **WHEN** the share of the tolerance range that accepts a default price is computed at the start reputation
- **THEN** it is at least 45%

#### Scenario: Average reputation
- **WHEN** the same share is computed at reputation 50
- **THEN** it is at least 55%
