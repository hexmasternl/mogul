## ADDED Requirements

### Requirement: Helipad facts

Selecting a helipad SHALL show the common facts plus its state (Ready, In flight, or "Grounded: <reason>"), guests waiting, flights and guests today, refusals today, Heli-skiing income today, the fee row with − / + buttons, its drop zones with their status, and the **Mark drop zone** button. Every control MUST be at least 44×44 reference pixels and reachable by tap alone.

#### Scenario: Grounded helipad
- **GIVEN** a helipad whose only open drop zone is grounded by poor visibility
- **WHEN** the player taps the helipad
- **THEN** the panel shows "Grounded: poor visibility"

#### Scenario: Fee by touch
- **WHEN** the player taps + in the fee row once
- **THEN** the fee rises by Tl 10 and the panel shows the new fee
