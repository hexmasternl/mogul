# Spec Delta

## MODIFIED Requirements

### Requirement: Lifts open at opening time

At opening time every lift that is able to run SHALL start with its normal smooth start and begin boarding its queue, front first. A lift is able to run when it is not broken down, closed for safety, being serviced, awaiting an inspection, without a valid certificate, under works, or closed by the player (`lift-closures`).

#### Scenario: Morning opening
- **GIVEN** two working lifts and one broken-down lift at 08:29
- **WHEN** the clock reaches 08:30
- **THEN** the two working lifts start and board, and the broken-down lift stays stopped

#### Scenario: Closed by the player
- **GIVEN** a working lift the player closed the day before
- **WHEN** the clock reaches 08:30
- **THEN** it stays stopped
