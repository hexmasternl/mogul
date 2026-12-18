# Spec Delta

## MODIFIED Requirements

### Requirement: One balance file holds every economic value

The game SHALL keep every economic value in one data file, `Content/Resources/Economy/balance.json`. The file MUST hold:

- the starting balance
- per lift type: the price per station, the price per metre and the running cost per game hour
- per building design: the build cost and the running cost per game hour (hotels, apartments, lodging, retail, parking, food and drink)
- per food and drink design: the spend per visit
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

#### Scenario: Venue spend from the file
- **GIVEN** the balance file gives the Village Pub a spend per visit of Tl 12
- **WHEN** the file is changed to Tl 14 and a new game is started
- **THEN** a visit to a Village Pub pays Tl 14
