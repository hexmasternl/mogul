# slope-network Specification

## Purpose

Defines what a built slope is in the game: its zones, path, width and difficulty colour, how its zones connect to lifts and other slopes, what building it does to the ground, and how slopes are drawn and saved.

## Requirements

### Requirement: A slope has a start zone, a path and an end zone

A built slope SHALL consist of a start zone, an end zone and a path between them: a centre line with a width, divided into segments of about 10 m. Each zone MUST have a centre and a diameter. A zone MAY be shared by several slopes. An end zone MAY be a junction zone on another built slope's path (slope-junctions).

#### Scenario: Two slopes from one zone
- **WHEN** the player builds two slopes that both start in the same zone
- **THEN** the game holds one start zone with two slopes leaving it

#### Scenario: End zone on another slope
- **WHEN** the player merges a new slope into slope 3
- **THEN** the new slope's end zone is a junction zone on slope 3's path

### Requirement: Difficulty from the steepest stretch

Each segment SHALL get a colour from its steepness measured along the centre line over about 30 m: green up to 12°, blue 12–20°, red 20–28°, black 28–38°. A slope's steepness colour MUST be the colour of its steepest segment. A slope's colour MUST be its steepness colour, except for a merged slope, whose colour follows slope-junctions.

#### Scenario: One steep pitch
- **WHEN** a slope's segments are all under 12° except one at 22°
- **THEN** the slope is red

#### Scenario: Short bump ignored
- **WHEN** a single 3 m bump is steeper than 20° but every 30 m stretch is under 12°
- **THEN** the slope is green

#### Scenario: Merged slope raised
- **WHEN** a slope whose steepest segment is blue is merged into a slope whose way on is red
- **THEN** its steepness colour is blue and its colour is red

### Requirement: Zones connect to lifts

A start zone SHALL connect to every built lift whose top-station exit lies inside it, and an end zone to every built lift whose base-station entrance lies inside it. Connections MUST be updated when a lift or slope is built, so a lift built after a slope also connects.

#### Scenario: Lift built later
- **WHEN** a slope's end zone exists and the player then builds a T-bar whose base station entrance lies inside it
- **THEN** that end zone is connected to the T-bar's queue

### Requirement: The network can be queried

The simulation SHALL provide the slope network as zones (nodes) and slopes (edges from start zone to end zone), with each zone's connected lifts, so routing code can find, for any lift, the slopes that start at its top and, for any zone, the lifts that can be entered there. For a junction zone it MUST also give the host slope and the distance along the host's run at which it is entered.

#### Scenario: Slopes from a lift top
- **WHEN** two slopes start in a zone connected to a lift's top
- **THEN** asking the network for the slopes leaving that lift returns both

#### Scenario: Way on from a junction
- **WHEN** routing asks for the ways on from a junction zone 250 m along slope 3's run
- **THEN** the network returns slope 3, entered 250 m along its run

### Requirement: Building clears the slope

Building a slope SHALL remove every tree, boulder and rock outcrop whose base lies inside the slope's outline: the strip and both zones. The counts removed MUST equal the counts priced in the preview. Lift stations, towers and tracks inside the outline MUST stay.

#### Scenario: Forest cleared
- **WHEN** the player builds a slope through forest priced for 120 trees
- **THEN** exactly those 120 trees are gone and trees outside the outline remain

#### Scenario: Trees in the start zone
- **WHEN** the player builds a slope whose 80 m start zone stands in forest
- **THEN** the trees inside the zone are removed and counted in the price, and a T-bar top station inside the zone is untouched

### Requirement: Building smooths bumpy ground only

Building a slope SHALL smooth the ground inside the outline only where it is bumpy: where it differs from a smoothed surface by more than 0.5 m. No point MUST change by more than 2 m, the edge of the outline MUST blend into the untouched ground with no step, and the slope's colour MUST be the same after smoothing as in the preview. Where no point is bumpy, the ground MUST NOT change and no smoothing is charged. The ground under lift stations, towers and tow tracks MUST NOT change.

#### Scenario: Smooth meadow
- **WHEN** a slope is built on a meadow with no bumps over 0.5 m
- **THEN** the ground is unchanged and the price has no smoothing part

#### Scenario: Bumpy ground
- **WHEN** a slope is built over ground with a 1.5 m hump inside its outline
- **THEN** the hump is lowered, no point moves more than 2 m and the edges show no step

#### Scenario: Lift station in a zone
- **WHEN** a slope is built whose end zone contains a tow lift's base station on bumpy ground
- **THEN** the ground under the station footprint keeps its height

### Requirement: Built slopes are drawn

A built slope SHALL be drawn on the terrain as prepared snow along its outline, strip and both zones, without the blue planning mask or centre line, and MUST follow the ground. Overlapping zones and strips MUST look like one area of snow with no visible seams or doubled brightness. The changed ground MUST show at once in the terrain, the camera, the other build tools and the snow on the ground.

#### Scenario: Finished look
- **WHEN** a slope has been built
- **THEN** its strip and its start and end zones show as prepared snow with no blue mask or centre line

#### Scenario: Shared zone
- **WHEN** two slopes share an end zone
- **THEN** the zone is drawn once as one area of prepared snow

### Requirement: Slopes block other buildings

A built slope's outline SHALL count as occupied for every build tool that places buildings, which MUST refuse a placement overlapping it with a text reason. Lift stations MUST be allowed in a slope's zones and end sections, and MUST follow "Lifts built later respect slopes" elsewhere.

#### Scenario: Apartment on a slope
- **WHEN** the player tries to place an apartment on a built slope
- **THEN** the placement is invalid and says it is on a slope

#### Scenario: Apartment in a zone
- **WHEN** the player tries to place an apartment inside a built slope's end zone
- **THEN** the placement is invalid and says it is on a slope

### Requirement: Slopes are saved

Saving SHALL store every slope (centre line points, width, zones and colour) and every zone, and loading MUST restore them with their lift connections and their look. Saves from before this change MUST load with their slopes and zones; their zones MUST be drawn as prepared snow, while their trees and ground stay as they were saved.

#### Scenario: Round trip
- **WHEN** the player builds two slopes sharing a zone, saves and loads
- **THEN** both slopes, the shared zone and their lift connections are back

#### Scenario: Older save
- **WHEN** a save made before this change is loaded
- **THEN** its slopes' zones are drawn as prepared snow and no tree or ground height changes

### Requirement: Official start and end points

A slope's official start point SHALL be where its centre line leaves the start zone, and its official end point where the centre line enters the end zone. The slope's run is the part of the centre line between these two points. Where the centre line leaves a zone more than once, the last exit and the first entry MUST count.

#### Scenario: Points at the zone edges
- **WHEN** a slope's centre line starts at the centre of a 60 m start zone and ends at the centre of an 80 m end zone
- **THEN** its official start point lies on the line 30 m from the start zone centre and its official end point 40 m before the end zone centre

### Requirement: End sections and middle section

The first 50 m of a slope's run after the official start point and the last 50 m before the official end point SHALL be its end sections; the rest of the run MUST be its middle section. On a slope whose run is shorter than 200 m, each end section MUST be a quarter of the run.

#### Scenario: Long slope
- **WHEN** a slope's run is 600 m long
- **THEN** its end sections are the first and last 50 m of the run and its middle section is the 500 m between them

#### Scenario: Short slope
- **WHEN** a slope's run is 120 m long
- **THEN** each end section is 30 m and the middle section is 60 m

### Requirement: Lift clearance in the middle section

In its middle section a slope's strip SHALL keep at least 10 m from a tow lift's track corridor and stations, and at least 5 m from the stations and towers of chairlifts, detachable chairlifts, gondolas and cable cars. Passing under an aerial lift's cable between towers MUST be allowed. Zones and end sections MUST have no lift clearance.

#### Scenario: Tow track near the top
- **WHEN** a slope's strip crosses a T-bar's track 30 m after its official start point
- **THEN** the crossing lies in an end section and breaks no clearance

#### Scenario: Tow track mid-slope
- **WHEN** a slope's strip passes 6 m from a Button lift's track in its middle section
- **THEN** the slope breaks the tow lift clearance

#### Scenario: Under a chairlift
- **WHEN** a slope's middle section passes under a chairlift's cable 20 m from the nearest tower
- **THEN** the slope breaks no clearance

### Requirement: Lifts built later respect slopes

Every lift build tool SHALL refuse a lift whose stations, towers or tow track would break a built slope's middle-section clearance, with the reason "A slope is in the way." and the place marked. Lift stations, towers and tow tracks in a slope's zones or end sections MUST NOT make a lift invalid.

#### Scenario: Tow lift across a piste
- **WHEN** the player plans a T-bar whose track crosses the middle section of a built slope
- **THEN** the line is invalid with "A slope is in the way."

#### Scenario: Station in a start zone
- **WHEN** the player plans a T-bar whose top station stands inside a built slope's start zone
- **THEN** the slope does not make the line invalid and, once built, the zone connects to the T-bar's exit

### Requirement: Zones are part of the piste

A built slope's start and end zones SHALL be skiable piste area, included in the slope's outline together with the strip. A zone shared by several slopes MUST be built and charged only once, by the first slope that uses it. The ground in the zones MUST NOT change a slope's colour.

#### Scenario: Second slope from a built zone
- **WHEN** the player builds a second slope that joins an existing start zone
- **THEN** that zone's trees, rocks and smoothing are not priced or done again

### Requirement: Slope snow looks like terrain snow

A built slope's strip and zones SHALL use the terrain's snow colour and shading (token `snow` in sunlight towards token `sky` in shade and on north faces) and MUST be lit by the same sun and ambient light as the terrain, with no fixed colour and nothing self-lit, so that at every time of day they look like full terrain snow beside them.

#### Scenario: Sunlit and shaded faces
- **WHEN** a slope runs across a sunlit south face and a shaded north face at noon
- **THEN** on each face the slope's snow has the same colour and brightness as fully snow-covered terrain beside it, bluer on the shaded face

#### Scenario: Dark at night
- **WHEN** the sun is more than 6° below the horizon
- **THEN** the slope's strip and zones are as dark as fully snow-covered terrain beside them and nothing on them is brighter than that snow

### Requirement: Slopes always show full snow

A built slope's strip and zones SHALL always show full snow cover, also where the terrain beside them shows patchy snow or bare ground.

#### Scenario: Patchy valley ground
- **WHEN** a slope's end zone lies on valley ground where the terrain shows snow in patches
- **THEN** the whole zone shows snow, including over the bare patches
