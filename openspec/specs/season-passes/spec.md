# season-passes Specification

## Purpose

Defines the season pass sale to local skiers once per season, how many passes sell, and how season-pass holders come to the resort as day visitors without buying passes, so the season pass price is a real decision for the player.

## Requirements

### Requirement: Season passes are sold once per season

Season passes SHALL be sold once per season, when the day's arrivals are made on the first day of the season on which the resort is open to the public and has a parking lot and a ski loop. If that day does not come by 31 December, no season passes MUST be sold that season. The price paid is the season pass price at the moment of the sale.

#### Scenario: Ready on opening day
- **GIVEN** a resort with a parking lot and a ski loop
- **WHEN** the resort opens to the public on 1 November 2026
- **THEN** season passes are sold that day, and not again that season

#### Scenario: Not ready
- **GIVEN** a resort that is open but has no parking lot
- **WHEN** a parking lot is built on 10 December 2026
- **THEN** season passes are sold on 10 December 2026

#### Scenario: Too late
- **GIVEN** a resort that first has a parking lot and a ski loop on 2 January 2027
- **WHEN** the rest of that season passes
- **THEN** no season passes are sold that season

### Requirement: How many season passes sell

The number of season passes sold SHALL be the base number of local buyers × the reputation factor × the price acceptance, rounded half up. The price acceptance MUST be 1 when the season price is at most 8 times the standard-period 1-day price, 0 when it is at least 16 times that price, and linear in between. A season price of Tl 0 has acceptance 1; a standard 1-day price of Tl 0 with a season price above 0 has acceptance 0. The base number and both ratio limits are balance parameters.

#### Scenario: Default prices
- **GIVEN** a base of 40 local buyers, reputation factor 1.0, a 1-day pass at Tl 45, standard at 100 % and a season pass at Tl 450
- **WHEN** season passes are sold
- **THEN** 30 season passes are sold (ratio 10, acceptance 0.75)

#### Scenario: Too expensive
- **GIVEN** a 1-day pass at Tl 45, standard at 100 % and a season pass at Tl 750
- **WHEN** season passes are sold
- **THEN** no season passes are sold

### Requirement: Season pass income

The season pass sale SHALL add the number sold × the season price to the balance and book it as lift-pass income on the day of the sale. It is not booked against a sales point.

#### Scenario: Sale booked
- **GIVEN** 30 season passes sold at Tl 450
- **WHEN** the sale happens
- **THEN** the balance rises by Tl 13,500 and lift-pass income today shows Tl 13,500

### Requirement: Holders come as day visitors

From the day after the sale, each open season day a number of holders SHALL come as day visitors: the holders × the day's visit rate (a balance parameter, higher on Saturday and Sunday than on weekdays), rounded half up. They MUST arrive and leave like other day visitors, come by car like them and take a parking lot when their car enters, in arrival order with the paying day visitors (game-play-main-road-cars: a car chooses its lot on entering, so holders no longer get the spaces first), and come only when day visitors can come.

#### Scenario: A Saturday
- **GIVEN** 30 holders and a Saturday visit rate of 0.35
- **WHEN** the day's day visitors arrive on an open Saturday
- **THEN** 11 holders arrive at parking lots between 08:00 and 10:00

#### Scenario: Parking full
- **GIVEN** one parking lot for 20 visitors, 11 holders coming and 30 paying day visitors wanted
- **WHEN** the day's day visitors arrive
- **THEN** 20 visitors arrive in all, holders and paying day visitors in the order their cars come, and the others are turned away

### Requirement: Holders ride without buying a pass

A season-pass holder SHALL hold a valid pass for every day until 30 April of the season and MUST NOT join a pass line or pay for passes.

#### Scenario: Straight to the lift
- **WHEN** a season-pass holder arrives at a parking lot
- **THEN** they walk to their first lift without visiting a sales point and pay nothing

### Requirement: Holders are saved

The number of season passes sold this season, the season they belong to, and whether each visitor is a season-pass holder SHALL be saved with the game. A save from before season passes existed MUST load with no holders and with this season's sale still to come.

#### Scenario: Round trip
- **GIVEN** 30 holders sold this season
- **WHEN** the game is saved and loaded
- **THEN** there are 30 holders and no second sale happens this season

#### Scenario: Older save
- **GIVEN** a save from before this change, made on 5 December 2026 after the day's arrivals, in an open resort with a parking lot and a ski loop
- **WHEN** it is loaded
- **THEN** there are no holders, and season passes are sold when the arrivals of 6 December 2026 are made
