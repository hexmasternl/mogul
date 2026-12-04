# ski-school-placement Specification

## Purpose

TBD - created by archiving change assets-ski-school. Update Purpose after archive.

## Requirements

### Requirement: Garden on slopes up to 30 %

A ski garden SHALL be placeable at any position and rotation inside the playable map where the ground gradient under its whole footprint is no more than 30 % (about 16.7°). Where the ground anywhere under the footprint is steeper, the placement MUST be invalid with the reason "too steep". The garden follows the terrain; the ground is not flattened.

#### Scenario: Gentle slope
- **WHEN** a ski garden is checked on ground of 12 % to 20 %
- **THEN** the placement is valid

#### Scenario: Flat ground
- **WHEN** a ski garden is checked on flat valley ground
- **THEN** the placement is valid

#### Scenario: Too steep
- **WHEN** a ski garden is checked where part of the ground under it is 35 %
- **THEN** the placement is invalid with the reason "too steep"

### Requirement: School on fairly flat ground

A ski school SHALL be placeable at any position and rotation inside the playable map where the ground under its footprint is no steeper than 10° and the highest and lowest points under it are no more than 2 m apart. Otherwise the placement MUST be invalid with the reason "too steep" or "too uneven", with "too steep" first when both apply. A placed school rests with its floor level at the highest terrain point under it, with a plinth closing the gap to the ground.

#### Scenario: Valid school
- **WHEN** a ski school is checked on 6° ground with 1.2 m of relief
- **THEN** the placement is valid and its floor is at the highest terrain point under it

#### Scenario: Too uneven
- **WHEN** a ski school is checked on 8° ground where the relief under it is 2.4 m
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: Inside the playable map

A placement of a garden or a school whose footprint lies partly outside the playable map SHALL be invalid with the reason "outside the map", which takes priority over every other reason.

#### Scenario: Off the map
- **WHEN** a ski garden is checked with one corner outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: No overlap with buildings

A garden or school SHALL NOT overlap a built apartment, ski garden or ski school; such a placement MUST be invalid with the reason "space taken". Footprints that only touch at an edge do not overlap. A new apartment placement MUST likewise be invalid with "space taken" when it overlaps a built garden or school.

#### Scenario: Garden on a school
- **WHEN** a ski garden is checked where its footprint overlaps a built ski school
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Apartment on a garden
- **WHEN** an apartment is checked where its footprint overlaps a built ski garden
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Trees removed

Building a garden or a school SHALL remove the trees whose trunks stand inside its footprint, and the check MUST report how many trees would be removed.

#### Scenario: Garden in a forest edge
- **WHEN** a ski garden is built where 6 trees stand inside its footprint
- **THEN** those 6 trees are removed and no others

### Requirement: Placement result is deterministic

The garden and school checks SHALL depend only on the terrain, the built buildings, the trees, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same ski garden placement is checked twice
- **THEN** both results are equal
