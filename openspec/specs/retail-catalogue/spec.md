# retail-catalogue Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: Four retail designs

The game SHALL offer exactly 4 retail designs in two kinds, in this order: Ski rental and Slope-side rental (kind rental), Sports shop and Slope-side shop (kind shop). Each MUST have a unique, stable identifier that does not change between game versions: `retail.ski-rental`, `retail.slope-side-rental`, `retail.sports-shop` and `retail.slope-side-shop`.

#### Scenario: Full catalogue
- **WHEN** the retail catalogue is read
- **THEN** it contains Ski rental, Slope-side rental, Sports shop and Slope-side shop, in that order, and nothing else

#### Scenario: Kinds
- **WHEN** the kinds of the 4 designs are read
- **THEN** Ski rental and Slope-side rental are of kind rental, and Sports shop and Slope-side shop are of kind shop

### Requirement: Footprints

Each retail design SHALL have a fixed rectangular footprint that includes its forecourt and entrance: Ski rental 16 × 12 m, Slope-side rental 10 × 8 m, Sports shop 14 × 10 m, Slope-side shop 8 × 6 m (width × depth). The footprint is what the placement check and the overlap rule use, and the entrance lies on the front edge of the footprint.

#### Scenario: Footprint per design
- **WHEN** the footprints of the catalogue are read
- **THEN** the Ski rental is 16 × 12 m, the Slope-side rental 10 × 8 m, the Sports shop 14 × 10 m and the Slope-side shop 8 × 6 m

### Requirement: Where each design may stand

The Ski rental and the Sports shop SHALL be allowed only in the valley. The Slope-side rental and the Slope-side shop SHALL be allowed anywhere on the playable map, valley and mountain alike.

#### Scenario: Allowed regions
- **WHEN** the allowed regions of the catalogue are read
- **THEN** the Ski rental and the Sports shop allow the valley only, and the two slope-side designs allow the whole map

### Requirement: Service rates and shop capacities

Each rental design SHALL serve a fixed number of visitors per game hour: Ski rental 90, Slope-side rental 45. Each shop design SHALL hold a fixed number of shoppers at once: Sports shop 20, Slope-side shop 8. The values are provisional and kept in one tuning place.

#### Scenario: Rates
- **WHEN** the service rates and capacities are read
- **THEN** the Ski rental serves 90 and the Slope-side rental 45 visitors per game hour, and the Sports shop holds 20 and the Slope-side shop 8 shoppers

### Requirement: Retail designs are priced

The price list SHALL give every retail design a build cost and a running cost per game hour in whole Taler, both above zero, with the village design of each kind costing more than its slope-side design.

#### Scenario: Every design priced
- **WHEN** every retail design is looked up in the price list
- **THEN** each has a build cost and a running cost per game hour above zero

#### Scenario: Village costs more
- **WHEN** the Ski rental and the Slope-side rental are compared
- **THEN** the Ski rental has the higher build cost and the higher running cost

#### Scenario: Provisional prices
- **WHEN** the retail prices are read
- **THEN** the Ski rental costs Tl 250,000 and Tl 20 per hour, the Slope-side rental Tl 150,000 and Tl 14, the Sports shop Tl 180,000 and Tl 15, and the Slope-side shop Tl 90,000 and Tl 10

### Requirement: Retail running costs

A built retail building SHALL cost its running cost from the price list for every game hour it stands, booked once per game hour together with the other running costs.

#### Scenario: Running cost booked
- **WHEN** a Sports shop stands for one full game hour
- **THEN** its hourly running cost is taken from the balance in that hour's booking
