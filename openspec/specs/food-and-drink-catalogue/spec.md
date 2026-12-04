# food-and-drink-catalogue Specification

## Purpose

TBD - created by archiving change assets-restaurants-and-bars. Update Purpose after archive.

## Requirements

### Requirement: Eleven food and drink designs

The game SHALL offer exactly 11 food and drink designs in three kinds: 5 restaurants (Schnitzel paradise, Regular restaurant, Alpine hut, Panorama restaurant, Mountain lodge), 3 bars (Village pub, Lounge bar, Après-ski bar) and 3 dancings (Disco, Nightclub, Après-ski dancing). Each design MUST have a unique, stable identifier that does not change between game versions, so saves and later systems can refer to it.

#### Scenario: Full catalogue
- **WHEN** the food and drink catalogue is read
- **THEN** it contains 11 designs: 5 of kind restaurant, 3 of kind bar and 3 of kind dancing

#### Scenario: Stable identifiers
- **WHEN** the identifiers of the 11 designs are listed
- **THEN** they are all different, and each is the same as in the previous game version

### Requirement: Placement class per design

Each design SHALL have exactly one placement class, valley or mountain. The Alpine hut, the Panorama restaurant, the Mountain lodge and the Après-ski dancing MUST be mountain designs; the other 7 designs MUST be valley designs.

#### Scenario: Mountain designs
- **WHEN** the designs with the mountain placement class are listed
- **THEN** they are exactly the Alpine hut, the Panorama restaurant, the Mountain lodge and the Après-ski dancing

#### Scenario: Bars are valley only
- **WHEN** the placement class of each bar is read
- **THEN** all 3 bars are valley designs

### Requirement: Footprint with terrace

Each design SHALL have a fixed rectangular building footprint, and MAY have an outside terrace that extends the footprint at the front of the building. Every mountain design MUST have a terrace. The full footprint, building and terrace together, is what placement checks. Footprints exclude roof overhangs.

#### Scenario: Mountain designs have a terrace
- **WHEN** the footprints of the 4 mountain designs are read
- **THEN** each has a terrace in front of the building, and its full footprint is deeper than its building footprint

#### Scenario: Full footprint
- **WHEN** a design's full footprint is read
- **THEN** it covers the building footprint and the terrace, with the terrace at the front

### Requirement: Seat counts

Each design SHALL record how many guests it holds indoors and on its terrace. A design without a terrace MUST have 0 terrace places, and every mountain design MUST have more than 0 terrace places. The values are provisional and carry no prices or behaviour.

#### Scenario: Terrace places follow the terrace
- **WHEN** the seat counts of all 11 designs are read
- **THEN** every design without a terrace has 0 terrace places and every mountain design has at least 1

### Requirement: Fixed design

A placed venue's design, footprint and seat counts SHALL NOT change after it is built. There MUST be no way to add or remove a terrace on a design.

#### Scenario: No terrace toggle
- **WHEN** a player inspects a built Village pub
- **THEN** no action is offered that adds a terrace or changes its size
