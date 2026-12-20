# lift-closures Specification

## Purpose

Lets the player close a single lift by hand and open it again: the queue is cleared, riders finish their ride, the lift stops and stays closed until the player reopens it.

## Requirements

### Requirement: The player closes and opens a lift

Every built lift SHALL be open or closed by the player; a new lift MUST be open. Closing and opening MUST take effect at once, also while the game is paused. A lift under works MUST NOT be closable by the player. Closing a broken-down, closed-for-safety or uncertified lift MUST be allowed.

#### Scenario: New lift
- **WHEN** the player builds a T-bar
- **THEN** it is not closed by the player

#### Scenario: Close while paused
- **GIVEN** the game is paused
- **WHEN** the player closes a chairlift
- **THEN** the chairlift is closed by the player before the game is resumed

#### Scenario: Under works
- **WHEN** a lift is under upgrade works
- **THEN** the player cannot close it

### Requirement: Closing clears the queue

When a lift is closed by the player, its queue SHALL close at once: no visitor MAY join it, and every visitor in it MUST leave the queue and choose again where they stand. For a gondola this MUST apply to the queue of every leg.

#### Scenario: Queue leaves
- **GIVEN** a running T-bar with 30 visitors in its queue
- **WHEN** the player closes it
- **THEN** its queue is empty at once and the 30 visitors each choose another lift, slope, building or going home

### Requirement: A closing lift winds down

A lift closed by the player SHALL let nobody board. Visitors already on it MUST ride on and get off at the end station, and once nobody is on it the lift MUST stop with its type's normal smooth stop. A lift with nobody on it MUST stop at once. A gondola MUST stop only when no visitor is on any leg in either direction.

#### Scenario: Riders finish their ride
- **GIVEN** a running T-bar with 30 visitors in its queue and 10 on the line
- **WHEN** the player closes it
- **THEN** the 30 leave the queue, nobody boards, the 10 get off at the top, and then the T-bar stops with its normal smooth stop

#### Scenario: Empty lift
- **WHEN** the player closes a running chairlift with nobody in its queue or on its line
- **THEN** it stops at once with its normal smooth stop

### Requirement: A closed lift stays closed

A lift closed by the player SHALL stay stopped until the player opens it. The morning opening, a late restart, the end of a repair, a service or an inspection, and the end of the game day MUST NOT start it or clear the closure.

#### Scenario: Next morning
- **GIVEN** the player closed a T-bar at 15:00
- **WHEN** the clock reaches 08:30 the next morning
- **THEN** the T-bar stays stopped and closed

#### Scenario: Repaired while closed
- **GIVEN** a broken-down chairlift that the player closed
- **WHEN** its repair finishes at 11:00
- **THEN** it stays stopped and closed

### Requirement: Opening a lift

Opening a lift closed by the player SHALL clear the closure and reopen its queue. Inside the lift hours the lift MUST start with its normal smooth start and board; a lift that is still winding down MUST keep running and resume boarding without stopping. Outside the lift hours the lift MUST follow `lift-opening-hours` as any other lift.

#### Scenario: Reopen during the day
- **GIVEN** a T-bar the player closed, standing still at 11:00
- **WHEN** the player opens it
- **THEN** it starts with its normal smooth start and visitors can join its queue and board

#### Scenario: Reopen while winding down
- **GIVEN** a chairlift the player closed at 11:00 with 12 riders still on it
- **WHEN** the player opens it at 11:02
- **THEN** it does not stop, its queue opens and boarding resumes

#### Scenario: Reopen at night
- **WHEN** the player opens a closed lift at 21:00
- **THEN** it stays stopped until 08:30 the next morning and then opens

### Requirement: Visitors avoid closed lifts

Visitors SHALL leave a lift closed by the player out of every route they plan and MUST NOT walk to its queue, join it or board it. Opening the lift MUST make it usable again from the next decision visitors make.

#### Scenario: Another lift
- **GIVEN** two lifts out of the village, one of them closed by the player
- **WHEN** a visitor in the village chooses a lift
- **THEN** the visitor chooses the open lift

### Requirement: No cost or wear while closed

A lift closed by the player and standing still SHALL cost no running cost and MUST lose no condition. Mechanics MUST still be able to service or repair it, and its inspections MUST still be due and carried out as for any lift.

#### Scenario: A closed hour
- **WHEN** a lift closed by the player stands still for a whole game hour
- **THEN** it costs nothing for that hour and its condition does not change

### Requirement: Closures are saved

Saving SHALL store which lifts are closed by the player. Loading MUST restore them: a closed lift with visitors on it keeps winding down, and one without visitors loads stopped. A save without this data MUST load with no lift closed by the player.

#### Scenario: Round trip
- **GIVEN** the player closed a T-bar and it has stopped
- **WHEN** the game is saved and loaded
- **THEN** the T-bar is closed and standing still

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** no lift is closed by the player
