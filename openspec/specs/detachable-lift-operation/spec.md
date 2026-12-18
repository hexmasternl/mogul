# detachable-lift-operation Specification

## Purpose

Defines how a detachable chairlift runs on a given line: the cable and bullwheels at line speed, chairs clamped to the cable on the line and detaching, slowing, turning, speeding up and re-attaching in both stations, even spacing, smooth starting and stopping with chair swing, restraint bar and weather cover poses, fitting covers, and the line speed setting.

## Requirements

### Requirement: Runs on a given line

A detachable chairlift SHALL be able to run on any line given as a base station, a top station and the towers between them, each tower with its position along the line, its height and its head type. The line runs straight from base to top seen from above; the up cable is on the right seen from the base looking uphill. Placing the towers is not part of this capability.

#### Scenario: Hand-made line
- **WHEN** a Six is set up on a 1,500 m line with eight towers of different heights
- **THEN** the cable passes the sheaves of all eight towers on both sides and the chairs on the line follow it

#### Scenario: Up side
- **WHEN** a running detachable lift is viewed from its base station looking uphill
- **THEN** chairs go up on the right cable and come down on the left

### Requirement: Cable loop runs at the line speed

A running detachable lift's cable SHALL move around its loop at the current line speed, and both bullwheels MUST turn at the rate that matches it, in the direction that carries the up side uphill. The cable keeps moving at line speed through the stations while the chairs there move slower.

#### Scenario: Wheels match the cable
- **WHEN** a Quad runs at 5.0 m/s
- **THEN** both 5.6 m bullwheels turn about 17.1 times per minute, in the direction that carries the up side uphill

### Requirement: Detaching and slowing in the stations

When a chair reaches a station, it SHALL let go of the cable, slow down smoothly to the station speed at no more than 1.0 m/s², pass through the unloading or loading zone and around the turnaround at the station speed, then speed up smoothly to the line speed and clamp back onto the cable at the same speed as the cable. A chair MUST NOT jump in position or speed at the detach or attach point.

#### Scenario: Arriving at the top
- **WHEN** a chair of a Quad running at 5.0 m/s reaches the top terminal
- **THEN** it leaves the cable at 5.0 m/s, slows to 1.0 m/s before the unloading point, goes round the turnaround at 1.0 m/s, and rejoins the down cable at 5.0 m/s

#### Scenario: Leaving the base
- **WHEN** a chair passes the load line of a Six running at 5.0 m/s
- **THEN** it passes at 1.0 m/s, then speeds up and clamps onto the cable at 5.0 m/s before leaving the terminal

### Requirement: Chair count and spacing

A detachable lift SHALL have as many chairs as fit its loop at the type's nominal spacing, counting each stretch of the stations by the time a chair spends in it. On the cable, chairs MUST be evenly spaced; in the stations they close up in proportion to their speed and open out again as they speed up. Chairs MUST never touch, overtake or stop on their own.

#### Scenario: Chair count
- **WHEN** a Quad whose up and down sides are each 1,000 m between the bullwheels is set up
- **THEN** it has about 72 chairs, about 30.3 m apart on the cable

#### Scenario: Closing up in the station
- **WHEN** a Quad runs at 5.0 m/s
- **THEN** chairs in its loading zone are about 6 m apart and chairs on the cable about 30 m apart

#### Scenario: Even interval at the load line
- **WHEN** a running Eight is watched at the load line at a steady speed
- **THEN** the chairs pass at equal intervals

### Requirement: Chairs hang level

Each chair SHALL hang straight down from its grip, whatever the slope of the cable or rail, and face the direction it travels. Around a turnaround the chair MUST turn with the rail so it faces its new direction when it leaves.

#### Scenario: On a steep span
- **WHEN** a chair is on a span of 40°
- **THEN** its hanger is vertical and its seat is level

### Requirement: Chair swing

When the line speed changes, chairs on the cable SHALL swing along the line, forward when the lift slows and backward when it speeds up, by at most 10°, and settle back within 10 s after the speed is steady. Chairs on the station rail MUST hang still, held by the rail guides. The swing MUST NOT change where the chairs are.

#### Scenario: Stopping
- **WHEN** a running Six is stopped
- **THEN** its chairs on the cable swing forward while it slows and hang still within 10 s after it has stopped, and chairs in the stations do not swing

### Requirement: Restraint bar pose

Each chair SHALL know how many of its places are taken. A chair with nobody on it MUST show its bar up everywhere. A chair with riders MUST lower its bar 10 m after the load line and raise it 30 m before the unloading point; at the unloading point its places are cleared. The game MUST be able to set the riders on any chair on the up side between the load line and the unloading point.

#### Scenario: Chair with riders
- **WHEN** three riders are set on a Six chair as it leaves the load line
- **THEN** its bar goes down 10 m after the load line, goes up 30 m before the unloading point, and the chair is empty after the unloading point

### Requirement: Weather cover pose

On a lift with covers, a chair's cover SHALL be open at the load line. When riders on a chair want the cover, they close it 20 m after the load line, after the bar is down; it opens 40 m before the unloading point. Riders want the cover unless the game sets otherwise. Empty chairs MUST keep it open on the up side, close it after leaving the top terminal and open it on entering the base terminal.

#### Scenario: Riders close the cover
- **WHEN** two riders who want the cover are set on a covered Quad chair at the load line
- **THEN** its cover closes 20 m after the load line and opens 40 m before the unloading point, before the bar goes up

#### Scenario: Riders without the cover
- **WHEN** riders who do not want the cover are set on a covered chair
- **THEN** its cover stays open the whole way up

#### Scenario: Dry seats on the way down
- **WHEN** a covered chair leaves the top terminal empty
- **THEN** its cover is closed on the way down and opens as it enters the base terminal

### Requirement: Fitting and removing covers

The game SHALL be able to fit covers to a detachable lift, or remove them, at any time, including while it runs. The change MUST apply to every chair at once; a chair with riders when covers are fitted keeps its cover open until its next ride. The lift's comfort value MUST change with it.

#### Scenario: Fitting covers to a running lift
- **WHEN** covers are fitted to a running Eight
- **THEN** every chair shows a cover from then on, chairs with riders keep it open until they unload, and the lift's comfort becomes 80

#### Scenario: Removing covers
- **WHEN** covers are removed from a lift
- **THEN** no chair shows a cover and the lift's comfort becomes 60

### Requirement: Starting and stopping

A detachable lift SHALL start running when it is set up if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the line speed MUST change smoothly at no more than 0.5 m/s², and every chair, on the cable and in the stations, and the wheels MUST follow without jumping. A stopped lift's chairs MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a Quad running at 5.0 m/s is stopped
- **THEN** it slows to a standstill in at least 10 seconds, the chairs in the stations stop at the same moment as those on the cable, and all stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped detachable lift is started again
- **THEN** it speeds up smoothly to its set line speed from where the chairs stood

#### Scenario: Set up after closing
- **WHEN** a detachable lift is set up at 20:00
- **THEN** it stands still until 08:30 the next morning and then starts smoothly

### Requirement: Line speed setting

The line speed of a detachable lift SHALL be settable between 1.0 m/s and its type's maximum. A new lift MUST start at its maximum. Changing the speed MUST be smooth, as for starting and stopping, and MUST update the station speed, capacity and ride time.

#### Scenario: Above the maximum
- **WHEN** an Eight's speed is set to 7.0 m/s
- **THEN** it runs at 5.0 m/s, its maximum

#### Scenario: Below the minimum
- **WHEN** a Quad's speed is set to 0.5 m/s
- **THEN** it runs at 1.0 m/s

### Requirement: Repeatable motion

The position of every chair SHALL depend only on the lift's speed history and the game time that has passed, not on the frame rate. Running the same lift for the same game time at the same speeds MUST put every chair in the same place.

#### Scenario: Frame rate does not matter
- **WHEN** the same detachable lift runs for 60 s of game time once at 30 frames per second and once at 144
- **THEN** every chair ends in the same place within 1 cm
