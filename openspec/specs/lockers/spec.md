# lockers Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Who wants a locker

A visitor SHALL want a locker when they are a day visitor, or a stay guest whose accommodation entrance lies more than 300 m walking from the nearest lift base-station entrance. Other visitors MUST never rent a locker.

#### Scenario: Stay guest near the lift
- **GIVEN** a stay guest whose apartment is 150 m from a lift base station
- **WHEN** they go out
- **THEN** they do not rent a locker

### Requirement: Renting a locker when going out

A visitor who wants a locker and has none SHALL, when going out after any rental and pass purchase, rent one at the nearest Locker room with a free locker that stands within 200 m straight-line of the lift base station they set out for. When there is none, they MUST go on without. Renting is instant and holds one locker until the visitor goes home for the day.

#### Scenario: Locker room at the base
- **GIVEN** a Locker room with free lockers 80 m from a lift's base station
- **WHEN** a day visitor sets out for that lift and accepts the price
- **THEN** they take a locker there, and the locker is free again when they go home

#### Scenario: Full
- **GIVEN** a Locker room whose 80 lockers are all in use
- **WHEN** another day visitor passes it
- **THEN** they go on without a locker

### Requirement: Resort-wide locker price

The resort SHALL have one locker price per day in whole Taler, from 0 to 99, that applies to every Locker room. A new game MUST start at Tl 5. A change MUST apply to the next visitor who rents.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the locker price is Tl 5 per day

#### Scenario: Limits
- **WHEN** the player types 150 into the locker price field
- **THEN** the price is limited to Tl 99

### Requirement: Visitors accept or refuse the locker price

A visitor about to rent SHALL compare the locker price with a locker value of Tl 8 × their group's tolerance (between 0.85 and 1.25). If the price is higher, they MUST refuse for the day, keep skiing and pay nothing.

#### Scenario: Fair price
- **GIVEN** the locker price is Tl 5
- **WHEN** 20 visitors who want a locker reach a Locker room with free lockers
- **THEN** all of them rent

#### Scenario: Too expensive
- **GIVEN** the locker price is Tl 20
- **WHEN** 20 such visitors reach it
- **THEN** none of them rent and no locker income is booked

### Requirement: Locker income is its own category

Every rental SHALL add the price to the balance and be booked as locker income, today and this season, per Locker room and in total, next to the other income categories. Today's figures MUST reset at the start of each game day and the season figures at the start of each season.

#### Scenario: One day
- **WHEN** 40 visitors rent a locker at Tl 5 in one day
- **THEN** the balance rises by Tl 200 and locker income today shows Tl 200

### Requirement: Locker state is saved

A save SHALL contain the locker price, which visitor holds which locker, the refusals today and today's and this season's locker income. Loading and running on MUST give the same rentals and income as running on without saving. A save from before this change MUST load with the default price, no lockers in use and no locker income.

#### Scenario: Round trip
- **WHEN** a game is saved at noon with 30 lockers in use and continued
- **THEN** the same 30 visitors hold their lockers and free them when they go home
