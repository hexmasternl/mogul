## ADDED Requirements

### Requirement: Heli-skiing raises Terrain for experts

While at least one helipad has an open drop zone (closed and "Closed: no way back" drop zones do not count), the Terrain factor SHALL be raised by +10 for every expert segment and for the freerider profile, and by another +5 for the Premium and Luxury expert segments, each capped at 100. Weather grounding MUST NOT remove the bonus.

#### Scenario: Drop zone opened
- **GIVEN** an expert luxury segment with Terrain 60 and a helipad without drop zones
- **WHEN** the player confirms an open drop zone
- **THEN** that segment's Terrain is 75, the expert standard segment's Terrain rises by 10, and the intermediate segments' Terrain is unchanged

#### Scenario: Grounded but still valued
- **GIVEN** an open drop zone grounded by strong wind
- **WHEN** the resort value is computed
- **THEN** the heli-skiing bonus is still applied
