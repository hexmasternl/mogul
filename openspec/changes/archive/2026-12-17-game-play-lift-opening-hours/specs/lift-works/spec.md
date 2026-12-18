## MODIFIED Requirements

### Requirement: Starting works

When an upgrade or a replacement is confirmed, the lift SHALL start works: its queue MUST close at once and the visitors in it leave the queue and choose again. A running lift, also one emptying after closing, MUST keep running until no riders are on it, then stop with its normal smooth stop. The work time MUST start counting when the lift has stopped. A lift MUST have at most one works job at a time.

#### Scenario: Riders finish their ride
- **GIVEN** a running T-bar with 12 riders on the line and 30 visitors in its queue
- **WHEN** an upgrade is confirmed
- **THEN** the queue empties at once, the 12 riders reach the top, and then the lift stops

#### Scenario: Stopped lift
- **WHEN** an upgrade is confirmed for a lift that has stopped outside the lift hours
- **THEN** the work time starts counting at once

### Requirement: Reopening

When the work time has passed, the works SHALL finish: the upgrade takes effect or the replacement is built, and the lift's status becomes as it would be without works. Inside the lift hours (`lift-opening-hours`, 08:30 to 17:30) the lift MUST start running and its queue reopen; outside them it follows the late-restart rule and otherwise opens at the next opening time. An Info notification "<lift> has reopened" MUST be raised.

#### Scenario: Reopens on its own
- **WHEN** a 1-day upgrade finishes at 11:00
- **THEN** the lift starts running with the upgrade, its queue reopens and the notification is raised

#### Scenario: Finishes in the late afternoon
- **WHEN** a 1-day upgrade finishes at 17:00
- **THEN** the lift starts running and its queue reopens, and the queue closes at 17:30 as on any other lift

#### Scenario: Finishes at night
- **WHEN** works finish at 22:00
- **THEN** the lift stays stopped until 08:30 the next morning and then runs
