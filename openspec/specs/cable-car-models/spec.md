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

Each cable car SHALL have a base station built as a heavy concrete and steel building, with a boarding hall with a large window front of recessed glazing with mullions, a cantilevered platform on the line side where the cabin docks, a platform on each track at cabin floor height, a drive room with the haul rope bullwheel, a counterweight shaft for the track ropes with the counterweights and their deflection sheaves visible, a queue entrance with maze barriers and posts, a glazed operator cabin with windows, a door and a lamp, the lift sign with the lift's number and the station name board. The station MUST stand on a concrete base with a visible plinth and steps, and its steel frame and cladding MUST show bevelled edges and panel seams. All parts MUST stay inside the base station's footprint, with the cabin stop point, the platform height and the saddle height unchanged.

#### Scenario: Base parts visible
- **WHEN** a base station is viewed at close range
- **THEN** the boarding hall with its window front, the cantilevered platform, both platforms, the drive room with its bullwheel, the counterweight shaft with its counterweights, the entrance with maze barriers, the operator cabin and the lift sign are each visible

#### Scenario: Station keeps its footprint
- **WHEN** the extent of a converted base station is measured
- **THEN** it lies inside x −9..+9 m and y −22..+8 m, the cabins stop at the line point and the saddles are 6 m above the platform as before

### Requirement: Top station on a rock plinth

Each cable car SHALL have a top station built as a heavy concrete and steel building standing on a concrete and rock plinth that follows the ground under it, with a cantilevered platform on the line side, a platform on each track, the track rope anchorage shown as massive drums with the ropes wound round them, a viewing terrace with railings, a glazed operator cabin with windows, a door and a lamp, the lift sign with the lift's number and an exit. The plinth MUST reach the ground on every side for any top station ground the line accepts, and its surface MUST show concrete or rubble stone at real-world scale with darkening towards the ground.

#### Scenario: Station on steep rock
- **WHEN** a top station stands on 40° ground with 22 m height difference across its footprint
- **THEN** the plinth meets the ground on every side with no gap and the platforms are level

#### Scenario: Anchorage drums visible
- **WHEN** a top station is viewed at close range from the side away from the line
- **THEN** the track ropes are seen wound round the anchorage drums

#### Scenario: Plinth texture at real scale
- **WHEN** a top station stands on a plinth 4 m high and another on a plinth 20 m high
- **THEN** the stone or concrete texture of both plinths has the same size per metre

### Requirement: Stations told apart

A player SHALL be able to tell, from the default game camera distance, a cable car station from every other lift station, and its base station from its top station.

#### Scenario: Base and top told apart
- **WHEN** a base and a top station of the same cable car are seen from the default game camera distance
- **THEN** the base is recognisable by its boarding hall, the top by its plinth and viewing terrace

### Requirement: Lattice towers of any allowed height

Towers SHALL be lattice steel towers of angle-profile legs and braces with gusset plates at the nodes, standing on concrete feet with bolted base plates, with a crossarm carrying a curved rope saddle for each track rope, rollers for the haul rope, a service ladder running up the shaft and a work platform with railings at the head. One tower design MUST cover every height from 15 to 60 m in 5 m steps, measured from the ground to the saddle, with the saddles exactly where the track ropes pass, and the ladder rung spacing MUST be the same at every height.

#### Scenario: Short and tall towers
- **WHEN** towers of 15 m and 60 m stand on the same line
- **THEN** both have the same crossarm, saddles, rollers and head platform, the ladder runs from the feet to the head on both, and the track ropes pass over the saddles of both

### Requirement: Cabins per size

Each type SHALL have its own cabin: a large rounded box with bevelled corners, a dark window band of tinted glass in a frame, an external roof platform with a railing, a hanger up to a running carriage whose wheels run on the two track ropes, doors on both long sides and a standing point per person. Riders MUST remain visible through the window band. Each cabin MUST have a door-open and a door-closed pose.

#### Scenario: Standing points
- **WHEN** the standing points of each cabin are counted
- **THEN** there are 80, 100 and 150

#### Scenario: Cabin parts visible
- **WHEN** a cabin is viewed at close range
- **THEN** the window band, the roof platform with its railing, the hanger, the carriage and its wheels resting on the track ropes are each visible

### Requirement: Ropes

The game SHALL draw two track ropes per track, following the sagging cabin path from station to station over the tower saddles, and the haul rope, generated from the line. The ropes MUST use the shared cable material.

#### Scenario: Ropes over a tower
- **WHEN** a cable car with one tower is viewed from the side
- **THEN** the track ropes sag between the supports and pass over the tower's saddles

### Requirement: Levels of detail and budgets

Every station, tower and cabin model SHALL have at least two levels of detail, with the simplified level within 30 % of the triangles of full detail. At full detail a station including its bullwheel MUST stay within 24,000 triangles, a 60 m tower within 4,500, and a cabin with its doors within 3,500. A 3,500 m cable car with 3 towers, both cabins and all ropes MUST stay within 80,000 triangles at full detail. The game's frame budgets MUST still be met with these models.

#### Scenario: Part budgets
- **WHEN** the triangles of each station, a 60 m tower and each cabin with doors are counted at full detail
- **THEN** they are at most 24,000, 4,500 and 3,500

#### Scenario: Longest line budget
- **WHEN** the triangles of a 3,500 m cable car's stations, towers, cabins and ropes are counted at full detail
- **THEN** the total is at most 80,000

### Requirement: Alpine style and shared materials

Cable car models SHALL follow the look-and-feel standard: real proportions, bevelled hard edges, painted and galvanised steel, concrete and glass with surface detail at real-world scale from the shared detail atlas, and baked ambient occlusion with light weathering. They MUST use only the shared detail materials (palette and snow-collecting roof), the shared cable material and the shared tinted glass material. Station roofs MUST collect snow like other buildings, and at the heaviest snow level the stations MUST show a rounded, uneven, overhanging snow lip on every roof, snow on railings and the viewing terrace, and icicles under the eaves. Towers and cabins MUST NOT carry modelled snow.

#### Scenario: Shared materials
- **WHEN** the materials used by all cable car models are listed
- **THEN** they are only the shared detail materials, the cable material and the tinted glass material

#### Scenario: Snow on the roofs
- **WHEN** it snows on a cable car
- **THEN** snow builds up on the station roofs as it does on other buildings

#### Scenario: Heavy snow on a station
- **WHEN** a cable car station is viewed at close range in Heavy snow
- **THEN** every station roof has an overhanging snow lip, the railings carry snow and icicles hang under the eaves, while towers and cabins show no modelled snow

### Requirement: Line silhouette at the simplified level

At the simplified level of detail, a cable car SHALL keep its silhouette: stations keep their shell, cantilevered platform and window front, towers keep the lattice shaft and the head with its saddles, and cabins keep their shape, window band and carriage.

#### Scenario: Line seen from afar
- **WHEN** a cable car is viewed from the default game camera at 350 m
- **THEN** both stations, every tower with its head and both cabins with their window band are recognisable

### Requirement: Cable car stays dark at night

Cable car stations, towers and cabins SHALL show no lit windows, lamps or light pools at night; the lamp over the operator door is modelled but never lit. Build thumbnails and placement previews MUST show nothing lit.

#### Scenario: Station at night
- **WHEN** a cable car is viewed at 21:00
- **THEN** no part of its stations, towers or cabins glows
