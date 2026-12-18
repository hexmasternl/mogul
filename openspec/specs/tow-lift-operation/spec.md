# tow-lift-operation Specification

## Purpose

Defines how a built tow lift runs: the cable loop moving at the line speed, the bullwheels turning with it, carriers clamped to the cable at a fixed spacing going up one side and down the other, smooth starting and stopping, and the line speed setting.

## Requirements

### Requirement: Cable loop runs at the line speed

A running tow lift's cable SHALL move around its loop at the current line speed: up the up side, around the top bullwheel, down the return side and around the base bullwheel. Both bullwheels MUST turn at the rate that matches the cable speed, in the direction the cable moves.

#### Scenario: Wheels match the cable
- **WHEN** a Button lift runs at 2.5 m/s
- **THEN** both 2.5 m bullwheels turn about 19 times per minute, in the direction that carries the up side uphill

### Requirement: Carriers on the cable

A tow lift SHALL have as many carriers as fit on its loop at the type's nominal carrier spacing (the loop length divided by the nominal spacing, rounded down), spread evenly over the whole loop. Each carrier MUST move with the cable: up the up side, around the top bullwheel, down the return side and around the base bullwheel.

#### Scenario: Carrier count
- **WHEN** a 300 m Button lift with 2.5 m bullwheels is built
- **THEN** its loop is about 608 m long and it has 43 carriers, about 14.1 m apart

#### Scenario: Around the top
- **WHEN** a carrier reaches the top bullwheel
- **THEN** it follows the wheel round and comes back down the return side

### Requirement: Carrier poses

Carriers on the return side SHALL be in the empty pose. A carrier on the up side MUST be in the ridden pose while it carries at least one rider, and in the empty pose while it carries none. A carrier MUST change to the empty pose when its riders get off at the unloading point. The game MUST still be able to show any carrier on the up side in its ridden pose on request (for tools and previews).

#### Scenario: No riders yet
- **WHEN** a newly built tow lift runs with nobody in its queue
- **THEN** every carrier is in the empty pose

#### Scenario: Carrying a rider
- **WHEN** a visitor boards a carrier at the loading point
- **THEN** that carrier is in the ridden pose all the way up, and changes to the empty pose when the visitor gets off at the unloading point

#### Scenario: Ridden pose on request
- **WHEN** a carrier on the up side is set to the ridden pose
- **THEN** it shows the ridden pose until it reaches the top bullwheel, where it changes to the empty pose

### Requirement: Starting and stopping

A built tow lift SHALL start running when it is built if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When the lift is stopped or started, the cable speed MUST change smoothly at no more than 0.5 m/s², and the carriers and wheels MUST follow the cable without jumping. A stopped lift's carriers MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a T-bar running at 3.0 m/s is stopped
- **THEN** it slows to a standstill in at least 6 seconds and the carriers stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped lift is started again
- **THEN** it speeds up smoothly to its set line speed from where the carriers stood

#### Scenario: Built after closing
- **WHEN** a T-bar is built at 18:00
- **THEN** it stands still until 08:30 the next morning and then starts smoothly

### Requirement: Line speed setting

The line speed of a tow lift SHALL be settable between 0.5 m/s and the type's maximum. A new lift MUST start at its type's maximum. Changing the speed MUST change it smoothly, as for starting and stopping, and MUST update the capacity and ride time.

#### Scenario: Above the maximum
- **WHEN** a Button lift's speed is set to 3.0 m/s
- **THEN** it runs at 2.5 m/s, its maximum

### Requirement: Repeatable motion

The cable position of a tow lift SHALL depend only on its speed history and the game time that has passed, not on the frame rate. Running the same lift for the same game time at the same speeds MUST put every carrier in the same place.

#### Scenario: Frame rate does not matter
- **WHEN** the same lift runs for 60 s of game time once at 30 frames per second and once at 144
- **THEN** every carrier ends in the same place within 1 cm
