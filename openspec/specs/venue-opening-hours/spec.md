# venue-opening-hours Specification

## Purpose

TBD - created by archiving change game-play-food-drink-catalogue-expansion. Update Purpose after archive.

## Requirements

### Requirement: Opening hours per placement class

Every venue SHALL admit guests only within its opening hours:

- Valley designs: from 16:30 to 21:00, with the last admission at 20:30.
- Mountain designs: from lift opening to 16:00.
- Slopeside designs: as a restaurant from lift opening to 16:00, and as a party bar from 16:00 to 19:00 while connected to the valley (`apres-ski-parties`).
- The legacy Après-ski dancing: from lift opening to 19:00. It is a plain bar from 16:00, without a party show.

The hours MUST be tunable values in one place, not repeated in code.

#### Scenario: Pub before opening
- **WHEN** a visitor walks to a Village Pub at 15:45
- **THEN** the pub does not admit them

#### Scenario: Pub in the evening
- **WHEN** a visitor reaches a Village Pub with free seats at 17:10
- **THEN** the pub admits them

#### Scenario: Last admission
- **WHEN** a visitor reaches an open Pizzeria at 20:40
- **THEN** the Pizzeria does not admit them

#### Scenario: Alpine hut after four
- **WHEN** a skier reaches an Alpine hut at 16:20
- **THEN** the hut does not admit them

### Requirement: Igloo Bar only in the season

The Igloo Bar SHALL be open only while the resort's season runs, in addition to the valley hours.

#### Scenario: Season running
- **GIVEN** the season is running
- **WHEN** a visitor reaches the Igloo Bar at 18:00
- **THEN** the Igloo Bar admits them

### Requirement: Guests leave at closing time

At a venue's closing time, every guest still inside or on its terrace SHALL leave and go on with their routine (home, to their car, or skiing down from a mountain or slopeside venue). After closing, the venue MUST hold no guests.

#### Scenario: Valley closing
- **GIVEN** three guests inside a Disco at 20:59
- **WHEN** the clock reaches 21:00
- **THEN** the three guests leave and walk home, and the Disco is empty

### Requirement: Venue status

Every venue SHALL have a status at any time: Open (within its hours, with free seats), Full (within its hours, every seat taken), Closed (outside its hours, with the next opening time), Party (a slopeside venue during its party hours) or Party closed: no slope to the valley (a slopeside venue during party hours without a valley connection). The status MUST follow the clock, the occupancy and the connection without a delay of more than one game minute.

#### Scenario: Closed status
- **WHEN** the status of a Lounge Bar is read at 11:00
- **THEN** it is Closed, opening at 16:30

#### Scenario: Full
- **GIVEN** a Schnapps Hütte with 20 seats and 20 guests at 18:00
- **WHEN** its status is read
- **THEN** it is Full
