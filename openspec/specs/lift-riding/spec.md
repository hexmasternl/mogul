# lift-riding Specification

## Purpose

TBD - created by archiving change game-play-real-time-motion. Update Purpose after archive.

## Requirements

### Requirement: Riders board a passing carrier

A lift SHALL board visitors from the front of its queue onto the carrier that passes its loading point, up to the carrier's free places: one on a Button lift, two on a T-bar, and the seat count on a chairlift. A carrier that passes while nobody waits MUST go up empty. Nobody MUST board while the lift is stopped or before the lifts open. After closing, a lift MUST board only the visitors already in its queue (`lift-opening-hours`).

#### Scenario: Two on a T-bar
- **GIVEN** five visitors in the queue of a running T-bar
- **WHEN** the next carrier passes the loading point
- **THEN** the first two visitors in the queue are on that carrier and three remain in the queue

#### Scenario: Full chair
- **GIVEN** a Quad chairlift with two visitors in its queue
- **WHEN** the next chair passes the loading point
- **THEN** both visitors sit on that chair and the chair has two free places

#### Scenario: Stopped lift
- **GIVEN** a stopped tow lift with visitors in its queue
- **WHEN** 60 real seconds pass at Play
- **THEN** nobody boards

#### Scenario: Before opening
- **GIVEN** a closed lift with a queue at 08:15
- **WHEN** the clock reaches 08:30
- **THEN** the lift starts, the first carrier passing the loading point after 08:30 takes the first riders, and none boarded before

#### Scenario: After closing
- **GIVEN** a T-bar with four visitors in its queue at 17:30
- **WHEN** the next two carriers pass the loading point
- **THEN** all four visitors board and nobody else joins the queue

### Requirement: Throughput follows the carriers

A lift SHALL board no more riders per real hour at Play than its capacity at its current line speed, because riders only board passing carriers. No carrier MUST ever hold more riders than its places.

#### Scenario: T-bar capacity
- **GIVEN** a T-bar at 3 m/s with carriers 20 m apart and a queue that never runs empty
- **WHEN** 60 real seconds pass at Play
- **THEN** 18 riders have boarded, give or take one carrier

### Requirement: Riders move with their carrier

A rider SHALL stay on the carrier they boarded until it reaches the unloading point, and their position MUST be the carrier's position at every step. When the lift stops, its riders MUST stand still with their carriers and continue when it runs again. At the unloading point the rider gets off at the lift's top station and goes on from there.

#### Scenario: Ride time
- **GIVEN** a 640 m T-bar running at 3 m/s
- **WHEN** a visitor boards it at Play
- **THEN** the visitor gets off at the top about 213 real seconds later, together with their carrier reaching the unloading point

#### Scenario: Lift stops mid-ride
- **GIVEN** a visitor halfway up a chairlift
- **WHEN** the lift is stopped for 30 real seconds and started again
- **THEN** the visitor stays on the same chair at the same place while stopped, then rides on with it

#### Scenario: Lift removed
- **GIVEN** visitors riding a tow lift
- **WHEN** the lift is removed
- **THEN** its riders are set down at its top station and go on from there

### Requirement: Riders are drawn on their carrier

A rider SHALL be drawn at their carrier's riding point (the disc of a Button lift, their side of a T-bar, their seat on a chair) in the riding pose of that lift type, using the same interpolated position as the carrier, so the rider never drifts from the carrier in any frame.

#### Scenario: Smooth ride
- **WHEN** the camera follows a rider on a T-bar at any frame rate
- **THEN** in every frame the rider's riding point and the bar's riding point coincide within 1 cm

#### Scenario: Button lift pose
- **WHEN** a visitor rides a Button lift
- **THEN** they are drawn in the Button lift riding pose with the disc between their legs

### Requirement: Riders are saved on their carrier

A save SHALL record which lift and which carrier every rider is on. Loading the save MUST put each rider back on the same carrier. A save from before this rule MUST load with each rider on the nearest carrier on the up side at or behind their saved position that has a free place, or, if there is none, at the lift's top station.

#### Scenario: Save mid-ride
- **GIVEN** two visitors on the same T-bar carrier halfway up
- **WHEN** the game is saved and that save is loaded
- **THEN** both visitors are on that carrier at the same place

#### Scenario: Older save
- **WHEN** a save made before riders had carriers is loaded with a visitor riding a chairlift
- **THEN** it loads without error and that visitor sits on a chair of that lift or stands at its top station
