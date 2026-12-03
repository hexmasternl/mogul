# chair-lift-models Specification

## Purpose

Defines what fixed-grip chairlifts look like in the world: a drive station at the base and a return station at the top, towers of any height with support or compression sheaves, a chair per type with its restraint bar up or down, and the cable, at real scale in the game's alpine style, with levels of detail and snow on the roofs.

## Requirements

### Requirement: Real scale

Chairlift models SHALL be modelled at real scale (1 unit = 1 m). The bullwheel diameter MUST equal the type's cable gauge, so the up and down cables leave the wheel exactly on their lines. The chair seat MUST be 1.1–1.3 m wide for a Double, 1.6–1.9 m for a Triple and 2.1–2.5 m for a Quad. Two chairs passing each other on the up and down cables MUST be at least 1.5 m apart.

#### Scenario: Wheel matches the gauge
- **WHEN** a Quad's return station is measured
- **THEN** its bullwheel is 5.2 m across and the two cables leave it 5.2 m apart

#### Scenario: Passing chairs
- **WHEN** two Triple chairs pass each other at the same point on the line
- **THEN** the gap between them is at least 1.5 m

### Requirement: Drive station at the base

Each chairlift SHALL have a base station that is its drive station. It MUST show the horizontal bullwheel on a steel portal under a canopy roof, a machine house with a large electric motor and gearbox driving the wheel, an operator hut with a pitched roof and a window onto the loading area, and a loading area on the up side with a marked load line where riders would sit down.

#### Scenario: Drive station parts visible
- **WHEN** a base station is viewed at close range
- **THEN** the bullwheel, the canopy roof, the motor and gearbox, the operator hut and the load line are each visible

### Requirement: Return station at the top

Each chairlift SHALL have a top station that is its return station. It MUST show the same bullwheel, portal and canopy roof as the base, a counterweight tower that keeps the cable tight, an operator hut with a pitched roof, and an unloading ramp on the up side that slopes away from the line.

#### Scenario: Return station parts visible
- **WHEN** a top station is viewed at close range
- **THEN** the bullwheel, the canopy roof, the counterweight tower, the operator hut and the unloading ramp are each visible

### Requirement: Stations told apart

A player SHALL be able to tell, from the default game camera distance, a chairlift station from a tow lift station, and a base station from a top station. Chairlift stations MUST look more built-up than tow lift stations: a canopy over the bullwheel and a separate machine house or counterweight tower.

#### Scenario: Base and top told apart
- **WHEN** a base and a top station of the same chairlift are seen from the default game camera distance
- **THEN** the base is recognisable by its loading area and machine house, the top by its counterweight tower and unloading ramp

#### Scenario: Chairlift and tow lift told apart
- **WHEN** a chairlift base station and a T-bar base station stand side by side
- **THEN** the chairlift station is recognisable by its canopy roof and larger structure

### Requirement: Station loading height

At each station, the cable SHALL run at the height where a chair's seat is 0.45–0.55 m above the loading area at the load line and above the unloading ramp at its top edge, so riders could sit down and stand up at the speed the chair passes.

#### Scenario: Seat height at the load line
- **WHEN** a chair passes the load line of a base station
- **THEN** its seat is between 0.45 and 0.55 m above the loading area

### Requirement: Towers of any height

Towers SHALL be tubular steel masts on a concrete foundation, with a ladder up to a crossarm that carries a sheave train under each cable. One tower design per type MUST cover every height from 6 to 20 m in 1 m steps, measured from the ground to the cable, without stretched-looking details: the ladder rungs keep the same spacing at every height. The sheaves MUST sit exactly where the cable passes.

#### Scenario: Short and tall towers
- **WHEN** towers of 6 m and 20 m stand on the same line
- **THEN** both have the same crossarm and sheaves, the ladder rungs are equally spaced on both, and the cable passes over the sheaves of both

### Requirement: Support and compression heads

Each tower SHALL have one of two heads: a **support** head, where the cable rests on top of the sheaves, and a **compression** head, where the sheaves sit above the cable and hold it down. Both heads MUST fit the same mast and put the cable at the same height above the ground.

#### Scenario: Compression tower
- **WHEN** a tower has a compression head
- **THEN** its sheaves are above the cable and the cable passes under them at the tower's height

### Requirement: Chairs per type

Each type SHALL have its own chair: a grip clamped to the cable, a hanger down to the seat, a seat and backrest with as many places as the type has seats, and one restraint bar with a footrest across the whole chair. Each place MUST have a fixed sitting point where a rider can later be placed. The seat count MUST be readable from the default game camera distance.

#### Scenario: Seat count readable
- **WHEN** a Double, a Triple and a Quad chair are seen from the default game camera distance
- **THEN** the player can tell them apart by their width and number of places

#### Scenario: Sitting points
- **WHEN** a Triple chair's sitting points are listed
- **THEN** there are three, one in the middle of each place

### Requirement: Restraint bar up and down

Each chair SHALL have its restraint bar in one of two poses: **up**, raised above the backrest, and **down**, lowered in front of the seat with the footrest under it. The game MUST be able to show any chair in either pose.

#### Scenario: Bar down
- **WHEN** a chair is shown with its bar down
- **THEN** the bar is in front of the seat at lap height and the footrest is below it

### Requirement: Cable

The cable SHALL be drawn as one closed loop: up one side from the base bullwheel over the sheaves of every tower, around the top bullwheel, and back down the other side to the base bullwheel. It MUST stay visible as a thin dark line from the default game camera distance without flickering or breaking up, and look the same as the tow lift cable.

#### Scenario: Closed loop
- **WHEN** a chairlift is viewed along its whole length
- **THEN** the cable runs continuously around both bullwheels and past every tower on both sides, with no gaps

### Requirement: Levels of detail and budgets

Every station, tower and chair model SHALL have at least two levels of detail. At full detail a station MUST stay within 6,000 triangles, a 20 m tower within 900, and a chair within 220 (Double), 260 (Triple) or 300 (Quad). A 2,000 m Quad with all its towers, chairs and cable MUST stay within 90,000 triangles at full detail.

#### Scenario: Longest Quad budget
- **WHEN** the triangles of a 2,000 m Quad's stations, towers, chairs and cable are counted at full detail
- **THEN** the total is at most 90,000

### Requirement: Alpine style and shared materials

Chairlift models SHALL follow the game's art direction: low-to-mid poly, real proportions, painted steel, timber huts with pitched roofs, and materials from the shared palette atlas, the shared snow-collecting material and the shared cable material only. The canopy roofs and hut roofs MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all chairlift models are listed
- **THEN** they are only the shared palette atlas, the shared snow-collecting material and the cable material

#### Scenario: Snow on the roofs
- **WHEN** it snows on a chairlift
- **THEN** snow builds up on the canopy roofs and the operator hut roofs as it does on other buildings
