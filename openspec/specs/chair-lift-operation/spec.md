# chair-lift-operation Specification

## Purpose

Defines how a fixed-grip chairlift runs on a given line: the cable loop moving at the line speed, the bullwheels turning with it, chairs clamped to the cable at a fixed spacing going up one side and down the other at line speed, also through the stations, smooth starting and stopping with a little chair swing, the restraint bar pose, and the line speed setting.

## Requirements

### Requirement: Runs on a given line

A chairlift SHALL be able to run on any line given as a base station, a top station and the towers between them, each tower with its position along the line, its height and its head type. The line runs straight from base to top seen from above; the up cable is on the right seen from the base looking uphill. Placing the towers is not part of this capability.

#### Scenario: Hand-made line
- **WHEN** a Double is set up on a 600 m line with four towers of different heights
- **THEN** the cable passes the sheaves of all four towers on both sides and the chairs follow it

#### Scenario: Up side
- **WHEN** a running chairlift is viewed from its base station looking uphill
- **THEN** chairs go up on the right cable and come down on the left

### Requirement: Cable loop runs at the line speed

A running chairlift's cable SHALL move around its loop at the current line speed: up the up side, around the top bullwheel, down the return side and around the base bullwheel. Both bullwheels MUST turn at the rate that matches the cable speed, in the direction the cable moves.

#### Scenario: Wheels match the cable
- **WHEN** a Double runs at 3.2 m/s
- **THEN** both 4.0 m bullwheels turn about 15.3 times per minute, in the direction that carries the up side uphill

### Requirement: Chairs on the cable

A chairlift SHALL have as many chairs as fit on its loop at the type's nominal chair spacing (loop length / nominal spacing, rounded down), spread evenly over the whole loop. The chairs MUST stay clamped to the cable everywhere: they move at the cable speed on the line, through both stations and around both bullwheels, and never slow down, stop or bunch up on their own.

#### Scenario: Chair count
- **WHEN** a 1,000 m Quad is set up
- **THEN** its loop is about 2,016 m long and it has 78 chairs, about 25.8 m apart

#### Scenario: Through the station at line speed
- **WHEN** a chair passes the load line of a Triple running at 3.2 m/s
- **THEN** it passes at 3.2 m/s and the spacing to the chairs before and after it is unchanged

#### Scenario: Around the top
- **WHEN** a chair reaches the top bullwheel
- **THEN** it follows the wheel round and comes back down the return side

### Requirement: Chairs hang level

Each chair SHALL hang straight down from its grip, whatever the slope of the cable, and face the direction it travels. Around a bullwheel the chair MUST turn with the wheel so it faces its new direction when it leaves.

#### Scenario: On a steep span
- **WHEN** a chair is on a span of 40°
- **THEN** its hanger is vertical and its seat is level

### Requirement: Chair swing

When the line speed changes, the chairs SHALL swing along the line, forward when the lift slows and backward when it speeds up, by at most 10°, and settle back to hanging straight within 10 s after the speed is steady. The swing MUST NOT change where the chairs are on the cable.

#### Scenario: Stopping
- **WHEN** a running Quad is stopped
- **THEN** its chairs swing forward while it slows and are hanging still within 10 s after it has stopped

### Requirement: Restraint bar pose

Each chair SHALL know how many of its places are taken, from zero up to its seat count, and the places taken MUST be the visitors who boarded it at the load line. A chair with nobody on it MUST show its bar up everywhere. A chair with riders MUST lower its bar 10 m after the load line and raise it 30 m before the top station's unloading point; at the unloading point its riders get off and its places are cleared. The game MUST still be able to set the number of riders on any chair on the up side (for tools and previews).

#### Scenario: Empty chairs
- **WHEN** an empty chair goes round the loop
- **THEN** its bar stays up the whole way

#### Scenario: Chair with riders
- **WHEN** two riders are set on a Quad chair as it leaves the load line
- **THEN** its bar goes down 10 m after the load line, goes up 30 m before the unloading point, and the chair is empty after the unloading point

#### Scenario: Visitors board a chair
- **WHEN** three visitors from the queue board a Quad chair at the load line
- **THEN** the chair has three places taken, lowers its bar 10 m after the load line, and the three visitors get off at the unloading point

### Requirement: Starting and stopping

A chairlift SHALL start running when it is set up if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the cable speed MUST change smoothly at no more than 0.5 m/s², and the chairs and wheels MUST follow the cable without jumping. A stopped lift's chairs MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a Double running at 3.2 m/s is stopped
- **THEN** it slows to a standstill in at least 6.4 seconds and the chairs stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped chairlift is started again
- **THEN** it speeds up smoothly to its set line speed from where the chairs stood

#### Scenario: Set up before opening
- **WHEN** a chairlift is set up at 08:10
- **THEN** it stands still until 08:30 and then starts smoothly

### Requirement: Line speed setting

The line speed of a chairlift SHALL be settable between 0.5 m/s and its type's maximum. A new lift MUST start at its type's maximum. Changing the speed MUST change it smoothly, as for starting and stopping, and MUST update the capacity and ride time.

#### Scenario: Above the maximum
- **WHEN** a Triple's speed is set to 5.0 m/s
- **THEN** it runs at 3.2 m/s, its maximum

### Requirement: Repeatable motion

The cable position of a chairlift SHALL depend only on its speed history and the game time that has passed, not on the frame rate. Running the same lift for the same game time at the same speeds MUST put every chair in the same place.

#### Scenario: Frame rate does not matter
- **WHEN** the same chairlift runs for 60 s of game time once at 30 frames per second and once at 144
- **THEN** every chair ends in the same place within 1 cm
