# food-and-drink-placement Specification

## Purpose

TBD - created by archiving change assets-restaurants-and-bars. Update Purpose after archive.

## Requirements

### Requirement: Valley designs stay in the valley

A valley design SHALL be placeable only where its whole footprint lies inside the valley region of the map. Placement on the apron or the mountain MUST be invalid with the reason "outside the valley". A footprint partly outside the playable map MUST be invalid with the reason "outside the map", for valley and mountain designs alike.

#### Scenario: Pub in the valley
- **WHEN** a Village pub is checked on flat ground fully inside the valley
- **THEN** the placement is valid

#### Scenario: Disco on the apron
- **WHEN** a Disco is checked where part of its footprint lies on the apron
- **THEN** the placement is invalid with the reason "outside the valley"

#### Scenario: Off the map
- **WHEN** any design is checked where part of its footprint lies outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: Valley flatness check

A valley design SHALL be invalid when the ground anywhere under its footprint is steeper than 5°, or when the highest and lowest terrain points under the footprint are more than 1.5 m apart. The check MUST give the reason, "too steep" or "too uneven"; "too steep" takes priority when both apply.

#### Scenario: Gentle valley floor
- **WHEN** a Regular restaurant is checked on valley ground no steeper than 2° that varies by 0.8 m under its footprint
- **THEN** the placement is valid

#### Scenario: Too steep in the valley
- **WHEN** a Nightclub is checked where part of the ground under it is 8° steep
- **THEN** the placement is invalid with the reason "too steep"

### Requirement: Valley designs on a plinth

A placed valley design SHALL rest with its floor level at the altitude of the highest terrain point under its footprint, and a stone plinth MUST close the gap from the floor down into the ground along the whole outline, so no gap shows.

#### Scenario: Plinth meets the ground
- **WHEN** a valley design is placed where the ground under it varies by 1.2 m
- **THEN** its floor is level at the highest point and the plinth reaches the ground on every side

### Requirement: Mountain designs anywhere on the map

A mountain design SHALL be placeable in the valley, on the apron and on the mountain, at any position and rotation inside the playable map, as long as the ground under its full footprint passes the mountain slope check.

#### Scenario: Hut on a steep slope
- **WHEN** an Alpine hut is checked on an even 30° mountain slope, terrace facing downhill
- **THEN** the placement is valid

#### Scenario: Mountain design in the valley
- **WHEN** a Panorama restaurant is checked on flat valley ground
- **THEN** the placement is valid

### Requirement: Mountain slope check

A mountain design SHALL be invalid when the ground anywhere under its full footprint is steeper than 35°, or when the highest and lowest terrain points under the full footprint are more than 15 m apart. The check MUST give the reason, "too steep" or "too uneven"; "too steep" takes priority when both apply.

#### Scenario: Cliff under the terrace
- **WHEN** a mountain design is checked where the ground under its terrace is 40° steep
- **THEN** the placement is invalid with the reason "too steep"

#### Scenario: Large lodge on a long steep slope
- **WHEN** a Mountain lodge is checked on an even 30° slope, terrace facing downhill, where the ground under its full footprint drops about 16 m
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: Mountain designs on support poles

A placed mountain design SHALL rest with its building floor and its terrace deck level at the altitude of the highest terrain point under its full footprint, on vertical support poles at least at each corner of the building and of the terrace and no more than 4 m apart along each edge and in rows beneath. Every pole MUST reach from the underside of the floor or deck down into the terrain, so no gap shows.

#### Scenario: Poles reach the ground
- **WHEN** a mountain design is placed on a slope
- **THEN** each pole's foot is at or below the terrain directly under it, and the downhill poles are longer than the uphill ones

#### Scenario: Pole spacing
- **WHEN** a Mountain lodge is placed
- **THEN** there is a pole at every corner of the building and of the terrace, and no two neighbouring poles are more than 4 m apart

### Requirement: Long poles are braced

Every support pole whose visible length is more than 4 m SHALL be cross-braced to a neighbouring pole. Where the ground meets the floor or deck, the pole is not visible.

#### Scenario: Long poles braced
- **WHEN** a mountain design is placed where some poles are longer than 4 m
- **THEN** each of those poles is cross-braced to a neighbouring pole

#### Scenario: Hidden pole
- **WHEN** a pole stands where the ground reaches the underside of the floor
- **THEN** that pole is not visible

### Requirement: Placement result is deterministic

The placement check and the resulting floor height, plinth and pole layout SHALL depend only on the terrain heights, the map regions, the design, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same design is checked twice at the same position and rotation on the same terrain
- **THEN** both checks give the same validity, reason, floor height and pole layout
