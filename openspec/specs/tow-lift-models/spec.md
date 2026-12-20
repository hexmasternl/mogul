# tow-lift-models Specification

## Purpose

Defines what tow lifts look like in the world: base and top stations with an electric motor driving a bullwheel, support poles that carry both sides of the cable, button and T-bar carriers in an empty and a ridden pose, and the cable itself, at real scale in the game's alpine style, with levels of detail and snow on station roofs.

## Requirements

### Requirement: Real scale

Tow lift models SHALL be modelled at real scale (1 unit = 1 m). The bullwheel diameter MUST equal the type's cable gauge (2.5 m for the Button lift, 3.2 m for the T-bar), so the up and down cables leave the wheel exactly on their lines. The button disc MUST be 0.25 to 0.35 m across, and the T-bar's crossbar 0.9 to 1.1 m wide.

#### Scenario: Wheel matches the gauge
- **WHEN** a T-bar's top station is measured
- **THEN** its bullwheel is 3.2 m across and the two cables leave it 3.2 m apart

### Requirement: Stations with motor and bullwheel

Each type SHALL have a base station and a top station. Each station MUST show a horizontal bullwheel the cable runs around, a large electric motor with a gearbox that drives the wheel, the steel frame that holds them with bevelled edges and panel seams, a concrete base with a visible plinth and steps, and an operator hut with recessed windows, a door, a lamp above the door and a pitched roof.

#### Scenario: Station parts visible
- **WHEN** any station is viewed at close range
- **THEN** the bullwheel, the motor and gearbox, the frame, the concrete base with its plinth and steps, and the operator hut with its windows, door and lamp are each visible

### Requirement: Stations told apart

From the default game camera distance, a player SHALL be able to tell a base station from a top station, and a Button lift from a T-bar.

#### Scenario: Base and top told apart
- **WHEN** a base and a top station of the same type are seen from the default game camera distance
- **THEN** the base station is recognisable by its loading area

#### Scenario: Types told apart
- **WHEN** a Button lift and a T-bar base station stand side by side at the default game camera distance
- **THEN** a player can tell which is which

### Requirement: Support poles

Support poles SHALL be tubular steel masts on a concrete foundation with a bolted flange, with a ladder of rungs up the mast and a crossarm at the top that carries a sheave train under each cable, the up cable on one side and the down cable on the other, and a number plate. One pole design per type MUST cover every height from 4.5 to 10 m without stretched-looking details: the ladder rungs MUST keep the same spacing at every height, and the sheaves MUST sit exactly where the cable passes.

#### Scenario: Pole heights
- **WHEN** poles of 4.5 m and 10 m stand on the same line
- **THEN** both have the same crossarm, sheave trains and number plate, and the cable passes over the sheaves of both

#### Scenario: Rungs do not stretch
- **WHEN** the ladder rungs of a 4.5 m pole and a 10 m pole are measured
- **THEN** the rungs are the same distance apart on both

### Requirement: Carriers in two poses

The Button lift carrier SHALL be a telescopic rod with a round disc at the bottom, hanging from a spring box clamped to the cable. The T-bar carrier SHALL be an anchor-shaped bar with a seat on each side of its centre, hanging from a spring box on a retracting cord. Each carrier MUST have an **empty** pose, with the rod or cord pulled up short under the cable, and a **ridden** pose, with the rod or cord pulled out to rider height (disc or bar 0.6 to 0.9 m above the snow).

#### Scenario: Empty return side
- **WHEN** empty carriers come down the return cable
- **THEN** each hangs short under the cable with its disc or bar well clear of the snow

#### Scenario: Ridden pose
- **WHEN** a carrier is shown in its ridden pose on the up side
- **THEN** its disc or bar is between 0.6 and 0.9 m above the snow

#### Scenario: Carrier parts
- **WHEN** a carrier is viewed at close range
- **THEN** its clamp and spring box, its rod or cord and its disc or bar are each visible, and the disc or bar shows a dark rubber edge

### Requirement: Cable

The cable SHALL be drawn as one closed loop: up one side from the base bullwheel over the sheaves of every pole, around the top bullwheel, and back down the other side to the base bullwheel, sagging slightly between poles. Close up it MUST read as a round galvanised rope, lit on one side and shaded on the other, with a darker core line. It MUST stay visible as a thin line from the default game camera distance without flickering or breaking up, and MUST stay one draw call per lift.

#### Scenario: Closed loop
- **WHEN** a built tow lift is viewed along its whole length
- **THEN** the cable runs continuously around both bullwheels and over every pole on both sides, with no gaps

#### Scenario: Round rope close up
- **WHEN** the cable is viewed from the closest camera distance in daylight
- **THEN** it shows a lit side, a shaded side and a darker core line, not a flat band

#### Scenario: Visible from afar
- **WHEN** a tow lift is seen from the default game camera distance
- **THEN** the cable can be followed from station to station as an unbroken line

### Requirement: Levels of detail and budgets

Every station, pole and carrier model SHALL have at least two levels of detail. At full detail a station with its bullwheel MUST stay within 8,000 triangles including its snow geometry, a pole within 900 and a carrier within 200; the simplified level MUST stay within 30 % of the full level. A 1,500 m T-bar with all its stations, poles, carriers and cable MUST stay within 95,000 triangles at full detail.

#### Scenario: Longest T-bar budget
- **WHEN** the triangles of a 1,500 m T-bar's stations, poles, carriers and cable are counted at full detail
- **THEN** the total is at most 95,000

#### Scenario: Station budget
- **WHEN** a T-bar base station with its bullwheel is shown with heavy snow at full detail
- **THEN** it has no more than 8,000 triangles

### Requirement: Alpine style and shared materials

Tow lift models SHALL follow the look-and-feel standard: real proportions, bevelled painted steel, concrete bases, timber huts with pitched roofs. Colour MUST come from the shared palette atlas, surface detail from the shared detail atlas, numbers from the shared sign atlas, and ambient occlusion MUST be baked into vertex colour. No material or texture MAY belong to one model or one lift. The roofs of the operator huts MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all tow lift models are listed
- **THEN** they are only the shared detail materials, the shared snow-collecting material and the cable material

#### Scenario: Snow on hut roofs
- **WHEN** it snows on a built tow lift
- **THEN** snow builds up on the operator hut roofs as it does on other buildings

#### Scenario: Baked shading
- **WHEN** a station is seen in daylight from the closest camera distance
- **THEN** the corners under the hut eaves, under the ramp and where the frame meets the concrete base are darker than open faces

### Requirement: Station ramps, maze and tension weight

The base station SHALL show a timber start ramp with railings at the loading area at the bottom of the up side, maze barriers with posts at its entrance and a lift sign showing the lift's number. The top station SHALL show an exit ramp with railings and a rope tension weight.

#### Scenario: Base station entrance
- **WHEN** a base station is viewed at close range from the queue side
- **THEN** the start ramp with its railings, the maze barriers and the lift sign with the lift's number are visible

#### Scenario: Tension weight
- **WHEN** a top station is viewed at close range
- **THEN** a tension weight hanging in its guide frame and an exit ramp with railings are visible

### Requirement: Silhouette kept at the simplified level

At the simplified level, poles SHALL keep the mast, crossarm and both sheave trains, and carriers their head, rod or cord and disc or bar, because a lift line is seen whole from far away.

#### Scenario: Silhouette at the simplified level
- **WHEN** a pole and a carrier are shown at their simplified level
- **THEN** the pole shows its mast, crossarm and both sheave trains and the carrier shows its head, rod or cord and disc or bar

### Requirement: Lift and pole numbers

The lift sign of a tow lift SHALL show the lift's number, its position in the order the resort's lifts were built, and each pole's number plate MUST show the pole's position counted from the base station. The numbers MUST be set once when the lift is built and MUST NOT need a material or texture of their own.

#### Scenario: Second lift
- **WHEN** the player builds a T-bar as the resort's second lift
- **THEN** its lift sign shows the number 2

#### Scenario: Pole numbers
- **WHEN** the poles of a tow lift with five poles are viewed from the base station upwards
- **THEN** their number plates read 1 to 5 in that order

### Requirement: Heavy snow on stations

At Heavy snow, tow lift stations SHALL show a thick rounded snow cap on the hut roofs with an uneven lip that droops over the eaves, rounded snow on the ramp railings, the maze rails and the lift sign, and icicles under the hut eaves. Below Heavy they MUST show none of these. Station snow MUST NOT cover the ramps or the maze, and MUST NOT change the station footprint.

#### Scenario: Heavy station
- **WHEN** a base station is shown with Heavy snow
- **THEN** the hut roof carries a cap with a drooping lip, the railings and maze rails carry rounded snow and icicles hang under the hut eaves

#### Scenario: Moderate station
- **WHEN** a base station is shown with Moderate snow
- **THEN** it shows no icicles and no snow on the railings

### Requirement: Stations stay dark at night

Tow lift stations SHALL show no lit window, lamp or light pool at any time, and their build preview and thumbnail MUST show nothing lit.

#### Scenario: Night
- **WHEN** a built tow lift is viewed at 21:00
- **THEN** its hut windows and its lamp are not lit
