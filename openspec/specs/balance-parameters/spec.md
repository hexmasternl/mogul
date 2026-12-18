# balance-parameters Specification

## Purpose

TBD - created by archiving change game-economy-balance-parameters. Update Purpose after archive.

## Requirements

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

### Requirement: Loaded when a session starts

The game SHALL read and parse the balance file once, when the first session needs it, and every session MUST use the parsed values for its whole life. The balance values are a rule of the game, not player state: they MUST NOT be written to a save. A loaded game MUST use the current file's values and keep its saved balance.

#### Scenario: Loaded game uses current prices
- **GIVEN** a game saved with a balance of Tl 640,000
- **WHEN** the T-bar price per metre in the file has changed and the game is loaded
- **THEN** the balance is Tl 640,000 and a new T-bar line is priced with the changed price per metre

### Requirement: The balance file is checked

An automated check SHALL report every problem in a balance file, each naming the value it is about. Its findings are:

- a catalogue item with no entry (lift type, building design, accommodation option or area)
- an entry for an id that is in no catalogue
- a build price, station price, price per metre, running cost or starting balance that is zero or below
- a broken price order from the `build-costs` "Bigger and more luxurious costs more" requirement
- rounding steps that are not positive, not in descending `from` order, or have no step from 0
- a fixed one-off price that is not already round by the rounding steps (building, option and land prices, the starting balance and default player prices)
- a default player price outside its limits

In the editor and in development builds, a shipped file with problems MUST log one error that lists them. An automated test MUST run the check on the shipped file and expect no problems.

#### Scenario: Missing lift type
- **WHEN** the balance file has no entry for the Gondola 10
- **THEN** the check reports that `lift.gondola.10` has no balance entry

#### Scenario: Broken tier order
- **WHEN** the balance file gives the T-bar a higher price per metre than the fixed-grip Double
- **THEN** the check reports the lift tier order for the price per metre

#### Scenario: Price that is not round
- **WHEN** the balance file gives the Small Regular hotel a build cost of Tl 4,012,345
- **THEN** the check reports that this price is not round

#### Scenario: Shipped file is clean
- **WHEN** the check runs on the shipped balance file
- **THEN** it reports no problems

### Requirement: Partial overrides

The game SHALL be able to merge a partial override document over the base balance file. Merging works on keys:

- objects are merged key by key
- a number, text or list in the override replaces the base value
- every value the override does not name keeps its base value

An override key that the base file does not have MUST be reported as an error. The merged result MUST pass the same check as the base file. This change ships no override files.

#### Scenario: One value overridden
- **GIVEN** an override that sets only the starting balance to Tl 1,000,000
- **WHEN** it is merged over the base file
- **THEN** the starting balance is Tl 1,000,000 and every other value equals the base file

#### Scenario: One lift overridden
- **GIVEN** an override that sets only the T-bar's price per station
- **WHEN** it is merged over the base file
- **THEN** the T-bar's price per station is the override's value, and its price per metre and running cost are the base values

#### Scenario: Typo in an override
- **WHEN** an override names a section `lfits` that the base file does not have
- **THEN** the merge reports the unknown key `lfits`

### Requirement: First balance targets

The shipped balance file SHALL meet these targets, checked by an automated test from the file and the price rules:

- **Affordable start:** a reference first resort costs at most 60% of the starting balance, with every price rounded as players pay it. The reference resort is:
  - two Button lifts of 400 m and one T-bar of 640 m, each clearing 20 trees
  - four slopes of 600 m, each clearing 100 trees and 5 rocks, with 3,000 m² reshaped and 2,000 m³ of earth moved
- **Pays its way:** the reference starter resort's (see `starter-resort-economy`) running costs for one day cost at most 60% of the income of 100 day visitors buying a 1-day pass at its default price. A day counts the lifts for the lift opening hours (see `lift-opening-hours`), the buildings, the parking lot and the road for 24 game hours, and one mechanic's daily wage.
- **Something to save up for:**
  - a 1,000 m fixed-grip Double costs at least 25% of the starting balance
  - a 1,500 m Detachable Quad costs more than the starting balance

#### Scenario: Reference first resort is affordable
- **WHEN** the reference first resort is priced from the shipped file
- **THEN** its total is at most 60% of the starting balance

#### Scenario: Reference resort covers its running costs
- **WHEN** the daily running cost of the reference starter resort (its lifts for the lift opening hours, its buildings, parking lot and road for 24 game hours, and one mechanic) is compared with 100 default 1-day passes
- **THEN** the running cost is at most 60% of the passes' income

#### Scenario: Lifts count only their opening hours
- **GIVEN** the lift opening hours run from 08:30 to 17:30
- **WHEN** the daily running cost of the reference starter resort's lifts is computed for the target
- **THEN** each lift counts 9 hours of its hourly running cost, not 24

#### Scenario: Bigger lifts stay a goal
- **WHEN** a 1,500 m Detachable Quad is priced from the shipped file
- **THEN** it costs more than the starting balance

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

### Requirement: Parking values in the balance file

The balance file SHALL hold, per parking lot type, its fixed base build price, its build price per space and its running cost per space per game hour, and for the parking fee: the default fee, the fee limits, the willingness anchors (number of lifts and Taler), the fee drive-on warning threshold and its period in game days. The simulation MUST read these values from the file and MUST NOT keep its own copy of them as code constants. The balance check MUST report willingness anchors that are not in rising order of lifts, a willingness that falls with more lifts, a default fee outside its limits, and a Large parking lot that costs less to build at its default size, or less to run per space, than a Parking lot.

#### Scenario: Willingness from the file
- **GIVEN** the balance file gives the anchor at 1 lift as Tl 3
- **WHEN** the file is changed to Tl 4 and a new game is started
- **THEN** at 1 lift a car with tolerance 1.0 will pay up to Tl 4 for parking

#### Scenario: Broken anchors
- **WHEN** the balance file gives Tl 8 at 11 lifts and Tl 6 at 26 lifts
- **THEN** the check reports that the parking willingness falls with more lifts

#### Scenario: Large lot cheaper
- **WHEN** the balance file prices a default Large parking lot below a default Parking lot
- **THEN** the check reports the parking lot price order

### Requirement: Lift build prices

The shipped balance file SHALL price every lift type at half of its first-pass price per station and price per metre, so new lifts are within reach of a growing resort. Lift running costs MUST NOT change with it, and the lift tier order and the "First balance targets" MUST still hold. An automated test MUST check reference lines priced from the shipped file on open ground with no trees.

#### Scenario: T-bar reference line
- **WHEN** a 640 m T-bar on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 180,000

#### Scenario: Double reference line
- **WHEN** a 1,000 m fixed-grip Double on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 650,000

#### Scenario: Detachable Quad reference line
- **WHEN** a 1,500 m Detachable Quad on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 3,675,000

#### Scenario: Running costs unchanged
- **WHEN** the shipped file's lift entries are read
- **THEN** the Button lift runs at Tl 25, the T-bar at Tl 40 and the fixed-grip Double at Tl 90 per game hour

#### Scenario: Targets still hold
- **WHEN** the balance check and the first balance targets run on the shipped file
- **THEN** the check reports no problems and every target is met
