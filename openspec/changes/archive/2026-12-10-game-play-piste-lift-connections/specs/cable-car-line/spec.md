## ADDED Requirements

### Requirement: Slope clearance at stations and towers

After the obstacle checks, a line SHALL fail with "A slope is in the way." when a station or tower footprint lies within 5 m of a built slope's middle section, and the station or tower MUST be marked. A slope's zones and end sections MUST NOT make the line invalid, and the cable passing over a slope MUST NOT either.

#### Scenario: Tower in the middle of a slope
- **WHEN** a cable car tower would stand on a built slope's middle section
- **THEN** the line is invalid with "A slope is in the way." and the tower is marked

#### Scenario: Base station in an end zone
- **WHEN** a cable car's base station stands inside a built slope's end zone
- **THEN** the slope does not make the line invalid
