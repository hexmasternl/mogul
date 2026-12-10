# gondola-catalogue Specification

## Purpose

TBD - created by archiving change game-play-gondola-lift. Update Purpose after archive.

## Requirements

### Requirement: Two gondola types

The game SHALL offer exactly two gondola types, each with a stable id, a display name and these values:

| | Gondola 8 | Gondola 10 |
| --- | --- | --- |
| Seats per cabin | 8 | 10 |
| Max line speed | 6.0 m/s | 6.0 m/s |
| Cabin spacing | 72 m | 72 m |
| Cable gauge | 6.4 m | 7.0 m |

#### Scenario: Catalogue contents
- **WHEN** the gondola types are listed
- **THEN** there are exactly two, Gondola 8 with 8 seats and Gondola 10 with 10 seats, each with the values in the table

#### Scenario: Stable ids
- **WHEN** the type ids are read in two different game versions
- **THEN** each type has the same id in both

### Requirement: Fastest cable lift

Every gondola type's maximum line speed SHALL be higher than that of every tow lift, fixed-grip chairlift and detachable chairlift type.

#### Scenario: Speed above the detachables
- **WHEN** the maximum line speeds of all lift types are compared
- **THEN** both gondola types are above every other type

### Requirement: Line and section limits

Every gondola type SHALL carry the limits a line of that type must meet: a total length between the bullwheel centres of 1,000 to 5,000 m, a length of each section between two stations of 300 to 3,500 m, a steepest gradient along the line of 45°, and a longest span between two supports of 400 m. A line MAY have at most one mid-station.

#### Scenario: Limits per type
- **WHEN** the limits of Gondola 8 and Gondola 10 are read
- **THEN** each has a total length of 1,000–5,000 m, a section length of 300–3,500 m, a steepest gradient of 45°, a longest span of 400 m and at most one mid-station

#### Scenario: Long line needs a mid-station
- **WHEN** a 4,200 m line without a mid-station is checked
- **THEN** it is invalid because its one section is longer than 3,500 m

### Requirement: Station speed follows the line speed

In every station, including the mid-station, a detached cabin SHALL move at one twentieth of the current line speed through the unloading and loading zones and the turnaround. At the maximum line speed of 6.0 m/s this is 0.3 m/s, slow enough to walk in.

#### Scenario: Station speed at full speed
- **WHEN** a Gondola 10 runs at 6.0 m/s
- **THEN** its cabins pass the boarding zone at 0.3 m/s

#### Scenario: Station speed on a slowed lift
- **WHEN** a Gondola 8's line speed is set to 4.0 m/s
- **THEN** its cabins pass the boarding zone at 0.2 m/s

### Requirement: Capacity follows from speed and spacing

A gondola's capacity in people per hour, in each direction, SHALL be seats per cabin × 3600 / cabin interval, where the cabin interval is the cabin spacing on the cable divided by the current line speed. A built lift uses its actual spacing. Slowing in the stations MUST NOT change the interval at which cabins pass the boarding point.

#### Scenario: Gondola 8 at full speed
- **WHEN** a Gondola 8 runs at 6.0 m/s
- **THEN** a cabin passes the boarding point every 12.0 s and the capacity is 2,400 people per hour

#### Scenario: Gondola 10 at full speed
- **WHEN** a Gondola 10 runs at 6.0 m/s
- **THEN** a cabin passes the boarding point every 12.0 s and the capacity is 3,000 people per hour

#### Scenario: Slower line
- **WHEN** a Gondola 10's line speed is set to 3.0 m/s
- **THEN** its capacity is 1,500 people per hour and the cabins on the cable stay 72 m apart

### Requirement: Ride time includes the stations

A gondola's ride time SHALL be the time a cabin takes from boarding at one station to the unloading point at another, including slowing, the slow zones and speeding up in every station it passes, the mid-station included. The time in the stations MUST scale with the line speed. The ride time MUST be reported for each pair of stations in both directions.

#### Scenario: Through the mid-station
- **WHEN** the ride time from base to top of a line with a mid-station is compared with the sum of the base-to-mid and mid-to-top ride times
- **THEN** the through ride is shorter than the sum, because the cabin does not stop or turn at the mid-station

### Requirement: Both-way riding

Every gondola type SHALL carry riders both up and down, and SHALL report this, so that visitor routing can treat a gondola as a way down.

#### Scenario: Both ways
- **WHEN** the riding directions of Gondola 8 and of a T-bar are read
- **THEN** the gondola reports up and down, the T-bar up only

### Requirement: Comfort, weather exposure and wind limit

Every gondola SHALL report a comfort value of 90 (0–100) and a weather exposure factor of 0.1 (0–1) for its riders, higher comfort and lower exposure than any chairlift, with or without covers. Every gondola type MUST also carry a wind limit of 80 km/h, for a later weather rule to read; this change applies no wind closure.

#### Scenario: Gondola beats a covered chair
- **WHEN** the comfort and exposure of a Gondola 8 and of a covered detachable Eight are read
- **THEN** the gondola has comfort 90 against 80 and exposure 0.1 against 0.3

### Requirement: Derived line figures

For any gondola line, the game SHALL report its total length, the length of each section, vertical rise, average gradient, steepest gradient, number of towers, whether it has a mid-station, number of cabins, capacity and the ride time between each pair of stations. These figures MUST be the same every time they are computed for the same line.

#### Scenario: Repeatable figures
- **WHEN** the figures of the same line are computed twice
- **THEN** both results are equal

### Requirement: Research node unlocks the type

Every gondola type SHALL carry the id of the research node that unlocks it, `research.lifts.gondola`. A gondola type MUST count as locked until that node is invented, and as unlocked from then on.

#### Scenario: Same node for both types
- **WHEN** the research ids of Gondola 8 and Gondola 10 are read
- **THEN** both carry `research.lifts.gondola`

#### Scenario: Locked in a new game
- **WHEN** a new game is started and the gondola types are checked for being unlocked
- **THEN** both are locked

#### Scenario: Unlocked by the gondola node
- **GIVEN** a game where `research.lifts.gondola` is invented
- **WHEN** the gondola types are checked for being unlocked
- **THEN** both are unlocked
