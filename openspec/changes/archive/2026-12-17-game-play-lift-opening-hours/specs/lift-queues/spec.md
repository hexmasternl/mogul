## ADDED Requirements

### Requirement: Closed wait

A lift that is able to run but stopped by the lift hours (`lift-opening-hours`), before opening or after closing once it has emptied, SHALL report its wait as Closed. A lift emptying after closing MUST report its wait as a number. A Closed wait MUST NOT count towards the peak wait or the long-queue notification.

#### Scenario: Full queue before opening
- **GIVEN** a working lift with 200 people in its queue from 08:00
- **WHEN** the clock reaches 08:29
- **THEN** its wait reads Closed, its peak wait today is 0 min and no long-queue warning is raised

## MODIFIED Requirements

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
