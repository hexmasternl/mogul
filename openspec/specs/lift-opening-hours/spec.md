# lift-opening-hours Specification

## Purpose

The lifts' shared opening hours: when a lift's cable runs or stands still during the game day, early queueing before opening, closing the queues at closing time, running until every rider is off, and restarting late for visitors still waiting.

## Requirements

### Requirement: One set of lift hours

The game SHALL have one set of lift hours for all lifts: early queueing at 08:00, opening at 08:30 and closing at 17:30. The values MUST be tunable in one place, and lift operation, lift works, the visitor day, pass sales, ski rentals and the lift statistics MUST all use them. Lifts are open from opening up to closing.

#### Scenario: Shared values
- **WHEN** the closing time is tuned to 17:00
- **THEN** lift queues close, visitors head home, pass sales and rentals stop, and the lift statistics stop counting operating minutes at 17:00

#### Scenario: Default hours
- **WHEN** a new game starts
- **THEN** the lifts open at 08:30 and close at 17:30, and visitors may queue from 08:00

### Requirement: Lifts run only when open or emptying

A lift's cable SHALL run only while the lifts are open, or while the lift is emptying after closing or on a late restart. Outside those times an idle lift MUST stand still, using its type's normal smooth stop and start.

#### Scenario: Night
- **GIVEN** a T-bar that stopped after closing with nobody on it
- **WHEN** the clock is at 07:59 or at 08:15 the next morning
- **THEN** its cable stands still and it costs no running cost and loses no condition

#### Scenario: Built in the evening
- **WHEN** the player confirms a new chairlift at 19:00
- **THEN** it stays stopped until 08:30 the next morning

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

### Requirement: Early queueing

From the early-queueing time until opening, visitors going out SHALL be able to walk to a closed lift and join its queue. They MUST stand in line in arrival order and board front first when the lift opens. Before the early-queueing time no visitor goes out to a lift.

#### Scenario: Waiting for the first chair
- **GIVEN** a closed T-bar at 08:05
- **WHEN** three visitors join its queue at 08:05, 08:10 and 08:20
- **THEN** they stand in line in that order, and from 08:30 they board in that order

### Requirement: Queues close at closing time

At closing time every lift's queue SHALL close: no visitor MAY join it from then on. Visitors already in the queue MUST stay in it and ride.

#### Scenario: Last in line
- **GIVEN** a running lift with 40 visitors in its queue at 17:29
- **WHEN** a visitor reaches its queue at 17:31
- **THEN** the visitor does not join it, and the 40 queued visitors all ride

### Requirement: Run until empty after closing

After closing a lift SHALL keep running and boarding the visitors already in its queue, and MUST stop with its normal smooth stop only once its queue is empty and no visitor is on its line. No visitor MAY be left in a queue or on a stopped line because of the lift hours.

#### Scenario: Emptying
- **GIVEN** a T-bar at 17:30 with 30 visitors in its queue and 12 on the line
- **WHEN** the queue has boarded and every rider has got off at the top
- **THEN** the T-bar stops, and no visitor is in its queue or on its line

#### Scenario: Already empty
- **WHEN** the clock reaches 17:30 at a lift with nobody in its queue or on its line
- **THEN** the lift stops at once with its normal smooth stop

### Requirement: Late restart

A lift that becomes able to run again after closing (repaired, serviced, inspected or out of works) SHALL restart if visitors are in its queue or on its line, run until empty, and then stop. Without such visitors it MUST stay stopped until the next opening.

#### Scenario: Repaired with riders waiting
- **GIVEN** a T-bar that broke down at 17:10 with 8 visitors in its queue and 5 on the line
- **WHEN** its repair finishes at 18:00
- **THEN** it restarts, carries the 13 visitors, and stops when it is empty

#### Scenario: Repaired with nobody waiting
- **WHEN** a lift with nobody in its queue or on its line is repaired at 18:00
- **THEN** it stays stopped until 08:30 the next morning

### Requirement: Emptying lifts are saved

Saving SHALL store which lifts are emptying after closing or on a late restart. Loading MUST continue emptying them. A save without this data MUST load with no lift emptying, and the hours rules then decide whether each lift runs.

#### Scenario: Round trip while emptying
- **GIVEN** a lift emptying at 17:40 with 10 visitors in its queue
- **WHEN** the game is saved and loaded
- **THEN** the lift runs, boards the 10 visitors and stops when it is empty
