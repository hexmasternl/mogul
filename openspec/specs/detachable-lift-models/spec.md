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

Each detachable lift SHALL have a base terminal that is its drive station. It MUST show a concrete base with a visible plinth and steps; a clad steel structure with bevelled edges and panel seams under one curved roof covering the whole chair rail; the chair rail and conveyor tyres visible underneath the cladding; the bullwheel, housed but visible; a machine room with motor and gearbox; a glazed operator cabin with a window onto the loading zone, a door and a light above the door; a garage door in the terminal's back wall; a loading zone on the up side with a marked load line, railings and maze barriers at the entrance; and a lift sign with the lift's number.

#### Scenario: Drive terminal parts visible
- **WHEN** a base terminal is viewed at close range
- **THEN** the curved terminal roof, the cladding with its panel seams, the bullwheel, the conveyor tyres under the cladding, the machine room, the glazed operator cabin with its door and door light, the garage door, the load line, the maze barriers and the lift sign are each visible

#### Scenario: Rail visible under the cladding
- **WHEN** a base terminal is seen from the default game camera distance with chairs running
- **THEN** the chairs on the rail can be seen under the cladding as they slow down and speed up

### Requirement: Return terminal at the top

Each detachable lift SHALL have a top terminal that is its return station. It MUST show the same base, cladding, curved roof, rail, conveyor and bullwheel as the base terminal, a tensioning carriage that holds the bullwheel and keeps the cable tight, a glazed operator cabin with a window onto the unloading ramp, a door and a light above the door, a garage door in the back wall, a lift sign with the lift's number, and an unloading ramp on the up side with railings that slopes away from the line.

#### Scenario: Return terminal parts visible
- **WHEN** a top terminal is viewed at close range
- **THEN** the curved terminal roof, the bullwheel on its tensioning carriage, the conveyor tyres, the glazed operator cabin, the garage door, the lift sign and the unloading ramp with its railings are each visible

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

Towers SHALL be tapered tubular steel masts on a concrete foundation, built from the same tower parts as the fixed-grip chairlifts in a heavier version: a ladder up to a work platform under a crossarm that carries a sheave train with individual wheels under or over each cable. One tower design per type MUST cover every height from 6 to 25 m in 1 m steps, measured from the ground to the cable, with ladder rungs at the same spacing at every height and the sheaves exactly where the cable passes. A detachable tower MUST look heavier than a fixed-grip tower of the same height.

#### Scenario: Short and tall towers
- **WHEN** towers of 6 m and 25 m stand on the same line
- **THEN** both have the same crossarm, work platform and sheaves, the ladder rungs are equally spaced on both, and the cable passes the sheaves of both

#### Scenario: Heavier than fixed-grip
- **WHEN** a detachable tower and a fixed-grip chairlift tower of the same height stand side by side
- **THEN** the detachable tower has the thicker mast, the longer crossarm and more wheels per sheave train

### Requirement: Support and compression heads

Each tower SHALL have a **support** head, where the cable rests on the sheaves, or a **compression** head, where the sheaves sit above the cable and hold it down. Both heads MUST fit the same mast and put the cable at the same height above the ground.

#### Scenario: Compression tower
- **WHEN** a tower has a compression head
- **THEN** its sheaves are above the cable and the cable passes under them at the tower's height

### Requirement: Chairs per type

Each type SHALL have its own chair: a detachable grip with its running wheels, a hanger down to the seat, an upholstered seat cushion and backrest cushion for each place, armrests at both ends, and one padded restraint bar with a footrest across the whole chair. Each place MUST have a fixed sitting point where a rider can later be placed. The seat count MUST be readable from the default game camera distance.

#### Scenario: Seat count readable
- **WHEN** a Quad, a Six and an Eight chair are seen from the default game camera distance
- **THEN** the player can tell them apart by their width and number of places

#### Scenario: Sitting points
- **WHEN** an Eight chair's sitting points are listed
- **THEN** there are eight, one in the middle of each place

#### Scenario: Upholstery at close range
- **WHEN** a chair is viewed at close range
- **THEN** each place shows its own seat and backrest cushion, the armrests are visible at both ends and the restraint bar is padded

### Requirement: Restraint bar up and down

Each chair SHALL have its restraint bar in one of two poses: **up**, raised above the backrest, and **down**, lowered in front of the seat at lap height with the footrest under it.

#### Scenario: Bar down
- **WHEN** a chair is shown with its bar down
- **THEN** the bar is in front of the seat at lap height and the footrest is below it

### Requirement: Weather cover

Each type SHALL have a chair variant with a weather cover: a smoked, see-through glass hood across the whole chair, held in a visible steel frame along its edges. **Open**, the cover sits raised above and behind the backrest; **closed**, it comes down in front of the riders to the footrest and encloses the seat. The frame MUST move with the hood. The riders MUST stay visible through a closed cover. Covers MUST only be shown on lifts that have them fitted.

#### Scenario: Closed cover
- **WHEN** a covered chair is shown with its cover closed
- **THEN** the hood encloses the front of the seat down to the footrest, its frame is visible along the edges and the sitting points can be seen through it

#### Scenario: Covered and open lifts told apart
- **WHEN** a lift with covers and one without are seen from the default game camera distance
- **THEN** the player can tell which one has covers by the tinted, framed hoods on its chairs

### Requirement: Cable

The cable SHALL be drawn as one closed loop: up one side from the base bullwheel over the sheaves of every tower, around the top bullwheel, and back down the other side. It MUST stay visible as a thin dark line from the default game camera distance without flickering or breaking up, and look the same as the other lifts' cables.

#### Scenario: Closed loop
- **WHEN** a detachable lift is viewed along its whole length
- **THEN** the cable runs continuously around both bullwheels and past every tower on both sides, with no gaps

### Requirement: Levels of detail and budgets

Every terminal, tower and chair model SHALL have at least two levels of detail, the simplified level within 30 % of the triangles of the detailed one. At full detail a terminal MUST stay within 18,000 triangles including its bullwheel and snow geometry, a 25 m tower within 1,800, and a chair within 600 (Quad), 700 (Six) or 800 (Eight) without a cover and 800, 900 or 1,000 with one. A 3,000 m Eight with covers, with all its terminals, towers, chairs and cable, MUST stay within 260,000 triangles at full detail. The simplified level MUST keep the terminal shell, the towers as mast plus crossarm and the chairs as seat plus hanger, so the line keeps its silhouette from far away.

#### Scenario: Longest Eight budget
- **WHEN** the triangles of a 3,000 m covered Eight's terminals, towers, chairs and cable are counted at full detail
- **THEN** the total is at most 260,000

#### Scenario: Chair budget
- **WHEN** the detailed covered Eight chair with its cover closed is counted
- **THEN** it has no more than 1,000 triangles

#### Scenario: Line silhouette at the simplified level
- **WHEN** a detachable line is drawn at its simplified level
- **THEN** each tower shows its mast and crossarm and each chair its seat and hanger

### Requirement: Alpine style and shared materials

Detachable models SHALL follow the game's art direction and the look-and-feel standard: real proportions, painted steel, clean cladding and glass, bevelled edges and modelled depth where it reads, and baked shading that darkens corners, the underside of the roof and the foot of the terminal. Colour MUST come only from the shared palette atlas and surface detail only from the shared detail atlas; the models MUST use only the shared detail materials (palette and snow-collecting), the shared cable material and one shared tinted see-through material for the cover hoods. The terminal and cabin roofs MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all detachable models are listed
- **THEN** they are only the shared detail materials, the cable material and the cover material, and no material belongs to one model only

#### Scenario: Snow on the roofs
- **WHEN** it snows on a detachable lift
- **THEN** snow builds up on the terminal roofs and cabin roofs as it does on other buildings

#### Scenario: Baked shading
- **WHEN** a terminal is seen in daylight from the default game camera
- **THEN** the area under the roof, the corners of the cladding and the foot of the walls are darker than open cladding faces

### Requirement: Heavy snow on the terminals

At Heavy snow, each terminal SHALL show a thick snow cap on its curved roof with an uneven lip that droops over the long roof edges, a cap on the operator cabin roof, rounded snow on ramp railings and maze barriers, and icicles under the cabin eaves. The loading zone, the unloading ramp and the chair path MUST stay clear of snow banks. Below Heavy the terminal MUST show no icicles.

#### Scenario: Heavy cap follows the curved roof
- **WHEN** a terminal is shown with Heavy snow
- **THEN** the roof snow follows the curve of the roof, has visible thickness and its lip hangs over the roof edges

#### Scenario: Zones stay clear
- **WHEN** a base terminal is shown with Heavy snow
- **THEN** no snow bank lies in the loading zone or on the chair path

### Requirement: Terminals stay dark at night

Detachable terminals SHALL stay dark at night like other lift stations: the operator cabin glazing keeps its daytime look and the light above the cabin door is not lit. Build thumbnails and placement previews MUST show no lit parts.

#### Scenario: Terminal at night
- **WHEN** a detachable base terminal is seen at 21:00
- **THEN** its cabin windows and door light do not glow
