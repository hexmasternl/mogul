## RENAMED Requirements

- FROM: `### Requirement: Heading home at 16:00`
- TO: `### Requirement: Heading home at closing time`

## MODIFIED Requirements

### Requirement: Going out in the morning

On each day of their stay, stay guests SHALL leave their accommodation to ski or board at a start time spread between the early-queueing time (08:00) and 11:00. Day visitors MUST go out directly after they arrive. A visitor who reaches a lift before opening MUST join its queue and wait for it to open (`lift-opening-hours`).

#### Scenario: Morning start
- **GIVEN** a resort with a lift and slope loop and 20 stay guests
- **WHEN** the morning passes
- **THEN** guests leave the hotel at different times between 08:00 and 11:00, not all at once

#### Scenario: Early guest
- **WHEN** a stay guest leaves their hotel at 08:00 and reaches a lift at 08:12
- **THEN** they join its queue and board when it opens at 08:30

### Requirement: Heading home at closing time

From the lifts' closing time (17:30), visitors SHALL stop joining lift queues. Visitors already in a queue or on a lift MUST finish their ride. Every skiing visitor then skis down to the end zone nearest their accommodation or parking lot that they can reach, takes off their skis or board, and walks back.

#### Scenario: Last run
- **GIVEN** a visitor at the top of a lift at 17:28
- **WHEN** the clock passes 17:30
- **THEN** the visitor skis down without taking another lift and walks back to their accommodation from the end zone

#### Scenario: In the queue at closing
- **GIVEN** a visitor in a lift queue at 17:30
- **WHEN** their turn comes
- **THEN** they still ride the lift and then ski down towards home

#### Scenario: In the queue at four
- **GIVEN** a visitor in a lift queue at 16:00
- **WHEN** they have ridden the lift and finished their run at 16:20
- **THEN** they join a lift queue again instead of heading home
