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

A mid-station SHALL show a hall where both cables leave the line, run through on rails past platforms on both sides, and rejoin the line, without a bullwheel. At the detailed level it MUST use the same steel frame, roof and plinth as the base and top station in a lighter, open form, with open or partly glazed sides and a turnstile line at each platform's entrance.

#### Scenario: Mid-station parts visible
- **WHEN** a mid-station is viewed at close range
- **THEN** the hall, the two through rails, the platforms on both sides and the cable leaving and rejoining the line on both sides are each visible

#### Scenario: Stations told apart
- **WHEN** the base, top and mid-station of one gondola are seen from the default game camera distance
- **THEN** the player can tell the three apart, and can tell a gondola station from a detachable chairlift terminal

#### Scenario: Open mid-station
- **WHEN** a mid-station is viewed from the side at 150 m
- **THEN** the through rails and the cabins on them are visible through its open sides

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

Every cabin SHALL be shown in one of six cabin colours taken from the shared palette atlas, on its body below the windows. All cabins of one lift MUST show the same colour. Changing the colour MUST NOT need a different mesh or material per colour, and the body MUST keep its surface detail and baked shading in every colour.

#### Scenario: Colour change
- **WHEN** a lift's cabin colour is changed from the first to the fourth palette colour
- **THEN** every cabin of that lift shows the fourth colour and the material count does not change

#### Scenario: Detail in every colour
- **WHEN** cabins of two lifts in different colours are viewed side by side at close range
- **THEN** both bodies show the same panel detail and shading, differing only in colour

### Requirement: Cable

The cable SHALL be drawn as one closed loop from the base bullwheel over every tower, through the mid-station if there is one, around the top bullwheel and back. It MUST stay visible as a thin dark line from the default game camera distance without flickering, and look the same as the other lifts' cables: round, galvanised with a darker core line, with a slight sag between towers.

#### Scenario: Closed loop through a mid-station
- **WHEN** a gondola with a mid-station is viewed along its whole length
- **THEN** the cable runs continuously from base to top and back, through the mid-station hall on both sides, with no gaps

### Requirement: Levels of detail and budgets

Every station, tower and cabin model SHALL have at least two levels of detail, the simplified level within 30% of the detailed level. At full detail, including snow, a base or top station MUST stay within 24,000 triangles, a mid-station within 20,000, a 40 m tower within 2,400 and a cabin within 1,400. A 5,000 m Gondola 10 with a mid-station, with all its towers, cabins and cable, MUST stay within 340,000 triangles at full detail.

#### Scenario: Longest gondola budget
- **WHEN** the triangles of a 5,000 m Gondola 10 with a mid-station are counted at full detail
- **THEN** the total is at most 340,000

#### Scenario: Piece budgets
- **WHEN** the triangle report of the gondola models is made
- **THEN** every station is within 24,000, every mid-station within 20,000, the 40 m tower within 2,400 and every cabin within 1,400 at full detail, and each simplified level is within 30% of its detailed level

### Requirement: Alpine style and shared materials

Gondola models SHALL use only the shared palette and detail materials, the shared snow-collecting material, the shared cable material and one shared tinted see-through material for the cabin windows. Every model MUST carry the shared detail finish (real-scale surface detail and baked ambient occlusion). Station and cabin roofs MUST collect snow like other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all gondola models are listed
- **THEN** they are only the shared palette and detail materials, the snow-collecting material, the cable material and the window material

### Requirement: Station detail

At the detailed level the base and top stations SHALL show a concrete plinth with steps, a glazed hall with recessed glass in mullion and transom frames, a steel roof with a bevelled frame and panel seams, the rail loop with its tyres inside, a mezzanine over the drive or tensioning end, a turnstile line at each boarding entrance, an operator cabin with a lamp fitting over its door, maze barriers, a numbered lift sign and a snow lip on every roof.

#### Scenario: Detailed station
- **WHEN** a Gondola 10 base station is viewed from the game camera at 40 m with Heavy snow
- **THEN** the recessed hall glazing in its frames, the steel roof with its snow lip, the rail loop with tyres inside, the mezzanine, the turnstile line, the maze barriers and the numbered lift sign are each visible

### Requirement: Tower detail

Towers SHALL use the shared lift tower parts at the gondola's size: foundation, mast, ladder, a work platform under the crossarm and sheave trains whose outer wheels are individual wheels, with a number plate on the head.

#### Scenario: Tower detail
- **WHEN** a 30 m support tower is viewed at close range
- **THEN** its foundation, ladder, work platform under the crossarm, individual outer sheave wheels and number plate are each visible

### Requirement: Cabin detail

At the detailed level a cabin SHALL show rounded corners, a frame around each large window, sliding door leaves with a visible seam, the hanger arm from the grip to the roof, a roof cap that collects snow, and ski racks with skis on the outside. At the simplified level it MUST keep its shape and window band.

#### Scenario: Detailed cabin
- **WHEN** a Gondola 8 cabin with closed doors is viewed at close range with Heavy snow
- **THEN** its rounded corners, window frames, door seam, hanger arm, snow on the roof cap and ski racks are each visible

### Requirement: Frame budget before simplification

The frame-time budgets of the lift specs SHALL still hold with the detailed gondola models. When they do not, the distance at which the detailed level switches off MUST move closer before a model is simplified.

#### Scenario: Long line in view
- **WHEN** a 5,000 m Gondola 10 with a mid-station is in view on the Medium tier
- **THEN** the frame time stays within the lift specs' frame budgets

### Requirement: Dark at night

Gondola stations, towers and cabins SHALL stay unlit at night, and their previews and build thumbnails MUST show nothing lit.

#### Scenario: Dark at night
- **WHEN** a gondola is viewed at 21:00
- **THEN** none of its stations, towers or cabins shows lit glazing, a lit lamp or a light pool

#### Scenario: Thumbnail unlit
- **WHEN** the Gondola 10 build thumbnail is shown
- **THEN** no part of it is lit
