## MODIFIED Requirements

### Requirement: A slope has a start zone, a path and an end zone

A built slope SHALL consist of a start zone, an end zone and a path between them: a centre line with a width, divided into segments of about 10 m. Each zone MUST have a centre and a diameter. A zone MAY be shared by several slopes. An end zone MAY be a junction zone on another built slope's path (slope-junctions).

#### Scenario: Two slopes from one zone
- **WHEN** the player builds two slopes that both start in the same zone
- **THEN** the game holds one start zone with two slopes leaving it

#### Scenario: End zone on another slope
- **WHEN** the player merges a new slope into slope 3
- **THEN** the new slope's end zone is a junction zone on slope 3's path

### Requirement: Difficulty from the steepest stretch

Each segment SHALL get a colour from its steepness measured along the centre line over about 30 m: green up to 12°, blue 12–20°, red 20–28°, black 28–38°. A slope's steepness colour MUST be the colour of its steepest segment. A slope's colour MUST be its steepness colour, except for a merged slope, whose colour follows slope-junctions.

#### Scenario: One steep pitch
- **WHEN** a slope's segments are all under 12° except one at 22°
- **THEN** the slope is red

#### Scenario: Short bump ignored
- **WHEN** a single 3 m bump is steeper than 20° but every 30 m stretch is under 12°
- **THEN** the slope is green

#### Scenario: Merged slope raised
- **WHEN** a slope whose steepest segment is blue is merged into a slope whose way on is red
- **THEN** its steepness colour is blue and its colour is red

### Requirement: The network can be queried

The simulation SHALL provide the slope network as zones (nodes) and slopes (edges from start zone to end zone), with each zone's connected lifts, so routing code can find, for any lift, the slopes that start at its top and, for any zone, the lifts that can be entered there. For a junction zone it MUST also give the host slope and the distance along the host's run at which it is entered.

#### Scenario: Slopes from a lift top
- **WHEN** two slopes start in a zone connected to a lift's top
- **THEN** asking the network for the slopes leaving that lift returns both

#### Scenario: Way on from a junction
- **WHEN** routing asks for the ways on from a junction zone 250 m along slope 3's run
- **THEN** the network returns slope 3, entered 250 m along its run
