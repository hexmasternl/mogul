## MODIFIED Requirements

### Requirement: Station and tower ground

A base station footprint (30 × 18 m) steeper than 10° or varying more than 2 m in height SHALL get a station levelling (`lift-station-levelling`); when that levelling is refused, the line MUST fail with "Ground too steep to level for the base station." or with the levelling's conflict reason. The top station stands on a rock plinth and is never levelled: its footprint (24 × 16 m) MUST be no steeper than 45° and vary no more than 25 m, else "Ground too steep for the top station.". A tower's footprint (10 × 10 m) MUST be no steeper than 45°, else "Ground too steep for tower 2.". Every line check MUST read the ground as it will be after the base station's levelling.

#### Scenario: Top station on summit rock
- **WHEN** the top station is placed on 38° rock with 18 m height difference across its footprint
- **THEN** the station ground is accepted and no levelling is planned for it

#### Scenario: Base on a bank
- **WHEN** the base station is placed on 15° ground with nothing in the way
- **THEN** the base station gets a levelling and the line is not made invalid by its station ground

#### Scenario: Base too steep to level
- **WHEN** levelling the base station would raise or lower the ground by more than 8 m
- **THEN** the line is invalid with "Ground too steep to level for the base station."

### Requirement: Base station on its own

Before a top station is placed, the base station SHALL be checked on its own for being on the map, its ground (including its levelling and the levelling's limits and conflicts) and obstacles in its footprint, in every direction it could face, so the player knows the spot is usable before moving up the mountain.

#### Scenario: Base on a steep bank
- **WHEN** the player places a cable car base station on 15° ground with nothing in the way
- **THEN** it is shown as valid with its levelling before any top station is placed

#### Scenario: Base too steep to level
- **WHEN** the player places a cable car base station where levelling would need more than 8 m of cut or fill
- **THEN** it is shown as invalid with "Ground too steep to level for the base station." before any top station is placed
