# Spec Delta

## MODIFIED Requirements

### Requirement: Wear while running

A lift's condition SHALL drop for every game hour its cable runs, at its type's wear rate multiplied by the research lift wear multiplier: Button lift 0.4%, T-bar 0.5%, fixed-grip chairlift 0.8% and detachable chairlift 1.2% per running hour, times the multiplier (1.0 until a research effect changes it). A stopped lift MUST NOT lose condition. Condition MUST NOT go below 0%.

#### Scenario: A day of running
- **WHEN** a Button lift at 100% runs for 10 game hours with no wear research invented
- **THEN** its condition is 96%

#### Scenario: Stopped lift
- **WHEN** a broken-down lift stands still for 5 game hours
- **THEN** its condition does not change

#### Scenario: Wear with lift maintenance research
- **GIVEN** `research.operations.lift-maintenance` is invented
- **WHEN** a detachable chairlift at 100% runs for 10 game hours
- **THEN** its condition is 89.2%
