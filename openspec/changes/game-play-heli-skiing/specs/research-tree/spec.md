## ADDED Requirements

### Requirement: Heli-skiing node

The research tree SHALL hold the node `research.infrastructure.heli-skiing` in the Infrastructure branch. It unlocks the Helipad, needs `research.hospitality.luxury-hotels`, and is not planned. Its cost is tunable and MUST be higher than the cost of `research.hospitality.luxury-hotels`.

#### Scenario: Locked until luxury hotels
- **GIVEN** a game where `research.hospitality.luxury-hotels` is not invented
- **WHEN** the state of `research.infrastructure.heli-skiing` is read
- **THEN** it is Locked

#### Scenario: Invention unlocks the helipad
- **WHEN** `research.infrastructure.heli-skiing` is invented
- **THEN** the Helipad can be placed from the Services picker
