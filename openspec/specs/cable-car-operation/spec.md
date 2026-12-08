# cable-car-operation Specification

## Purpose

Defines how a cable car runs on a given line: the haul rope and bullwheel, the two cabins shuttling back and forth with acceleration, cruise and a dwell in each station, door poses, swing, stopping and restarting, the line speed setting, riders boarding in cabin loads and unloading at the top, the details panel facts, repeatable motion and saving.

## Requirements

### Requirement: Runs on a given line

A cable car SHALL be able to run on any line given as a base station, a top station and 0 to 3 towers, each with its position along the line and its height. Placing the towers is not part of this capability.

#### Scenario: Hand-made line
- **WHEN** a Cable car 100 is set up on a 2,500 m line with one 40 m tower
- **THEN** both cabins follow the sagging cabin path over the tower's saddle on their own tracks

### Requirement: Two cabins shuttle

A running cable car SHALL have exactly two cabins, joined by one haul rope, so that when one cabin is at the base station the other is at the top station. Both cabins MUST start and stop together, move at the same speed in opposite directions, and pass each other at the middle of the cabin path.

#### Scenario: Opposite ends
- **WHEN** cabin A stands at the base platform
- **THEN** cabin B stands at the top platform

#### Scenario: Passing halfway
- **WHEN** a 2,500 m cable car is watched during a trip
- **THEN** the two cabins pass each other 1,250 m along the cabin path, on their own tracks

### Requirement: Trip cycle

Each trip SHALL go: doors close, the cabins speed up at 0.5 m/s² to the line speed, cruise, slow down at 0.5 m/s² and stop exactly at the platforms, then dwell 120 s with the doors open, and the next trip starts in the other direction. A cabin MUST NOT jump in position or speed.

#### Scenario: One full cycle
- **WHEN** a cable car with a 2,500 m cabin path runs at 12.0 m/s from the start of a trip
- **THEN** after about 232.3 s both cabins stand at the platforms with their doors open, and about 120 s later they leave in the other direction

### Requirement: Haul rope and bullwheel

The haul rope SHALL move at the cabins' speed, and the bullwheel in the base station MUST turn at the rate that matches it, changing direction with each trip. The track ropes MUST NOT move.

#### Scenario: Wheel follows the cabins
- **WHEN** the cabins cruise at 12.0 m/s and then stop at the platforms
- **THEN** the bullwheel turns at the matching rate while they cruise and stands still during the dwell

### Requirement: Cabins hang level and swing

Each cabin SHALL hang straight down from its carriage whatever the slope of the track rope. When the cabins speed up or slow down, a cabin MUST swing along the line by at most 5° and settle within 10 s after its speed is steady. The swing MUST NOT change where the cabins are.

#### Scenario: Arriving at the top
- **WHEN** a cabin slows down to stop at the top platform
- **THEN** it swings forward by at most 5° and hangs still within 10 s after stopping

### Requirement: Door poses

A cabin's doors SHALL be open on the platform-facing side during the dwell and closed whenever the cabin moves.

#### Scenario: Doors during a trip
- **WHEN** a cabin is between the stations
- **THEN** its doors are closed

### Requirement: Stopping and restarting

When the cable car is stopped, the cabins SHALL slow down at 1.0 m/s² and stand still where they are, on the line or in the stations. When it is started again, a trip in progress MUST continue from where the cabins stood, and a dwell in progress MUST finish its remaining time.

#### Scenario: Stopped halfway
- **WHEN** a cable car cruising at 12.0 m/s is stopped and later started again
- **THEN** the cabins come to a halt on the line within 12 s, and on restart they speed up and finish the trip

### Requirement: Line speed setting

The line speed of a cable car SHALL be settable from 2.0 to 12.0 m/s. A change made during a trip MUST take effect from the next trip; the figures (trip time, capacity) MUST follow the new speed.

#### Scenario: Slower from the next trip
- **WHEN** the line speed of a Cable car 100 on a 2,500 m path is set from 12.0 to 6.0 m/s during a trip
- **THEN** the current trip finishes at 12.0 m/s, the next one cruises at 6.0 m/s, and the capacity becomes about 656 people per hour

### Requirement: Riders board in cabin loads

While the base-side cabin dwells, visitors at the front of the cable car's queue SHALL board it, in queue order, until it holds the cabin size or the queue is empty. Groups MUST board together and are not split across trips; a group that does not fit waits for the next cabin. Visitors arriving during a trip MUST wait in the queue.

#### Scenario: Full cabin
- **WHEN** 230 visitors are in the queue of a Cable car 100 when its cabin opens at the base
- **THEN** up to 100 board, in queue order, and the rest wait for the next cabin

#### Scenario: Group waits
- **WHEN** 97 people have boarded and the next in the queue is a group of four
- **THEN** the group waits for the next cabin

### Requirement: Riders unload at the top

The riders of a cabin SHALL ride for the travel time, step out at the top station when its doors open, and leave by the station exit. Riders MUST be visible standing in the cabin while it moves. The cabin coming down MUST carry no riders.

#### Scenario: Unloading
- **WHEN** a cabin with 80 riders arrives at the top station
- **THEN** all 80 leave by the exit during the dwell and the cabin goes down empty

### Requirement: Joins the visitor network

A built cable car SHALL take part in visitor routing like any other lift: its base station entrance joins the lift queue, its top station exit connects to every slope start zone it lies in, and it reports its capacity and ride time at the current line speed.

#### Scenario: Summit station feeds a slope
- **WHEN** a slope's start zone contains the exit of a cable car's top station
- **THEN** visitors can ride the cable car and then ski that slope

### Requirement: Cable car facts in the details panel

Besides the common lift facts, a cable car's details panel SHALL show its type, cabin size, line speed, trip time, ride time, number of towers, and "Summit station" when its top station is a summit station.

#### Scenario: Open the panel
- **WHEN** the player taps a cabin of a Cable car 150 whose top station is at 2,750 m
- **THEN** the panel shows Cable car 150, 150 people per cabin, its speed, trip and ride time, its towers and "Summit station"

### Requirement: Repeatable motion

The cabins' positions SHALL depend only on the simulation time steps and the commands given, not on the frame rate.

#### Scenario: Different frame rates
- **WHEN** the same cable car runs for 10 game minutes at 30 frames per second and at 144 frames per second
- **THEN** the cabins are at the same positions within 1 cm

### Requirement: Cable cars are saved

Saving SHALL store every built cable car with its type, stations, towers, line speed, running state, the phase and time within its trip cycle, and which visitors ride in which cabin. Loading MUST restore them so the cabins continue from where they were.

#### Scenario: Round trip
- **WHEN** a game is saved while a cable car's cabins are 600 m into a trip with 70 riders, and loaded again
- **THEN** the cable car has the same line and speed, the cabins are 600 m into the trip, and the same 70 visitors are on board
