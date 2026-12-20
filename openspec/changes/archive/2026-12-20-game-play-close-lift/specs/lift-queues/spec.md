# Spec Delta

## MODIFIED Requirements

### Requirement: Closed wait

A lift that is able to run but stopped by the lift hours (`lift-opening-hours`), before opening or after closing once it has emptied, SHALL report its wait as Closed. A lift closed by the player (`lift-closures`), while winding down and once stopped, MUST also report its wait as Closed. A lift emptying after closing MUST report its wait as a number. A Closed wait MUST NOT count towards the peak wait or the long-queue notification.

#### Scenario: Full queue before opening
- **GIVEN** a working lift with 200 people in its queue from 08:00
- **WHEN** the clock reaches 08:29
- **THEN** its wait reads Closed, its peak wait today is 0 min and no long-queue warning is raised

#### Scenario: Closed by the player
- **WHEN** the player closes a running lift with 8 riders on its line
- **THEN** its wait reads Closed at once and stays Closed after it has stopped
