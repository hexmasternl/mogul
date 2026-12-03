# detachable-lift-models Specification

## Purpose

Defines what detachable chairlifts look like in the world: long base and top terminals where chairs run on a rail and tyre conveyor, towers of any height with support or compression heads, a chair per type with its restraint bar and optional weather cover in each pose, and the cable, at real scale in the game's alpine style, with levels of detail and snow on the roofs.

## Requirements

### Requirement: Real scale

Detachable chairlift models SHALL be modelled at real scale (1 unit = 1 m). The bullwheel diameter MUST equal the type's cable gauge. The chair seat MUST be 2.2–2.5 m wide for a Quad, 3.2–3.6 m for a Six and 4.3–4.8 m for an Eight. Two chairs passing each other on the up and down cables, with or without covers, MUST be at least 1.5 m apart.

#### Scenario: Wheel matches the gauge
- **WHEN** an Eight's return station is measured
- **THEN** its bullwheel is 6.8 m across and the two cables leave it 6.8 m apart

#### Scenario: Passing covered chairs
- **WHEN** two Eight chairs with covers pass each other at the same point on the line
- **THEN** the gap between them is at least 1.5 m

### Requirement: Chair rail and tyre conveyor in the stations

Each station SHALL show the path a detached chair takes: a rail from where the chair leaves the cable, round the turnaround, to where it rejoins the cable, with a row of conveyor tyres along it that carry the chair. The rail MUST meet the cable exactly at the detach and attach points, so a chair moves from one to the other without a jump.

#### Scenario: Rail meets the cable
- **WHEN** a base station is viewed from the side at close range
- **THEN** the rail and conveyor tyres are visible along the whole chair path and the rail ends on the cable line at both the detach and the attach point

### Requirement: Drive terminal at the base

Each detachable lift SHALL have a base terminal that is its drive station. It MUST show a roof covering the whole chair rail, the bullwheel, a machine room with motor and gearbox, an operator cabin with a window onto the loading zone, and a loading zone on the up side with a marked load line.

#### Scenario: Drive terminal parts visible
- **WHEN** a base terminal is viewed at close range
- **THEN** the terminal roof, the bullwheel, the conveyor tyres, the machine room, the operator cabin and the load line are each visible

### Requirement: Return terminal at the top

Each detachable lift SHALL have a top terminal that is its return station. It MUST show the same roof, rail, conveyor and bullwheel as the base, a tensioning carriage that holds the bullwheel and keeps the cable tight, an operator cabin, and an unloading ramp on the up side that slopes away from the line.

#### Scenario: Return terminal parts visible
- **WHEN** a top terminal is viewed at close range
- **THEN** the terminal roof, the bullwheel on its tensioning carriage, the conveyor tyres, the operator cabin and the unloading ramp are each visible

### Requirement: Terminals told apart

A player SHALL be able to tell, from the default game camera distance, a detachable terminal from a fixed-grip chairlift station, and a base terminal from a top terminal. Detachable terminals MUST look longer and more enclosed than fixed-grip stations, with one roof over the whole chair rail.

#### Scenario: Detachable and fixed-grip told apart
- **WHEN** a detachable base terminal and a fixed-grip chairlift base station stand side by side
- **THEN** the detachable terminal is recognisable by its long enclosed roof and the chairs bunched up inside it

#### Scenario: Base and top told apart
- **WHEN** a base and a top terminal of the same lift are seen from the default game camera distance
- **THEN** the base is recognisable by its loading zone and machine room, the top by its unloading ramp

### Requirement: Station loading height

Along the loading and unloading zones, the rail SHALL run at the height where a chair's seat is 0.45–0.55 m above the loading zone and above the unloading ramp at its top edge.

#### Scenario: Seat height at the load line
- **WHEN** a chair passes the load line of a base terminal
- **THEN** its seat is between 0.45 and 0.55 m above the loading zone

### Requirement: Towers of any height

Towers SHALL be tubular steel masts on a concrete foundation, with a ladder up to a crossarm that carries a sheave train under or over each cable. One tower design per type MUST cover every height from 6 to 25 m in 1 m steps, measured from the ground to the cable, with ladder rungs at the same spacing at every height and the sheaves exactly where the cable passes.

#### Scenario: Short and tall towers
- **WHEN** towers of 6 m and 25 m stand on the same line
- **THEN** both have the same crossarm and sheaves, the ladder rungs are equally spaced on both, and the cable passes the sheaves of both

### Requirement: Support and compression heads

Each tower SHALL have a **support** head, where the cable rests on the sheaves, or a **compression** head, where the sheaves sit above the cable and hold it down. Both heads MUST fit the same mast and put the cable at the same height above the ground.

#### Scenario: Compression tower
- **WHEN** a tower has a compression head
- **THEN** its sheaves are above the cable and the cable passes under them at the tower's height

### Requirement: Chairs per type

Each type SHALL have its own chair: a detachable grip, a hanger down to the seat, a padded seat and backrest with as many places as the type has seats, and one restraint bar with a footrest across the whole chair. Each place MUST have a fixed sitting point where a rider can later be placed. The seat count MUST be readable from the default game camera distance.

#### Scenario: Seat count readable
- **WHEN** a Quad, a Six and an Eight chair are seen from the default game camera distance
- **THEN** the player can tell them apart by their width and number of places

#### Scenario: Sitting points
- **WHEN** an Eight chair's sitting points are listed
- **THEN** there are eight, one in the middle of each place

### Requirement: Restraint bar up and down

Each chair SHALL have its restraint bar in one of two poses: **up**, raised above the backrest, and **down**, lowered in front of the seat at lap height with the footrest under it.

#### Scenario: Bar down
- **WHEN** a chair is shown with its bar down
- **THEN** the bar is in front of the seat at lap height and the footrest is below it

### Requirement: Weather cover

Each type SHALL have a chair variant with a weather cover: a tinted, see-through hood across the whole chair. **Open**, the cover sits raised above and behind the backrest; **closed**, it comes down in front of the riders to the footrest and encloses the seat. The riders MUST stay visible through a closed cover. Covers MUST only be shown on lifts that have them fitted.

#### Scenario: Closed cover
- **WHEN** a covered chair is shown with its cover closed
- **THEN** the hood encloses the front of the seat down to the footrest and the sitting points can be seen through it

#### Scenario: Covered and open lifts told apart
- **WHEN** a lift with covers and one without are seen from the default game camera distance
- **THEN** the player can tell which one has covers by the coloured hoods on its chairs

### Requirement: Cable

The cable SHALL be drawn as one closed loop: up one side from the base bullwheel over the sheaves of every tower, around the top bullwheel, and back down the other side. It MUST stay visible as a thin dark line from the default game camera distance without flickering or breaking up, and look the same as the other lifts' cables.

#### Scenario: Closed loop
- **WHEN** a detachable lift is viewed along its whole length
- **THEN** the cable runs continuously around both bullwheels and past every tower on both sides, with no gaps

### Requirement: Levels of detail and budgets

Every terminal, tower and chair model SHALL have at least two levels of detail. At full detail a terminal MUST stay within 10,000 triangles, a 25 m tower within 1,200, a chair within 320 (Quad), 400 (Six) or 480 (Eight) without a cover and 440, 560 or 680 with one. A 3,000 m Eight with covers, with all its towers, chairs and cable, MUST stay within 160,000 triangles at full detail.

#### Scenario: Longest Eight budget
- **WHEN** the triangles of a 3,000 m covered Eight's terminals, towers, chairs and cable are counted at full detail
- **THEN** the total is at most 160,000

### Requirement: Alpine style and shared materials

Detachable models SHALL follow the game's art direction: low-to-mid poly, real proportions, painted steel, and materials from the shared palette atlas, the shared snow-collecting material, the shared cable material and one shared tinted see-through material for the covers only. The terminal and cabin roofs MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all detachable models are listed
- **THEN** they are only the palette atlas, the snow-collecting material, the cable material and the cover material

#### Scenario: Snow on the roofs
- **WHEN** it snows on a detachable lift
- **THEN** snow builds up on the terminal roofs and cabin roofs as it does on other buildings
