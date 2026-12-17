# gondola-operation Specification

## Purpose

TBD - created by archiving change game-play-gondola-lift. Update Purpose after archive.

## Requirements

### Requirement: Runs on a given line

A gondola SHALL be able to run on any line given as a base station, a top station, an optional mid-station and the towers between them, each tower with its position along the line, its height and its head type. The line runs straight from base to top seen from above, through the mid-station; the up cable is on the right seen from the base looking uphill.

#### Scenario: Line with a mid-station
- **WHEN** a Gondola 8 is set up on a 3,800 m line with a mid-station at 1,700 m and fourteen towers
- **THEN** the cable passes all fourteen towers and the mid-station on both sides, and the cabins on the line follow it

### Requirement: Cable loop runs at the line speed

A running gondola's cable SHALL move around its loop at the current line speed, and both bullwheels MUST turn at the rate that matches it, in the direction that carries the up side uphill.

#### Scenario: Wheels match the cable
- **WHEN** a Gondola 10 runs at 6.0 m/s
- **THEN** both 7.0 m bullwheels turn about 16.4 times per minute

### Requirement: Detaching and slowing in every station

When a cabin reaches any station, it SHALL let go of the cable, slow smoothly to the station speed at no more than 1.0 m/s², pass the unloading and boarding zones, then speed up and clamp back onto the cable at the cable's speed. At the base and top it also goes round the turnaround; at the mid-station it runs straight through on the same side. A cabin MUST NOT jump in position or speed at a detach or attach point.

#### Scenario: Through the mid-station
- **WHEN** a cabin of a Gondola 8 running at 6.0 m/s reaches the mid-station on the up side
- **THEN** it leaves the cable at 6.0 m/s, passes the platform at 0.3 m/s, and rejoins the up cable at 6.0 m/s on the far side of the station

#### Scenario: Round the top
- **WHEN** a cabin reaches the top station
- **THEN** it slows to 0.3 m/s, passes the unloading zone, goes round the turnaround, passes the boarding zone for the way down, and rejoins the down cable at line speed

### Requirement: Doors open in the stations

A cabin's doors SHALL be closed on the cable. They MUST open after the cabin has slowed to the station speed, before the unloading zone, and close before it starts to speed up again.

#### Scenario: Door poses
- **WHEN** a cabin passes through the base station
- **THEN** its doors are closed while it slows, open through the unloading and boarding zones, and closed again before it speeds up

### Requirement: Cabin count and spacing

A gondola SHALL have as many cabins as fit its loop at the type's nominal spacing, counting each stretch of the stations by the time a cabin spends in it. On the cable, cabins MUST be evenly spaced; in the stations they close up in proportion to their speed and open out again. Cabins MUST never touch, overtake or stop on their own.

#### Scenario: Even interval at the boarding point
- **WHEN** a running Gondola 10 is watched at the base boarding point at a steady speed
- **THEN** the cabins pass at equal intervals of 12 s

### Requirement: Cabins hang level and swing

Each cabin SHALL hang straight down from its grip whatever the slope of the cable, face the direction it travels, and turn with the rail round a turnaround. When the line speed changes, cabins on the cable MUST swing along the line by at most 8°, and settle within 10 s after the speed is steady; cabins on a station rail MUST hang still.

#### Scenario: Stopping
- **WHEN** a running gondola is stopped
- **THEN** its cabins on the cable swing forward while it slows and hang still within 10 s after it has stopped, and cabins in the stations do not swing

### Requirement: Riders up and down

Each cabin SHALL know how many of its places are taken and where each rider gets off. Riders MUST be able to board at any station in either direction where the cabin passes a boarding zone, and get off at any later station on that cabin's way: on the up side at the mid-station or the top, on the down side at the mid-station or the base. A cabin MUST NOT take more riders than its seats. Riders who reach the station they chose get off in its unloading zone.

#### Scenario: Riding down
- **WHEN** four riders board a Gondola 8 cabin at the top station to ride to the base
- **THEN** they stay in the cabin through the mid-station and get off in the base station's unloading zone

#### Scenario: Getting off at the mid-station
- **WHEN** two of six riders who boarded at the base chose the mid-station
- **THEN** those two get off at the mid-station and the other four ride on to the top

### Requirement: Starting and stopping

A gondola SHALL start running when it is built if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the line speed MUST change smoothly at no more than 0.5 m/s², and every cabin, on the cable and in the stations, and the wheels MUST follow without jumping. A stopped gondola's cabins MUST stay where they stopped, and riders stay in them.

#### Scenario: Stop
- **WHEN** a gondola running at 6.0 m/s is stopped
- **THEN** it slows to a standstill in at least 12 seconds and all cabins stay where they stopped

#### Scenario: Built after closing
- **WHEN** a gondola is built at 18:30
- **THEN** it stands still until 08:30 the next morning and then starts smoothly

### Requirement: Cabin colour setting

Every gondola SHALL have a cabin colour, one of the six cabin colours. A new gondola MUST get the first colour. The colour MUST be changeable at any time, also while running, and MUST apply to every cabin at once. The colour MUST be saved with the game.

#### Scenario: Recolour while running
- **WHEN** the colour of a running gondola is changed
- **THEN** every cabin shows the new colour at once and the lift keeps running

### Requirement: Repeatable motion

The position of every cabin SHALL depend only on the lift's speed history and the game time that has passed, not on the frame rate. Running the same gondola for the same game time at the same speeds MUST put every cabin in the same place.

#### Scenario: Frame rate does not matter
- **WHEN** the same gondola runs for 60 s of game time once at 30 frames per second and once at 144
- **THEN** every cabin ends in the same place within 1 cm
