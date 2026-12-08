# gondola-models Specification

## Purpose

TBD - created by archiving change game-play-gondola-lift. Update Purpose after archive.

## Requirements

### Requirement: Real scale

Gondola models SHALL be modelled at real scale (1 unit = 1 m). The bullwheel diameter MUST equal the type's cable gauge. A Gondola 8 cabin MUST be 1.9–2.2 m wide and a Gondola 10 cabin 2.2–2.5 m, both 2.2–2.5 m high inside at the door. Two cabins passing each other on the up and down cables MUST be at least 1.5 m apart.

#### Scenario: Wheel matches the gauge
- **WHEN** a Gondola 10's top station is measured
- **THEN** its bullwheel is 7.0 m across and the two cables leave it 7.0 m apart

#### Scenario: Passing cabins
- **WHEN** two Gondola 10 cabins pass each other at the same point on the line
- **THEN** the gap between them is at least 1.5 m

### Requirement: Cabin rail and parking rail in the stations

Each station SHALL show the path a detached cabin takes: a rail from where it leaves the cable, through the unloading and boarding zones and round the turnaround, to where it rejoins the cable, with conveyor tyres along it. The rail MUST meet the cable exactly at the detach and attach points. The base station MUST also show a parking rail branching off the turnaround where spare cabins stand.

#### Scenario: Rail meets the cable
- **WHEN** a gondola station is viewed from the side at close range
- **THEN** the rail and tyres are visible along the cabin path and the rail ends on the cable line at both the detach and the attach point

### Requirement: Base and top station

Each gondola SHALL have a base station that is its drive station, with an enclosed hall over the whole cabin rail, the bullwheel, a machine room, an operator cabin and a level boarding platform with an entrance and an exit; and a top station that is its return station, with the same hall, rail and bullwheel, a tensioning carriage, an operator cabin and a platform with an exit.

#### Scenario: Base station parts visible
- **WHEN** a base station is viewed at close range
- **THEN** the hall, the bullwheel, the machine room, the operator cabin and the platform are each visible

### Requirement: Mid-station

A mid-station SHALL show a hall where both cables leave the line, run through on rails past platforms on both sides, and rejoin the line, without a bullwheel.

#### Scenario: Mid-station parts visible
- **WHEN** a mid-station is viewed at close range
- **THEN** the hall, the two through rails, the platforms on both sides and the cable leaving and rejoining the line on both sides are each visible

#### Scenario: Stations told apart
- **WHEN** the base, top and mid-station of one gondola are seen from the default game camera distance
- **THEN** the player can tell the three apart, and can tell a gondola station from a detachable chairlift terminal

### Requirement: Platform height

Along the boarding and unloading zones, the rail SHALL run at the height where a cabin's floor is level with the platform, within 0.05 m.

#### Scenario: Step-free boarding
- **WHEN** a cabin passes the boarding zone of a base station
- **THEN** its floor is level with the platform

### Requirement: Towers of any height

Towers SHALL be tubular steel masts on a concrete foundation with a ladder up to a crossarm that carries a sheave train under or over each cable, in two variants per tower, a **support** head and a **compression** head that put the cable at the same height. One tower design per type MUST cover every height from 8 to 40 m in 1 m steps, measured from the ground to the cable, with the sheaves exactly where the cable passes.

#### Scenario: Short and tall towers
- **WHEN** towers of 8 m and 40 m stand on the same line
- **THEN** both have the same crossarm and sheaves and the cable passes the sheaves of both

### Requirement: Cabins per type

Each type SHALL have its own cabin: a detachable grip, a hanger and an enclosed cabin with windows all round, two benches facing each other with as many sitting points as the type has seats, a ski holder on the outside, and sliding doors on one side. The doors MUST have two poses, **open** and **closed**, and the riders MUST be visible through the windows. The seat count MUST be readable from close range by the cabin's width.

#### Scenario: Sitting points
- **WHEN** a Gondola 10 cabin's sitting points are listed
- **THEN** there are ten, five on each bench

#### Scenario: Doors open
- **WHEN** a cabin is shown with its doors open
- **THEN** there is a clear opening at least 0.9 m wide onto the floor

### Requirement: Cabin colours

Every cabin SHALL be shown in one of six cabin colours taken from the shared palette atlas, on its body below the windows. All cabins of one lift MUST show the same colour. Changing the colour MUST NOT need a different mesh or material per colour.

#### Scenario: Colour change
- **WHEN** a lift's cabin colour is changed from the first to the fourth palette colour
- **THEN** every cabin of that lift shows the fourth colour and the material count does not change

### Requirement: Cable

The cable SHALL be drawn as one closed loop from the base bullwheel over every tower, through the mid-station if there is one, around the top bullwheel and back. It MUST stay visible as a thin dark line from the default game camera distance without flickering, and look the same as the other lifts' cables.

#### Scenario: Closed loop through a mid-station
- **WHEN** a gondola with a mid-station is viewed along its whole length
- **THEN** the cable runs continuously from base to top and back, through the mid-station hall on both sides, with no gaps

### Requirement: Levels of detail and budgets

Every station, tower and cabin model SHALL have at least two levels of detail. At full detail a base or top station MUST stay within 14,000 triangles, a mid-station within 12,000, a 40 m tower within 1,600 and a cabin within 700. A 5,000 m Gondola 10 with a mid-station, with all its towers, cabins and cable, MUST stay within 200,000 triangles at full detail.

#### Scenario: Longest gondola budget
- **WHEN** the triangles of a 5,000 m Gondola 10 with a mid-station are counted at full detail
- **THEN** the total is at most 200,000

### Requirement: Alpine style and shared materials

Gondola models SHALL follow the game's art direction: low-to-mid poly, real proportions, painted steel, and only the shared palette atlas, the shared snow-collecting material, the shared cable material and one shared tinted see-through material for the cabin windows. Station and cabin roofs MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all gondola models are listed
- **THEN** they are only the palette atlas, the snow-collecting material, the cable material and the window material
