## ADDED Requirements

### Requirement: Slope clearance

After the obstacle checks, a line SHALL fail with "A slope is in the way." when a station footprint or the line corridor comes within 10 m of a built slope's middle section, and the place MUST be marked. A slope's zones and end sections MUST NOT make the line invalid.

#### Scenario: Across the middle of a slope
- **WHEN** the new line's corridor crosses a built slope 200 m below the slope's official start point on a 600 m run
- **THEN** the line is invalid with "A slope is in the way." and the crossing is marked

#### Scenario: Top station in a start zone
- **WHEN** the new line's top station stands inside a built slope's start zone and its corridor crosses only that zone and the slope's first 50 m
- **THEN** the slope does not make the line invalid
