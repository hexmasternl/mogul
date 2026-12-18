# slope-junctions Specification

## Purpose

Defines how a slope is merged into a built slope that ends in the same zone: when a merge is offered, where the merge point and junction zone lie, how the way on decides the merged slope's colour, and how visitors, groomers, saves and demolition treat merged slopes.

## Requirements

### Requirement: Merge candidate

While drawing, a built slope SHALL be a merge candidate when the new slope's end zone is the same zone as that slope's end zone and the new centre line enters that slope's strip at a point of its run above its last end section. When several built slopes qualify, the one whose strip the new centre line enters first, from the top, MUST be the candidate.

#### Scenario: Same end zone, overlapping on the way
- **GIVEN** built slope 3 runs from a T-bar top to the base of a chairlift
- **WHEN** the player draws a slope from another lift top to the same end zone, and its centre line enters slope 3's strip 300 m above slope 3's official end point
- **THEN** slope 3 is a merge candidate

#### Scenario: Different end zone
- **WHEN** the new slope crosses slope 3's strip but ends in a different zone
- **THEN** there is no merge candidate

#### Scenario: Overlap only near the bottom
- **WHEN** the new slope shares slope 3's end zone and first enters slope 3's strip 30 m before slope 3's official end point on a 600 m run
- **THEN** there is no merge candidate

### Requirement: Merge point and junction zone

Merging SHALL end the new slope at the merge point: the first point, from the top, where its centre line enters the candidate's strip. The new slope's end zone MUST become a junction zone centred on the candidate's centre line nearest the merge point, with the candidate's width rounded up to 10 m, between 40 m and 160 m, as diameter. When that centre lies inside an existing junction zone on the candidate, the new slope MUST join that zone instead.

#### Scenario: Cut at the merge point
- **GIVEN** a 30 m wide built slope 3 is the merge candidate
- **WHEN** the player merges
- **THEN** the new slope ends in a 40 m junction zone on slope 3's centre line where it first entered slope 3's strip, and its part below that point is gone

#### Scenario: Second slope merges at the same place
- **GIVEN** slope 5 is already merged into slope 3 at a junction zone
- **WHEN** a new slope's junction centre falls inside that junction zone and the player merges
- **THEN** both slope 5 and the new slope end in the same junction zone

### Requirement: Junction zones lie on a host slope

A junction zone SHALL belong to the built slope it lies on, its host, at a fixed distance along the host's run. It MUST be drawn and cleared like any zone, built and charged only for ground outside the host's outline, and MUST NOT change the host's path, width, sections, lift clearance or colour.

#### Scenario: Host keeps its clearance
- **GIVEN** a junction zone in the middle section of slope 3
- **WHEN** the player plans a T-bar whose track passes 6 m from slope 3's strip inside that junction zone
- **THEN** the line is invalid with "A slope is in the way."

### Requirement: Way-on colour

The way on from a junction zone SHALL be the host's run from the junction to the host's official end point, followed by the host's own way on when the host itself ends in a junction zone. Its colour MUST be the colour of its steepest segment.

#### Scenario: Steep pitch above the junction
- **GIVEN** slope 3 is red only because of a pitch above a junction and blue below it
- **THEN** the way on from that junction is blue

#### Scenario: Chained junctions
- **GIVEN** slope 5 ends at a junction on slope 3 whose run below it is blue, and slope 3 ends at a junction on slope 2 whose run below it is red
- **THEN** the way on from slope 5's junction is red

### Requirement: Merged slope colour

A merged slope's colour SHALL be the harder of its own steepness colour and its way-on colour, and MUST be recomputed whenever the network changes. Groomer kinds MUST follow its own steepness colour.

#### Scenario: Red into blue
- **WHEN** a red slope is merged into a slope whose way on is blue
- **THEN** the merged slope stays red and the host stays as it was

#### Scenario: Blue into red
- **WHEN** a blue slope is merged into a slope whose way on is red
- **THEN** the merged slope's colour is red, its markers are red, and a standard groomer can still groom it

### Requirement: Merged slopes stay separate slopes

A merged slope and its host SHALL stay separate slopes, each with its own id, grooming switch, last groomed date, mogul level and area. The host MUST keep its full length and area.

#### Scenario: Two slopes in the grooming run
- **GIVEN** slope 5 merged into slope 3, both with grooming on
- **WHEN** the night grooming run is planned
- **THEN** slope 5 and slope 3 are separate candidates, each with its own area

### Requirement: Junctions in the network

The slope network SHALL hold junction zones as nodes. From a junction zone, the way on MUST be its host from the junction's distance along the host's run, and routing MUST be able to find, for any merged slope, the host and the distance at which it is entered.

#### Scenario: Query from a junction
- **GIVEN** slope 5 ends at a junction 250 m along slope 3's run
- **WHEN** routing asks for the ways on from slope 5's end
- **THEN** it gets slope 3, entered 250 m along its run

#### Scenario: Valley reached through a junction
- **GIVEN** slope 3 runs to the valley and slope 5 is merged into it
- **THEN** slope 5 counts as a slope that runs all the way to the valley

### Requirement: Skiing on through a junction

A visitor who reaches a merged slope's official end point SHALL ski on along the host from the junction down to the host's end zone, without gliding to a lift. A visitor MUST NOT ski a merged slope whose colour, or a host whose way on below the junction in its current colour, is above their skill level. Visitors skiing the host MUST pass the junction without stopping.

#### Scenario: Merged run
- **GIVEN** slope 5 is merged into slope 3, which ends at a chairlift's queue
- **WHEN** a visitor skis slope 5
- **THEN** they continue on slope 3 from the junction, reach slope 3's official end point and may glide to the chairlift's queue

#### Scenario: Beginner kept off
- **GIVEN** a green slope merged into a slope whose way on is blue, so the merged slope is blue
- **WHEN** a beginner leaves the lift at the green slope's start zone
- **THEN** the beginner does not choose the merged slope

### Requirement: Merged slopes are saved

Saving SHALL store every junction zone with its host slope and distance along the host's run, and loading MUST restore merged slopes ending in their junction zones with the same colours. Saves without junctions MUST load unchanged.

#### Scenario: Round trip
- **WHEN** the player merges two slopes into slope 3, saves and loads
- **THEN** both still end in their junction zones on slope 3 with the same colours and grooming dates

### Requirement: Demolishing merged slopes

Demolishing a host SHALL leave each slope merged into it ending in its junction zone, now a dead end with its own steepness colour. Demolishing a merged slope MUST remove its junction zone when no other slope uses it, leaving the cleared ground as it is. The demolition confirmation for a host MUST list the merged slopes that become dead ends.

#### Scenario: Host demolished
- **GIVEN** a blue slope 5 merged into red slope 3, so slope 5 is red
- **WHEN** the player demolishes slope 3
- **THEN** slope 5 ends in its zone as a dead end and is blue again

#### Scenario: Top demolished
- **GIVEN** slope 5 is the only slope ending in its junction zone on slope 3
- **WHEN** the player demolishes slope 5
- **THEN** the junction zone is gone and slope 3 is unchanged
