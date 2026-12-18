## MODIFIED Requirements

### Requirement: Drive station at the base

Each chairlift SHALL have a base station that is its drive station. It MUST show the horizontal bullwheel with its rim, spokes and hub on a steel portal under a canopy roof, a machine house with a large electric motor and gearbox driving the wheel, an operator hut with windows, a door and a lamp above it, and a loading area on the up side with a marked load line where riders would sit down.

#### Scenario: Drive station parts visible
- **WHEN** a base station is viewed at close range
- **THEN** the bullwheel, the canopy roof, the motor and gearbox, the operator hut and the load line are each visible

### Requirement: Return station at the top

Each chairlift SHALL have a top station that is its return station. It MUST show the same bullwheel, portal and canopy roof as the base, a counterweight tower with its weight hanging in a guide that keeps the cable tight, an operator hut with windows, a door and a lamp above it, and an unloading ramp on the up side that slopes away from the line.

#### Scenario: Return station parts visible
- **WHEN** a top station is viewed at close range
- **THEN** the bullwheel, the canopy roof, the counterweight tower with its weight, the operator hut and the unloading ramp are each visible

### Requirement: Towers of any height

Towers SHALL be tapered tubular steel masts on a concrete foundation, with a ladder up to a crossarm that carries a sheave train under each cable. One tower design per type MUST cover every height from 6 to 20 m in 1 m steps, measured from the ground to the cable, without stretched-looking details: the ladder rungs keep the same spacing and width at every height. The sheaves MUST sit exactly where the cable passes.

#### Scenario: Short and tall towers
- **WHEN** towers of 6 m and 20 m stand on the same line
- **THEN** both have the same crossarm and sheaves, the ladder rungs are equally spaced and equally wide on both, and the cable passes over the sheaves of both

### Requirement: Chairs per type

Each type SHALL have its own chair: a grip clamped to the cable, a hanger arm down to the seat, a seat and backrest with as many places as the type has seats, armrests at both ends, and one restraint bar with a footrest across the whole chair. The Double's seat MUST be made of slats; the Triple's and Quad's seats MUST be padded per place. Each place MUST have a fixed sitting point where a rider can later be placed. The seat count MUST be readable from the default game camera distance.

#### Scenario: Seat count readable
- **WHEN** a Double, a Triple and a Quad chair are seen from the default game camera distance
- **THEN** the player can tell them apart by their width and number of places

#### Scenario: Sitting points
- **WHEN** a Triple chair's sitting points are listed
- **THEN** there are three, one in the middle of each place

#### Scenario: Chair parts at close range
- **WHEN** a Quad chair is viewed from the game camera at 40 m
- **THEN** its grip, hanger arm, four padded places, backrest, armrests and the restraint bar with footrest are each visible

#### Scenario: Double has slats
- **WHEN** a Double chair is viewed at close range
- **THEN** its seat and backrest are made of separate slats

### Requirement: Levels of detail and budgets

Every station, tower and chair model SHALL have at least two levels of detail, the simplified level within 30% of the detailed one. At full detail a station MUST stay within 12,000 triangles including its bullwheel and snow geometry, a 20 m tower within 1,400, and a chair within 450 (Double), 520 (Triple) or 600 (Quad). A 2,000 m Quad with all its towers, chairs and cable MUST stay within 180,000 triangles at full detail.

#### Scenario: Longest Quad budget
- **WHEN** the triangles of a 2,000 m Quad's stations, towers, chairs and cable are counted at full detail
- **THEN** the total is at most 180,000

#### Scenario: Chair budget
- **WHEN** a Quad chair with its bar down is counted at full detail
- **THEN** it has no more than 600 triangles

### Requirement: Alpine style and shared materials

Chairlift models SHALL follow the game's art direction and the look-and-feel standard: real proportions, painted and galvanised steel, concrete foundations, huts with pitched roofs, bevelled edges where they read and baked ambient occlusion. They MUST use only the shared palette and detail materials, the shared snow-collecting material and the shared cable material, never a material that belongs to one model. The canopy roofs and hut roofs MUST collect snow the same way as other buildings.

#### Scenario: Shared materials
- **WHEN** the materials used by all chairlift models are listed
- **THEN** they are only the shared palette and detail materials, the shared snow-collecting material and the cable material

#### Scenario: Snow on the roofs
- **WHEN** it snows on a chairlift
- **THEN** snow builds up on the canopy roofs and the operator hut roofs as it does on other buildings

#### Scenario: Baked shading
- **WHEN** a station is seen in daylight from the default game camera
- **THEN** the area under the canopy, the corners of the hut and the foot of the concrete base are darker than open faces

## ADDED Requirements

### Requirement: Station construction detail

Both chairlift stations SHALL stand on a concrete base with a visible plinth and steps, and their steel portal, canopy and machine house or counterweight housing MUST show bevelled edges and panel seams. Railings MUST run along the loading area and the unloading ramp, maze barriers with posts MUST line the entrance of the base station, and each station MUST carry a lift sign with the lift's number.

#### Scenario: Station detail at close range
- **WHEN** a base station of any type is viewed from the game camera at 40 m
- **THEN** the concrete plinth and steps, the bevelled steel portal with panel seams, the railings, the maze barriers with posts and the lift sign with the lift's number are each visible

#### Scenario: Unloading ramp railings
- **WHEN** a top station is viewed at close range
- **THEN** railings run along its unloading ramp and its lift sign shows the lift's number

### Requirement: Tower detail

Each tower SHALL stand on a concrete foundation with a steel base flange, and its mast MUST narrow evenly from the foundation to the head with no visible step where mast pieces meet. Under the crossarm it MUST carry a work platform with a railing, reached by the ladder. Each sheave train MUST show individual wheels, at least its outer wheels as separate round wheels.

#### Scenario: Tapered mast
- **WHEN** a 20 m tower is viewed at close range
- **THEN** its mast is visibly narrower under the head than at the foundation, with no step where the mast pieces meet

#### Scenario: Work platform and wheels
- **WHEN** a tower head is viewed from the game camera at 40 m
- **THEN** the work platform with its railing is visible under the crossarm and the outer wheels of each sheave train are seen as separate round wheels

### Requirement: Line silhouette at the simplified level

The simplified level SHALL keep the station shells, each tower as mast plus crossarm and each chair as seat plus hanger, so a chairlift line keeps its silhouette at normal play distance.

#### Scenario: Line from 350 m
- **WHEN** a chairlift is seen at the simplified level from 350 m
- **THEN** every tower shows its mast and crossarm and every chair its seat and hanger

### Requirement: Heavy snow on stations

At Heavy snow, the canopy, machine house, counterweight and hut roofs SHALL carry a thick snow cap whose uneven lip droops over the roof edge, and the station railings MUST carry rounded snow. Towers and chairs MUST carry no modelled snow.

#### Scenario: Heavy snow on a station
- **WHEN** a station is shown with Heavy snow
- **THEN** its canopy and hut roofs carry a thick snow cap with a lip hanging over the edge, and its railings carry rounded snow

#### Scenario: No snow below Heavy
- **WHEN** a station is shown with Moderate snow
- **THEN** it shows no snow cap lip and no rounded snow on its railings

### Requirement: Chair lift stations stay dark at night

Chairlift stations SHALL show no night lights: the operator hut's windows and the lamp above its door MUST stay unlit at every time of day, and build thumbnails and placement previews MUST show no lit part.

#### Scenario: Station at night
- **WHEN** a chairlift base station is viewed at 21:00
- **THEN** none of its windows or lamps glow

### Requirement: Real-scale measures survive the detail pass

Adding detail SHALL NOT change the measures the game relies on: the bullwheel diameter equals the type's gauge, the chair seat is 0.45–0.55 m above the loading area at the load line and above the unloading ramp at its top edge, passing chairs are at least 1.5 m apart, and the sitting points stay in the middle of each place.

#### Scenario: Measures after conversion
- **WHEN** the detailed Quad's stations and chairs are measured
- **THEN** the bullwheel is 5.2 m across, the seat at the load line is between 0.45 and 0.55 m above the loading area, passing chairs are at least 1.5 m apart and there are four sitting points, one in the middle of each place
