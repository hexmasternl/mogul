## MODIFIED Requirements

### Requirement: Hiring a mechanic

The player SHALL hire mechanics into one resort-wide pool, not at a single garage. Hiring MUST be refused while no Maintenance garage is built, and while the pool holds 4 mechanics for every built garage. Each hire MUST add one mechanic whose home garage is the garage with the fewest mechanics based there (lowest garage id on a tie), idle there, with one snowmobile parked on its forecourt.

#### Scenario: No garage yet
- **WHEN** the player tries to hire a mechanic before any Maintenance garage is built
- **THEN** nothing is added and nothing is charged

#### Scenario: Hire
- **WHEN** the player hires a mechanic with one garage built and no mechanics
- **THEN** the pool has 1 mechanic, idle at that garage, and 1 snowmobile is parked on its forecourt

#### Scenario: Spread over garages
- **GIVEN** garage 1 with 2 mechanics and garage 2 with 1 mechanic
- **WHEN** the player hires a mechanic
- **THEN** the new mechanic's home garage is garage 2

#### Scenario: Full garage
- **GIVEN** 2 built garages and 8 mechanics
- **WHEN** the player tries to hire another mechanic
- **THEN** nothing is added and Hire mechanic is shown disabled

### Requirement: Dismissing a mechanic

The player SHALL be able to dismiss any mechanic of the pool. A dismissed mechanic MUST be removed with their snowmobile at once, wherever they are. A job they had claimed MUST become free for other mechanics. A lift they were working on MUST keep its condition and status unchanged. A mechanic driving a groomer at night MUST NOT be dismissable until the groomer is back; the Dismiss button then shows "Driving tonight".

#### Scenario: Dismissed on the way
- **WHEN** a mechanic driving to a broken-down lift is dismissed
- **THEN** the mechanic and snowmobile disappear, and the lift's repair can be claimed by another mechanic

#### Scenario: Driving a groomer
- **WHEN** the player tries to dismiss a mechanic who is driving a groomer tonight
- **THEN** the mechanic stays and Dismiss is shown disabled with "Driving tonight"

## ADDED Requirements

### Requirement: Mechanics drive groomers at night

At 19:00 the mechanics who are idle at their garage or riding back to it SHALL be free to drive groomers; a mechanic with a claimed lift job MUST NOT be. Free mechanics MUST first be matched to groomers at their own garage, winch groomer first, by garage id; the remaining free mechanics, in mechanic id order, MUST then be matched to the remaining groomers by garage id, winch first. Each groomer MUST have at most one driver and each mechanic MUST drive at most one groomer. A mechanic driving at another garage MUST ride there first at 30 km/h. A driver MUST NOT take lift jobs during the night and MUST be idle at their home garage by 08:00. Mechanics who don't drive MUST keep looking for lift work as before.

#### Scenario: More groomers than mechanics
- **GIVEN** 2 garages with 4 groomers and 3 idle mechanics at 19:00
- **WHEN** drivers are assigned
- **THEN** 3 groomers have a driver and 1 stays parked

#### Scenario: Busy mechanic
- **GIVEN** 2 groomers and 2 mechanics, one of them repairing a lift at 19:00
- **WHEN** drivers are assigned
- **THEN** 1 groomer has a driver

#### Scenario: Own garage first
- **GIVEN** garage 1 with 1 idle mechanic and garage 2 with 2 idle mechanics, each garage with 2 groomers
- **WHEN** drivers are assigned
- **THEN** garage 2's groomers are both driven by its own mechanics and garage 1 has one driven groomer

#### Scenario: Back in the morning
- **WHEN** the clock reaches 08:00 after a night run
- **THEN** every driver is idle at their home garage and can claim lift jobs
