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

Each type SHALL have a base station and a top station. Each station MUST show a horizontal bullwheel the cable runs around, a large electric motor with a gearbox that drives the wheel, the steel frame that holds them, and a small operator hut with a pitched roof. The base station MUST also show a loading area at the bottom of the up side.

#### Scenario: Station parts visible
- **WHEN** any station is viewed at close range
- **THEN** the bullwheel, the motor and gearbox, the frame and the operator hut are each visible

### Requirement: Stations told apart

From the default game camera distance, a player SHALL be able to tell a base station from a top station, and a Button lift from a T-bar.

#### Scenario: Base and top told apart
- **WHEN** a base and a top station of the same type are seen from the default game camera distance
- **THEN** the base station is recognisable by its loading area

#### Scenario: Types told apart
- **WHEN** a Button lift and a T-bar base station stand side by side at the default game camera distance
- **THEN** a player can tell which is which

### Requirement: Support poles

Support poles SHALL be steel masts on a concrete foundation, with a crossarm at the top that carries a set of pulleys under each cable, the up cable on one side and the down cable on the other. One pole design per type MUST cover every height from 4.5 to 10 m without stretched-looking details, and the pulleys MUST sit exactly where the cable passes.

#### Scenario: Pole heights
- **WHEN** poles of 4.5 m and 10 m stand on the same line
- **THEN** both have the same crossarm and pulleys, and the cable passes over the pulleys of both

### Requirement: Carriers in two poses

The Button lift carrier SHALL be a pole with a round disc at the bottom, hanging from a spring box clamped to the cable. The T-bar carrier SHALL be an anchor-shaped bar with a seat on each side of its centre, hanging from a spring box on a retracting cord. Each carrier MUST have an **empty** pose, with the pole or cord pulled up short under the cable, and a **ridden** pose, with the pole or cord pulled out to rider height (disc or bar 0.6 to 0.9 m above the snow).

#### Scenario: Empty return side
- **WHEN** empty carriers come down the return cable
- **THEN** each hangs short under the cable with its disc or bar well clear of the snow

#### Scenario: Ridden pose
- **WHEN** a carrier is shown in its ridden pose on the up side
- **THEN** its disc or bar is between 0.6 and 0.9 m above the snow

### Requirement: Cable

The cable SHALL be drawn as one closed loop: up one side from the base bullwheel over the pulleys of every pole, around the top bullwheel, and back down the other side to the base bullwheel. It MUST stay visible as a thin dark line from the default game camera distance without flickering or breaking up.

#### Scenario: Closed loop
- **WHEN** a built tow lift is viewed along its whole length
- **THEN** the cable runs continuously around both bullwheels and over every pole on both sides, with no gaps

#### Scenario: Visible from afar
- **WHEN** a tow lift is seen from the default game camera distance
- **THEN** the cable can be followed from station to station as an unbroken line

### Requirement: Levels of detail and budgets

Every station, pole and carrier model SHALL have at least two levels of detail. At full detail a station MUST stay within 4,000 triangles, a pole within 600 and a carrier within 150. A 1,500 m T-bar with all its poles and carriers MUST stay within 60,000 triangles at full detail.

#### Scenario: Longest T-bar budget
- **WHEN** the triangles of a 1,500 m T-bar's stations, poles, carriers and cable are counted at full detail
- **THEN** the total is at most 60,000

### Requirement: Alpine style and shared materials

Tow lift models SHALL follow the game's art direction: low-to-mid poly, real proportions, painted steel, timber huts with pitched roofs, and materials from the shared palette atlas plus one shared cable material. The roofs of the operator huts MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all tow lift models are listed
- **THEN** they are only the shared palette atlas, the shared snow-collecting material and the cable material

#### Scenario: Snow on hut roofs
- **WHEN** it snows on a built tow lift
- **THEN** snow builds up on the operator hut roofs as it does on other buildings
