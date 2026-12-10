# amenity-catalogue Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Three amenities

The game SHALL offer exactly 3 amenities, in this order: Lift pass office, Locker room and Toilet block. Each MUST have a unique, stable identifier that does not change between game versions: `amenity.pass-office`, `amenity.lockers` and `amenity.toilets`.

#### Scenario: Full catalogue
- **WHEN** the amenity catalogue is read
- **THEN** it contains Lift pass office, Locker room and Toilet block, in that order, and nothing else, with the identifiers `amenity.pass-office`, `amenity.lockers` and `amenity.toilets`

### Requirement: Footprints and regions

Each amenity SHALL have a fixed rectangular footprint that includes its entrance on the front edge: Lift pass office 10 × 8 m, Locker room 8 × 6 m, Toilet block 6 × 4 m (width × depth). Every amenity MAY stand anywhere on the playable map, valley and mountain alike.

#### Scenario: Footprint per amenity
- **WHEN** the footprints of the catalogue are read
- **THEN** the Lift pass office is 10 × 8 m, the Locker room 8 × 6 m and the Toilet block 6 × 4 m, and each allows the whole map

### Requirement: Capacities

Each amenity SHALL have a fixed capacity: the Lift pass office serves 120 visitors per game hour, the Locker room holds 80 lockers and the Toilet block takes 6 visitors at once. The values are provisional and kept in one tuning place.

#### Scenario: Capacities
- **WHEN** the capacities of the catalogue are read
- **THEN** the Lift pass office serves 120 per game hour, the Locker room has 80 lockers and the Toilet block takes 6 at once

### Requirement: Amenities are priced

The price list SHALL give every amenity a build cost and a running cost per game hour in whole Taler, both above zero. The provisional prices are: Lift pass office Tl 80,000 and Tl 8 per hour, Locker room Tl 60,000 and Tl 4 per hour, Toilet block Tl 40,000 and Tl 5 per hour.

#### Scenario: Every amenity priced
- **WHEN** every amenity is looked up in the price list
- **THEN** each has a build cost and a running cost per game hour above zero

#### Scenario: Provisional prices
- **WHEN** the amenity prices are read
- **THEN** the Lift pass office costs Tl 80,000 and Tl 8 per hour, the Locker room Tl 60,000 and Tl 4, and the Toilet block Tl 40,000 and Tl 5

### Requirement: Available from the start

Every amenity SHALL be buildable in a new game without any research.

#### Scenario: New game
- **WHEN** the Services picker is opened in a new game
- **THEN** the three amenity cards carry no research lock
