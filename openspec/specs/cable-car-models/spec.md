# cable-car-models Specification

## Purpose

Defines what cable cars look like in the world: a base station with boarding hall and drive, a top station on a rock plinth, lattice steel towers with saddles, a cabin per size with its carriage, doors and standing points, and the track and haul ropes, at real scale in the game's alpine style, with levels of detail and snow on the roofs.

## Requirements

### Requirement: Real scale

Cable car models SHALL be modelled at real scale (1 unit = 1 m). A cabin's floor MUST be about 0.33 m² per person: 26–28 m² for 80 people, 32–35 m² for 100 and 48–52 m² for 150, with an inside height of 2.3–2.6 m. The two tracks MUST be 12 m apart, so passing cabins are at least 3 m apart.

#### Scenario: Cabin floor per size
- **WHEN** the floor areas of the three cabins are measured
- **THEN** they are within 26–28, 32–35 and 48–52 m²

#### Scenario: Passing cabins
- **WHEN** two Cable car 150 cabins pass each other mid-line
- **THEN** the gap between them is at least 3 m

### Requirement: Base station

Each cable car SHALL have a base station with a boarding hall with large windows, a platform on each track at cabin floor height, a drive room with the haul rope bullwheel, a counterweight shaft for the track ropes, a queue entrance and the station name board.

#### Scenario: Base parts visible
- **WHEN** a base station is viewed at close range
- **THEN** the boarding hall, both platforms, the drive room with its bullwheel, the counterweight shaft and the entrance are each visible

### Requirement: Top station on a rock plinth

Each cable car SHALL have a top station standing on a concrete and rock plinth that follows the ground under it, with a platform on each track, the track rope anchorage, a viewing terrace and an exit. The plinth MUST reach the ground on every side for any top station ground the line accepts.

#### Scenario: Station on steep rock
- **WHEN** a top station stands on 40° ground with 22 m height difference across its footprint
- **THEN** the plinth meets the ground on every side with no gap and the platforms are level

### Requirement: Stations told apart

A player SHALL be able to tell, from the default game camera distance, a cable car station from every other lift station, and its base station from its top station.

#### Scenario: Base and top told apart
- **WHEN** a base and a top station of the same cable car are seen from the default game camera distance
- **THEN** the base is recognisable by its boarding hall, the top by its plinth and viewing terrace

### Requirement: Lattice towers of any allowed height

Towers SHALL be lattice steel towers on concrete feet, with a crossarm carrying a saddle for each track rope and rollers for the haul rope. One tower design MUST cover every height from 15 to 60 m in 5 m steps, measured from the ground to the saddle, with the saddles exactly where the track ropes pass.

#### Scenario: Short and tall towers
- **WHEN** towers of 15 m and 60 m stand on the same line
- **THEN** both have the same crossarm and saddles, and the track ropes pass over the saddles of both

### Requirement: Cabins per size

Each type SHALL have its own cabin: a running carriage with wheels on the two track ropes, a hanger, and a glazed cabin with doors on both long sides and a standing point per person. Each cabin MUST have a door-open and a door-closed pose.

#### Scenario: Standing points
- **WHEN** the standing points of each cabin are counted
- **THEN** there are 80, 100 and 150

### Requirement: Ropes

The game SHALL draw two track ropes per track, following the sagging cabin path from station to station over the tower saddles, and the haul rope, generated from the line. The ropes MUST use the shared cable material.

#### Scenario: Ropes over a tower
- **WHEN** a cable car with one tower is viewed from the side
- **THEN** the track ropes sag between the supports and pass over the tower's saddles

### Requirement: Levels of detail and budgets

Every station, tower and cabin model SHALL have at least two levels of detail. At full detail a station MUST stay within 12,000 triangles, a 60 m tower within 3,000, and a cabin within 1,500. A 3,500 m cable car with 3 towers, both cabins and all ropes MUST stay within 45,000 triangles at full detail.

#### Scenario: Longest line budget
- **WHEN** the triangles of a 3,500 m cable car's stations, towers, cabins and ropes are counted at full detail
- **THEN** the total is at most 45,000

### Requirement: Alpine style and shared materials

Cable car models SHALL follow the game's art direction: low-to-mid poly, real proportions, painted steel, concrete and timber, and materials from the shared palette atlas, the shared snow-collecting material, the shared cable material and the shared tinted glass material only. Station roofs MUST collect snow like other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all cable car models are listed
- **THEN** they are only the palette atlas, the snow-collecting material, the cable material and the tinted glass material

#### Scenario: Snow on the roofs
- **WHEN** it snows on a cable car
- **THEN** snow builds up on the station roofs as it does on other buildings
