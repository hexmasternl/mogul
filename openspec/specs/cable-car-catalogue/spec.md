# cable-car-catalogue Specification

## Purpose

Defines the cable car (aerial tramway) types as data: cabin size, line speed, acceleration and dwell, line and tower limits, how trip time and capacity follow from the line length, the derived line figures, comfort and weather exposure, the wind limit and the research id.

## Requirements

### Requirement: Three cable car types

The game SHALL offer exactly three cable car types, each with a stable id, a display name and a cabin size: Cable car 80 (80 people per cabin), Cable car 100 (100) and Cable car 150 (150). All three MUST share the other values in this capability.

#### Scenario: Catalogue contents
- **WHEN** the cable car types are listed
- **THEN** there are exactly three, Cable car 80, Cable car 100 and Cable car 150, with cabins of 80, 100 and 150 people

#### Scenario: Stable ids
- **WHEN** the type ids are read in two different game versions
- **THEN** each type has the same id in both

### Requirement: Shared motion values

Every cable car type SHALL have a maximum line speed of 12.0 m/s, an acceleration and deceleration of 0.5 m/s² at the start and end of each trip, and a dwell of 120 s in each station with the doors open.

#### Scenario: Motion values
- **WHEN** the motion values of Cable car 80, 100 and 150 are read
- **THEN** each has a maximum line speed of 12.0 m/s, 0.5 m/s² acceleration and deceleration, and a 120 s dwell

### Requirement: Line limits

Every cable car type SHALL carry the limits a line must meet: a length between the station platforms of 1,000 to 3,500 m, a steepest gradient along the cabin path of 60°, 0 to 3 towers, a longest span between two supports of 2,500 m, and tower heights of 15 to 60 m in steps of 5 m.

#### Scenario: Limits per type
- **WHEN** the limits of each cable car type are read
- **THEN** each has a length of 1,000–3,500 m, a steepest gradient of 60°, 0–3 towers, a longest span of 2,500 m and towers of 15–60 m in 5 m steps

### Requirement: Travel time from the line length

A cable car's travel time SHALL be the time a cabin takes from leaving one platform to stopping at the other: speeding up at the acceleration to the current line speed, cruising, and slowing down at the deceleration, over the length of the cabin path. If the path is too short to reach the line speed, the cabin MUST speed up to halfway and slow down from there.

#### Scenario: Long line at full speed
- **WHEN** a cable car with a 2,500 m cabin path runs at 12.0 m/s
- **THEN** its travel time is about 232.3 s (24 s speeding up over 144 m, 184.3 s cruising, 24 s slowing down over 144 m)

#### Scenario: Slower line
- **WHEN** the same cable car runs at 6.0 m/s
- **THEN** its travel time is about 428.7 s

### Requirement: Capacity follows from the trip time

A cable car's capacity in people per hour SHALL be cabin size × 3600 / trip time, where the trip time is the travel time plus one dwell. The capacity MUST fall as the line gets longer or slower and rise with the cabin size. The rider's ride time MUST be the travel time.

#### Scenario: Cable car 100 on a long line
- **WHEN** a Cable car 100 with a 2,500 m cabin path runs at 12.0 m/s
- **THEN** its trip time is about 352.3 s and its capacity about 1,022 people per hour

#### Scenario: Cable car 150 on a short line
- **WHEN** a Cable car 150 with a 1,000 m cabin path runs at 12.0 m/s
- **THEN** its trip time is about 227.3 s and its capacity about 2,375 people per hour

#### Scenario: Cable car 80 on the longest line
- **WHEN** a Cable car 80 with a 3,500 m cabin path runs at 12.0 m/s
- **THEN** its trip time is about 435.7 s and its capacity about 661 people per hour

#### Scenario: Slower is less
- **WHEN** a Cable car 100 with a 2,500 m cabin path runs at 6.0 m/s
- **THEN** its capacity is about 656 people per hour

### Requirement: Derived line figures

For any cable car line, the game SHALL report its length, vertical rise, average gradient, steepest gradient, number of towers, longest span, travel time, trip time, ride time and capacity at the current line speed, and whether its top station is a summit station. These figures MUST be the same every time they are computed for the same line.

#### Scenario: Repeatable figures
- **WHEN** the figures of the same line are computed twice
- **THEN** both results are equal

### Requirement: Comfort, weather exposure and wind limit

Every cable car SHALL report a comfort value of 85 (0–100) and a weather exposure factor of 0.1 (0–1) for its riders: enclosed like a gondola, but standing in a crowded cabin. Every type MUST also carry a wind limit of 80 km/h for a later weather rule to read; this capability applies no wind closure.

#### Scenario: Cable car against a covered chair
- **WHEN** the comfort and exposure of a Cable car 100 and of a covered detachable Eight are read
- **THEN** the cable car has comfort 85 against 80 and exposure 0.1 against 0.3

### Requirement: Up only for now

Every cable car type SHALL report that it carries riders up only. Riding down is left to a later change.

#### Scenario: Riding direction
- **WHEN** the riding directions of a Cable car 150 are read
- **THEN** it reports up only

### Requirement: Research node unlocks the type

Every cable car type SHALL carry the id of the Cable car research node that unlocks it, `research.lifts.cable-car`. A cable car type MUST count as locked until that node is invented, and as unlocked from then on.

#### Scenario: Same node for all sizes
- **WHEN** the research ids of the three cable car types are read
- **THEN** all three carry the same Cable car node id

#### Scenario: Locked in a new game
- **WHEN** a new game is started and the cable car types are checked for being unlocked
- **THEN** all three are locked

#### Scenario: Unlocked by the cable car node
- **GIVEN** a game where `research.lifts.cable-car` is invented
- **WHEN** the cable car types are checked for being unlocked
- **THEN** all three are unlocked
