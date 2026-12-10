## MODIFIED Requirements

### Requirement: Track checks

Measured over 10 m along the track, a line SHALL fail with "Too steep: 34°, max 30° for a tow lift." (with the actual angle) where the track is steeper than 30°, and with "The track goes downhill here." where it drops more than 5°. These checks MUST read the ground as it will be after any planned station levelling (`lift-station-levelling`). A station footprint steeper than 12° or varying more than 1.5 m in height MUST get a station levelling; when that levelling is refused, the line MUST fail with "Ground too steep to level for the base station." or "Ground too steep to level for the top station.", or with the levelling's conflict reason.

#### Scenario: Too steep
- **WHEN** the track crosses a 34° step
- **THEN** the line is invalid with "Too steep: 34°, max 30° for a tow lift." and the step is marked

#### Scenario: Station on a bank
- **WHEN** the top station's footprint lies on 18° ground with nothing in the way
- **THEN** the top station gets a levelling, and the line is not made invalid by its station ground

#### Scenario: Station on a cliff
- **WHEN** levelling the top station's footprint would raise or lower the ground by more than 8 m
- **THEN** the line is invalid with "Ground too steep to level for the top station."

### Requirement: Base station on its own

Before a top station is placed, the base station SHALL be checked on its own for "On the map", "Station ground" (including its levelling and the levelling's limits and conflicts), "Obstacles" and "Other lifts" in every direction it could face, so the player knows the spot is usable before moving up the hill.

#### Scenario: Base on a steep bank
- **WHEN** the player places a base station on 20° ground with nothing in the way
- **THEN** it is shown as valid with its levelling before any top station is placed

#### Scenario: Base too steep to level
- **WHEN** the player places a base station where levelling would need more than 8 m of cut or fill
- **THEN** it is shown as invalid with "Ground too steep to level for the base station." before any top station is placed
