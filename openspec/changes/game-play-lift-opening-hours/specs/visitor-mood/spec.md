## ADDED Requirements

### Requirement: Lift hours and mood

The wait that changes mood on boarding SHALL be counted from when the visitor joined the queue or from the lifts' opening time, whichever is later. A lift stopping or standing still because of the lift hours (`lift-opening-hours`) MUST NOT count as the lift stopping through a breakdown or closure.

#### Scenario: Waiting for the lift to open
- **GIVEN** a visitor whose accepted wait is 10 minutes
- **WHEN** they join a closed lift's queue at 08:05 and board at 08:31
- **THEN** their wait counts as 1 minute and their mood rises

#### Scenario: Lift stops after closing
- **GIVEN** a visitor walking back from a lift's top station at 17:50
- **WHEN** that lift stops because its queue and line are empty after closing
- **THEN** no visitor's mood changes and no "lift stopped" thought is written
