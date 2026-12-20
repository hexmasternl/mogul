## ADDED Requirements

### Requirement: Parked cars use the detailed car models

Cars parked in a lot SHALL be drawn with their detailed car models, at the level of detail for their distance, square inside their bays and with their lights off at every hour. No parked car MUST overlap a neighbouring bay.

#### Scenario: Parked cars fit their bays
- **GIVEN** a lot with a parked Van next to a parked Hatchback
- **WHEN** the lot is viewed from above
- **THEN** both cars stand inside their 2.5 m wide bays without overlapping each other

#### Scenario: Dark at night
- **WHEN** a full lot is viewed at 21:00
- **THEN** none of its parked cars shows lit lights
