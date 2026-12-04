# apartment-placement Specification

## Purpose

Defines where an apartment can stand on the terrain and how it sits there: on ground that is not too steep, with its bottom at the highest terrain point under it and poles that level out the ground beneath.

## Requirements

### Requirement: Placement anywhere the ground is flat enough

An apartment SHALL be placeable in the valley and on the mountain, at any position and rotation inside the playable map, as long as the ground under its footprint passes the slope check. The ground does not need to be flat.

#### Scenario: On the mountain
- **WHEN** a placement is checked on a mountain spot whose ground under the footprint is no steeper than 15° and drops no more than 3 m
- **THEN** the placement is valid

#### Scenario: Outside the map
- **WHEN** a placement is checked where part of the footprint lies outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: Slope check

A placement SHALL be invalid when the ground anywhere under the footprint is steeper than 15°, or when the highest and lowest terrain points under the footprint are more than 3 m apart. The check MUST give the reason, "too steep" or "too uneven", so the build tool can show it.

#### Scenario: Too steep
- **WHEN** a placement is checked where part of the ground under the footprint is 20° steep
- **THEN** the placement is invalid with the reason "too steep"

#### Scenario: Too uneven
- **WHEN** a Large apartment is checked on a 13° slope where the ground under its footprint drops 3.4 m
- **THEN** the placement is invalid with the reason "too uneven"

#### Scenario: Gentle slope allowed
- **WHEN** a Small apartment is checked on an even 8° slope
- **THEN** the placement is valid

### Requirement: Bottom at the highest terrain point

A placed apartment SHALL rest with the bottom of its lowest level horizontal and at the altitude of the highest terrain point under its footprint, so no part of the building is below the ground.

#### Scenario: Floor height
- **WHEN** an apartment is placed where the terrain under its footprint ranges from 1,412.0 m to 1,413.8 m
- **THEN** the bottom of its lowest level is at 1,413.8 m and level

#### Scenario: No buried corner
- **WHEN** any valid placement is made
- **THEN** no terrain point under the footprint is above the bottom of the apartment

### Requirement: Poles level out the ground

A placed apartment SHALL stand on vertical poles under its footprint, at least at each corner and no more than 4 m apart along each edge. Every pole MUST reach from the bottom of the apartment down into the terrain beneath it, so no gap shows between pole and ground. Where the ground meets the bottom, the pole is not visible.

#### Scenario: Poles reach the ground
- **WHEN** an apartment is placed on a slope
- **THEN** each pole's foot is at or below the terrain directly under it, and the downhill poles are longer than the uphill ones

#### Scenario: Pole spacing
- **WHEN** a Large apartment is placed
- **THEN** it has a pole at every corner and no two neighbouring poles along an edge are more than 4 m apart

### Requirement: Placement result is deterministic

The slope check and the resulting floor height and pole lengths SHALL depend only on the terrain heights, the design, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same design is checked twice at the same position and rotation on the same terrain
- **THEN** both checks give the same validity, reason, floor height and pole lengths

### Requirement: No overlap with built apartments

A placement SHALL be invalid when its footprint, at its position and rotation, overlaps the footprint of an apartment already built, with the reason "space taken". Footprints that only touch at an edge do not overlap. The slope reasons take precedence: "outside the map" first, then "too steep", "too uneven", then "space taken".

#### Scenario: Same spot twice
- **WHEN** a Small apartment is built and the same design is checked at the same position and rotation
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Rotated overlap
- **WHEN** a Medium apartment is checked rotated 45° so that one corner reaches 1 m into a built apartment's footprint
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Side by side
- **WHEN** two Small apartments with the same rotation are checked with their footprints 0.5 m apart
- **THEN** the second placement is valid if its ground passes the slope check

### Requirement: Trees under the footprint

A placement check SHALL list the trees whose trunks stand inside the footprint, and building the apartment MUST remove exactly those trees from the world. A check alone MUST NOT remove any tree.

#### Scenario: Trees listed
- **WHEN** a placement is checked where 3 tree trunks are inside the footprint and 1 is just outside it
- **THEN** the check lists the 3 trees inside and not the one outside

#### Scenario: Building removes them
- **WHEN** that apartment is built
- **THEN** the 3 listed trees are removed and the tree just outside still stands
