# service-building-placement Specification

## Purpose

Defines where a service building can stand and how it sits on the ground: inside the map, the Medical centre only in the valley, on fairly flat ground, with its floor at the highest point and a stone plinth down to the terrain, not overlapping other buildings, and clearing the trees under it.

## Requirements

### Requirement: Map and region limits

A service building SHALL be placeable only where its whole footprint lies inside the playable map; otherwise the placement MUST be invalid with the reason "outside the map". A Medical centre MUST additionally lie fully inside the valley region; otherwise the placement is invalid with the reason "outside the valley". The Maintenance garage and the Rescue station MAY stand anywhere on the map.

#### Scenario: Rescue station on the mountain
- **WHEN** a Rescue station is checked on flat-enough ground on the mountain
- **THEN** the placement is valid

#### Scenario: Medical centre on the apron
- **WHEN** a Medical centre is checked where part of its footprint lies on the apron
- **THEN** the placement is invalid with the reason "outside the valley"

#### Scenario: Off the map
- **WHEN** a Maintenance garage is checked where part of its footprint lies outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: Flatness check

A placement SHALL be invalid when the ground anywhere under the footprint is steeper than 8°, with the reason "too steep", or when the highest and lowest terrain points under the footprint are more than 1.5 m apart, with the reason "too uneven". "Too steep" takes priority when both apply.

#### Scenario: Gentle ground
- **WHEN** a Maintenance garage is checked on ground no steeper than 4° that varies by 1.0 m under its footprint
- **THEN** the placement is valid

#### Scenario: Too steep
- **WHEN** a Rescue station is checked where part of the ground under it is 12° steep
- **THEN** the placement is invalid with the reason "too steep"

#### Scenario: Too uneven
- **WHEN** a Maintenance garage is checked on an even 5° slope running along its 26 m depth
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: No overlap with other buildings

A placement SHALL be invalid with the reason "space taken" when its footprint overlaps the footprint of a built apartment or a built service building. Footprints that only touch along an edge do not overlap. The overlap check MUST only report when the map, region and flatness checks pass.

#### Scenario: Same spot
- **WHEN** a Rescue station is checked on the spot of a built Rescue station
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Next to an apartment
- **WHEN** a Medical centre is checked 0.5 m beside a built apartment
- **THEN** the placement is valid

### Requirement: Apartments keep clear of service buildings

An apartment placement SHALL be invalid with the reason "space taken" when its footprint overlaps a built service building, in the same way it is invalid when it overlaps a built apartment.

#### Scenario: Apartment on a garage
- **WHEN** an apartment is checked on the spot of a built Maintenance garage
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Floor at the highest point

A placed service building SHALL rest with its floor and forecourt horizontal, at the altitude of the highest terrain point under its footprint, so no part of the building or forecourt is below the ground.

#### Scenario: Floor height
- **WHEN** a Medical centre is placed where the terrain under its footprint ranges from 1,200.2 m to 1,201.3 m
- **THEN** its floor and forecourt are at 1,201.3 m

### Requirement: Plinth meets the ground

A placed service building SHALL stand on a continuous stone plinth along the outline of its footprint, reaching from the floor down into the terrain everywhere, so no gap shows between the building or forecourt and the ground.

#### Scenario: No gap
- **WHEN** a Maintenance garage is placed on ground that varies by 1.2 m under its footprint
- **THEN** along the whole outline the plinth reaches down to or below the terrain, and it is tallest where the ground is lowest

### Requirement: Trees under the building are removed

A valid placement SHALL list the trees whose trunk lies inside the footprint. Building it MUST remove exactly those trees; checking a placement MUST remove none.

#### Scenario: Trees in the footprint
- **WHEN** a Rescue station is built where 2 trees stand inside its footprint and 1 stands just outside
- **THEN** the 2 trees are removed and the third stays

### Requirement: Placement result is deterministic

The same building, position, rotation, terrain and built buildings SHALL always give the same validity, reason, floor height and tree list.

#### Scenario: Repeated check
- **WHEN** the same placement is checked twice
- **THEN** both checks give the same validity, reason, floor height and trees
