# Spec Delta

## ADDED Requirements

### Requirement: Two leisure designs

The game SHALL offer exactly two leisure designs: Spa & wellness and Ice rink. Each design MUST have a unique, stable identifier that does not change between game versions: `leisure.spa` and `leisure.ice-rink`.

#### Scenario: Full catalogue
- **WHEN** the leisure catalogue is read
- **THEN** it contains Spa & wellness and Ice rink, in that order, with the ids `leisure.spa` and `leisure.ice-rink`

### Requirement: Footprint, capacity and opening hours

Each design SHALL have a fixed rectangular footprint, a capacity (the most guests inside at the same time), daily opening and closing times, and a default entry fee in whole Taler. The first values are: Spa & wellness 24 × 18 m, 50 guests, open 14:00–21:00, Tl 25; Ice rink 36 × 22 m (30 × 15 m of ice and a warming hut), 60 skaters, open 10:00–21:00, Tl 8. The values are tunable data, but every design MUST have a capacity and a default fee above zero and a closing time after its opening time.

#### Scenario: Spa values
- **WHEN** the Spa & wellness design is read
- **THEN** it is 24 × 18 m, holds 50 guests, opens at 14:00, closes at 21:00 and has a default entry fee of Tl 25

#### Scenario: Ice rink values
- **WHEN** the Ice rink design is read
- **THEN** it is 36 × 22 m, holds 60 skaters, opens at 10:00, closes at 21:00 and has a default entry fee of Tl 8

### Requirement: Entry value

Each design SHALL have an entry value in whole Taler: what an average visitor thinks one visit is worth. Its first value equals the default entry fee (spa Tl 25, ice rink Tl 8).

#### Scenario: Default fee is fair
- **WHEN** a design's default entry fee is compared with its entry value
- **THEN** they are equal

### Requirement: Valley buildings

Both leisure designs SHALL be valley designs.

#### Scenario: Placement class
- **WHEN** the placement class of each leisure design is read
- **THEN** both are valley designs

### Requirement: Fixed design

A built leisure building's design, footprint, capacity and opening hours SHALL NOT change after it is built.

#### Scenario: No resize
- **WHEN** the player inspects a built Ice rink
- **THEN** no action is offered that changes its size, capacity or opening hours
