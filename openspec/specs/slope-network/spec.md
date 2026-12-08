# slope-network Specification

## Purpose

Defines what a built slope is in the game: its zones, path, width and difficulty colour, how its zones connect to lifts and other slopes, what building it does to the ground, and how slopes are drawn and saved.

## Requirements

### Requirement: A slope has a start zone, a path and an end zone

A built slope SHALL consist of a start zone, an end zone and a path between them: a centre line with a width, divided into segments of about 10 m. Each zone MUST have a centre and a diameter. A zone MAY be shared by several slopes.

#### Scenario: Two slopes from one zone
- **WHEN** the player builds two slopes that both start in the same zone
- **THEN** the game holds one start zone with two slopes leaving it

### Requirement: Difficulty from the steepest stretch

Each segment SHALL get a colour from its steepness measured along the centre line over about 30 m: green up to 12°, blue 12–20°, red 20–28°, black 28–38°. A slope's colour MUST be the colour of its steepest segment.

#### Scenario: One steep pitch
- **WHEN** a slope's segments are all under 12° except one at 22°
- **THEN** the slope is red

#### Scenario: Short bump ignored
- **WHEN** a single 3 m bump is steeper than 20° but every 30 m stretch is under 12°
- **THEN** the slope is green

### Requirement: Zones connect to lifts

A start zone SHALL connect to every built lift whose top-station exit lies inside it, and an end zone to every built lift whose base-station entrance lies inside it. Connections MUST be updated when a lift or slope is built, so a lift built after a slope also connects.

#### Scenario: Lift built later
- **WHEN** a slope's end zone exists and the player then builds a T-bar whose base station entrance lies inside it
- **THEN** that end zone is connected to the T-bar's queue

### Requirement: The network can be queried

The simulation SHALL provide the slope network as zones (nodes) and slopes (edges from start zone to end zone), with each zone's connected lifts, so routing code can find, for any lift, the slopes that start at its top and, for any zone, the lifts that can be entered there.

#### Scenario: Slopes from a lift top
- **WHEN** two slopes start in a zone connected to a lift's top
- **THEN** asking the network for the slopes leaving that lift returns both

### Requirement: Building clears the slope

Building a slope SHALL remove every tree, boulder and rock outcrop whose base lies inside the slope's outline (the strip and both zones' overlap with it). The counts removed MUST equal the counts priced in the preview.

#### Scenario: Forest cleared
- **WHEN** the player builds a slope through forest priced for 120 trees
- **THEN** exactly those 120 trees are gone and trees outside the outline remain

### Requirement: Building smooths bumpy ground only

Building a slope SHALL smooth the ground inside the outline only where it is bumpy: where it differs from a smoothed surface by more than 0.5 m. No point MUST change by more than 2 m, the edge of the outline MUST blend into the untouched ground with no step, and the slope's colour MUST be the same after smoothing as in the preview. Where no point is bumpy, the ground MUST NOT change and no smoothing is charged.

#### Scenario: Smooth meadow
- **WHEN** a slope is built on a meadow with no bumps over 0.5 m
- **THEN** the ground is unchanged and the price has no smoothing part

#### Scenario: Bumpy ground
- **WHEN** a slope is built over ground with a 1.5 m hump inside its outline
- **THEN** the hump is lowered, no point moves more than 2 m and the edges show no step

### Requirement: Built slopes are drawn

A built slope SHALL be drawn on the terrain as prepared white snow along its outline, without the blue planning mask or centre line, and MUST follow the ground. The changed ground MUST show at once in the terrain, the camera, the other build tools and the snow on the ground.

#### Scenario: Finished look
- **WHEN** a slope has been built
- **THEN** it shows as a white prepared strip on the ground with no blue mask

### Requirement: Slopes block other buildings

A built slope's outline SHALL count as occupied for every build tool that places buildings or lift stations, which MUST refuse a placement overlapping it with a text reason.

#### Scenario: Apartment on a slope
- **WHEN** the player tries to place an apartment on a built slope
- **THEN** the placement is invalid and says it is on a slope

### Requirement: Slopes are saved

Saving SHALL store every slope (centre line points, width, zones and colour) and every zone, and loading MUST restore them with their lift connections and their look. Saves from before this change MUST load with no slopes.

#### Scenario: Round trip
- **WHEN** the player builds two slopes sharing a zone, saves and loads
- **THEN** both slopes, the shared zone and their lift connections are back
