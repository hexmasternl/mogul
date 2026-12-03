# Spec Delta

## ADDED Requirements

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
