# lift-queues Specification

## Purpose

How the queue at each lift's base station is shown and measured: where queued visitors stand, the estimated wait, the daily wait statistics, the wait badge and the long-queue notification, so the player can see when a lift is too small.

## Requirements

### Requirement: Queued visitors stand in line

Each queued visitor SHALL stand on their own place in lanes in front of the base station's loading point, in queue order, front first, and MUST move up when a rider boards. No two queued visitors of the same lift MAY share a place.

#### Scenario: Queue of ten
- **GIVEN** a tow lift with ten visitors in its queue
- **WHEN** the queue is drawn
- **THEN** ten visitors stand on ten distinct places in lanes in front of the loading point, the first in the queue nearest to it

#### Scenario: Moving up
- **GIVEN** a queue of ten visitors
- **WHEN** the first visitor boards
- **THEN** each remaining visitor moves to the place one step nearer the loading point

### Requirement: Queue area size

Each lift type SHALL have a queue area with a fixed number of places: tow lifts 40, fixed-grip chairlifts 60, detachable chairlifts 80. Visitors beyond that number MUST line up one behind the other behind the queue entrance, away from the loading point.

#### Scenario: Full queue area
- **GIVEN** a tow lift with 50 visitors in its queue
- **WHEN** the queue is drawn
- **THEN** 40 visitors stand in the queue area and 10 stand in a line behind its entrance

### Requirement: Wait estimate

The game SHALL estimate each lift's wait as the number of people in its queue divided by its capacity at the current line speed, in whole minutes rounded up. A lift that is not carrying visitors because of a fault or works (broken down, closed for safety, being serviced, awaiting inspection, without a certificate or under works) MUST report its wait as Stopped instead of a number, and one stopped only by the lift hours as Closed (see *Closed wait*).

#### Scenario: Busy tow lift
- **GIVEN** a running tow lift with a capacity of 600 people per hour and 120 people in its queue
- **WHEN** the wait is estimated
- **THEN** the wait is 12 min

#### Scenario: Empty queue
- **WHEN** a running lift has nobody in its queue
- **THEN** its wait is 0 min

#### Scenario: Broken lift
- **GIVEN** a lift with 30 people in its queue
- **WHEN** it breaks down
- **THEN** its wait is reported as Stopped

#### Scenario: Before opening
- **GIVEN** a working lift with 15 people in its queue at 08:10
- **WHEN** the wait is estimated
- **THEN** its wait is reported as Closed

#### Scenario: Emptying after closing
- **GIVEN** a tow lift with a capacity of 600 people per hour and 60 people in its queue at 17:35
- **WHEN** the wait is estimated
- **THEN** the wait is 6 min

### Requirement: Peak wait today

The game SHALL keep each lift's highest wait estimate of the current day. It MUST reset to 0 when the lifts open in the morning.

#### Scenario: Peak kept after the queue shrinks
- **GIVEN** a lift whose wait reached 18 min at 11:00 and is 4 min at 14:00
- **WHEN** its peak wait today is read at 14:00
- **THEN** it is 18 min

#### Scenario: New day
- **WHEN** the lifts open the next morning
- **THEN** the peak wait today of every lift is 0 min

### Requirement: Average wait of the day

The game SHALL record, for every boarding, how long that rider stood in the queue in game minutes, counted from when they joined or from opening time, whichever is later, and keep the average over all boardings of all lifts for the current day and for the previous complete day. A day without boardings MUST have an average of 0 min.

#### Scenario: Two riders
- **GIVEN** one rider who waited 4 min and one who waited 16 min, and no other boardings that day
- **WHEN** the day's average wait is read
- **THEN** it is 10 min

#### Scenario: Queued before opening
- **WHEN** a visitor who joined a queue at 08:10 boards at 08:34
- **THEN** their wait is recorded as 4 min

### Requirement: Wait badge

Every lift whose wait is 5 min or more SHALL show a badge above its base station with the wait in minutes and a band icon: 5–9 min, 10–19 min, 20 min or more. The band MUST be shown by icon and text, not colour alone. Lifts below 5 min, and lifts whose wait is Stopped or Closed, MUST NOT show a badge.

#### Scenario: Badge appears
- **WHEN** a lift's wait rises from 4 min to 12 min
- **THEN** a badge reading "12 min" with the 10–19 min band icon appears above its base station

#### Scenario: Badge disappears
- **WHEN** the wait of a lift with a badge falls to 3 min
- **THEN** its badge is hidden

#### Scenario: Closed lift
- **WHEN** a lift has 60 people in its queue at 08:20 before opening
- **THEN** it shows no badge

### Requirement: Badge opens the lift

Tapping or clicking a wait badge SHALL select its lift and open the lift's details panel. Each badge MUST be at least 44×44 reference pixels and MUST NOT require hover or right-click.

#### Scenario: Tap on a badge
- **WHEN** the player taps the badge above the Dorfbahn
- **THEN** the Dorfbahn is selected and its details panel opens

### Requirement: Long-queue notification

When a lift's wait has been 20 min or more for one continuous game hour, the player SHALL get one Warning notification "Queue at <lift name>: <wait> min" that carries the base station's location. The lift MUST NOT raise it again until its wait has fallen below 10 min.

#### Scenario: One warning per busy spell
- **GIVEN** a lift whose wait is 24 min from 10:00 to 12:30
- **WHEN** the game time passes 11:00
- **THEN** exactly one Warning "Queue at <lift name>: 24 min" with Show me is raised, and no other is raised for that lift until 12:30

#### Scenario: Re-armed
- **GIVEN** a lift that has raised the warning
- **WHEN** its wait falls to 8 min and later stays at 22 min for a game hour
- **THEN** a second warning is raised

### Requirement: Queue statistics are saved

Saving SHALL store each lift's peak wait today, the current and previous day's wait totals, the long-queue timers and which lifts have raised the warning. Loading MUST restore them. A save without these values MUST load with all of them empty.

#### Scenario: Round trip
- **GIVEN** a lift with a peak wait today of 18 min and a raised long-queue warning
- **WHEN** the game is saved and loaded
- **THEN** the peak wait today is 18 min and the warning is not raised again until the wait has fallen below 10 min

### Requirement: Deterministic waits

The same game state and commands SHALL give the same queues, waits, statistics and notifications at every game speed.

#### Scenario: Two speeds
- **WHEN** the same busy day is run once at normal speed and once at the fastest speed
- **THEN** both runs end with the same peak waits and the same average wait

### Requirement: Closed wait

A lift that is able to run but stopped by the lift hours (`lift-opening-hours`), before opening or after closing once it has emptied, SHALL report its wait as Closed. A lift closed by the player (`lift-closures`), while winding down and once stopped, MUST also report its wait as Closed. A lift emptying after closing MUST report its wait as a number. A Closed wait MUST NOT count towards the peak wait or the long-queue notification.

#### Scenario: Full queue before opening
- **GIVEN** a working lift with 200 people in its queue from 08:00
- **WHEN** the clock reaches 08:29
- **THEN** its wait reads Closed, its peak wait today is 0 min and no long-queue warning is raised

#### Scenario: Closed by the player
- **WHEN** the player closes a running lift with 8 riders on its line
- **THEN** its wait reads Closed at once and stays Closed after it has stopped

### Requirement: Wait badge keeps its width

A wait badge's text SHALL reserve the width of its `00 min` template, measured with the widest digit of its font, so the badge's width MUST NOT change while the wait changes between 5 and 99 min. A wait wider than the template grows the badge once, and the badge keeps that width while it exists.

#### Scenario: Wait gains a digit
- **WHEN** a lift's wait goes from 9 min to 12 min
- **THEN** its badge reads "12 min" and its width stays the same
