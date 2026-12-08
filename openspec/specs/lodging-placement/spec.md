# lodging-placement Specification

## Purpose

TBD - created by archiving change game-play-chalets-guesthouses-hostels. Update Purpose after archive.

## Requirements

### Requirement: Region check

A placement SHALL be invalid with the reason "outside the map" when part of the footprint lies outside the playable map. A guesthouse or hostel placement SHALL be invalid with the reason "outside the valley" when any part of its footprint lies outside the valley region. A chalet MAY stand anywhere inside the map.

#### Scenario: Chalet on the mountain
- **WHEN** a Medium chalet is checked on a mountain spot whose ground under the footprint is no steeper than 15° and drops no more than 3 m
- **THEN** the placement is valid

#### Scenario: Hostel on the mountain
- **WHEN** a Small hostel is checked on the same mountain spot
- **THEN** the placement is invalid with the reason "outside the valley"

### Requirement: Slope check

A placement SHALL be invalid when the ground anywhere under the footprint is steeper than 15°, with the reason "too steep", or when the highest and lowest terrain points under the footprint are more than 3 m apart, with the reason "too uneven".

#### Scenario: Too uneven
- **WHEN** a Large hostel is checked on an even 10° slope with its long side running downhill, so the ground under it drops 4.2 m
- **THEN** the placement is invalid with the reason "too uneven"

#### Scenario: Gentle slope
- **WHEN** a Small guesthouse is checked on an even 5° valley slope
- **THEN** the placement is valid

### Requirement: Floor on poles

A placed lodging building SHALL rest with the bottom of its lowest level horizontal at the altitude of the highest terrain point under its footprint, standing on vertical poles at least at each corner and no more than 4 m apart along each edge, each reaching down into the terrain.

#### Scenario: Chalet on a slope
- **WHEN** a chalet is placed where the terrain under its footprint ranges from 1,640.0 m to 1,642.5 m
- **THEN** its lowest level is level at 1,642.5 m and the downhill poles are longer than the uphill ones

### Requirement: No overlap with other buildings

A placement SHALL be invalid with the reason "space taken" when its footprint overlaps the footprint of any built accommodation, venue or service building. Footprints that only touch at an edge do not overlap. The reasons take precedence in this order: "outside the map", "outside the valley", "too steep", "too uneven", "space taken".

#### Scenario: On top of an apartment
- **WHEN** a Small chalet is checked where its footprint reaches 1 m into a built apartment
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Trees under the footprint

A placement check SHALL list the trees whose trunks stand inside the footprint, and building MUST remove exactly those trees. A check alone MUST NOT remove any tree.

#### Scenario: Building removes the trees
- **WHEN** a chalet is built where 4 tree trunks stand inside its footprint
- **THEN** those 4 trees are removed and the trees outside it still stand

### Requirement: Deterministic placement

The checks and the resulting floor height and pole lengths SHALL depend only on the terrain, the built buildings, the design, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same design is checked twice at the same position and rotation
- **THEN** both checks give the same validity, reason, floor height and pole lengths
