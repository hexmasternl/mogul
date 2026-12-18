# service-building-catalogue Specification

## Purpose

Defines the service buildings the player can build: the maintenance garage, the rescue station and the medical centre, with their stable identifiers, names, footprints, where each may stand, and the vehicles each comes with.

## Requirements

### Requirement: Three service buildings

The game SHALL offer exactly 3 service buildings: Maintenance garage, Rescue station and Medical centre, in that order. Each MUST have a unique, stable identifier that does not change between game versions, so saves and later systems can refer to it.

#### Scenario: Full catalogue
- **WHEN** the service building catalogue is read
- **THEN** it contains Maintenance garage, Rescue station and Medical centre, in that order, and nothing else

#### Scenario: Stable identifiers
- **WHEN** the identifiers of the 3 buildings are listed
- **THEN** they are `service.maintenance-garage`, `service.rescue-station` and `service.medical-centre`

### Requirement: Footprints

Each service building SHALL have a fixed rectangular footprint that includes its forecourt: Maintenance garage 16 × 26 m, Rescue station 12 × 16 m, Medical centre 20 × 16 m (width × depth). The footprint is what the placement check and the overlap rule use.

#### Scenario: Footprint per building
- **WHEN** the footprints of the catalogue are read
- **THEN** the Maintenance garage is 16 × 26 m, the Rescue station 12 × 16 m and the Medical centre 20 × 16 m

### Requirement: Where each building may stand

The Medical centre SHALL be allowed only in the valley. The Maintenance garage and the Rescue station SHALL be allowed anywhere on the playable map, valley and mountain alike.

#### Scenario: Allowed regions
- **WHEN** the allowed regions of the catalogue are read
- **THEN** the Medical centre allows the valley only, and the other two allow the whole map

### Requirement: Included vehicles

Each service building SHALL come with a fixed set of vehicles: the Maintenance garage with 2 piste groomers, the Rescue station with 1 snowmobile and 1 snowmobile with rescue sled, the Medical centre with none. Each included vehicle MUST have a fixed parking spot on the building's forecourt, given in the building's own frame.

#### Scenario: Vehicles per building
- **WHEN** the included vehicles of the catalogue are read
- **THEN** the Maintenance garage has 2 piste groomers, the Rescue station 1 snowmobile and 1 snowmobile with rescue sled, and the Medical centre none

#### Scenario: Parking spots inside the footprint
- **WHEN** the parking spots of every included vehicle are checked against its building's footprint
- **THEN** every vehicle, at its full length and width, lies inside the footprint and no two vehicles of one building overlap

### Requirement: Vehicle kinds

The game SHALL know exactly 4 service vehicle kinds: piste groomer, winch groomer, snowmobile and snowmobile with rescue sled, each with a stable identifier and a player-facing name: "Piste groomer", "Winch groomer", "Snowmobile" and "Snowmobile with rescue sled". A Maintenance garage MUST still come with 2 piste groomers; a winch groomer only exists by converting one of them.

#### Scenario: Vehicle names
- **WHEN** the vehicle kinds are listed
- **THEN** they are "Piste groomer", "Winch groomer", "Snowmobile" and "Snowmobile with rescue sled", each with a different stable identifier

#### Scenario: New garage
- **WHEN** a Maintenance garage is built
- **THEN** it has 2 piste groomers and no winch groomer
