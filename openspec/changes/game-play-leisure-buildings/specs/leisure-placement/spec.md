# Spec Delta

## ADDED Requirements

### Requirement: Leisure buildings stay in the valley

A leisure building SHALL be placeable only where its whole footprint lies inside the valley region of the map. Placement on the apron or the mountain MUST be invalid with the reason "outside the valley". A footprint partly outside the playable map MUST be invalid with the reason "outside the map".

#### Scenario: Spa in the valley
- **WHEN** a Spa & wellness is checked on flat ground fully inside the valley
- **THEN** the placement is valid

#### Scenario: Ice rink on the apron
- **WHEN** an Ice rink is checked where part of its footprint lies on the apron
- **THEN** the placement is invalid with the reason "outside the valley"

### Requirement: Flatness check

A leisure building SHALL be invalid when the ground anywhere under its footprint is steeper than 5°, or when the highest and lowest terrain points under the footprint are more than 1.5 m apart. The check MUST give the reason, "too steep" or "too uneven". "Too steep" takes priority when both apply.

#### Scenario: Uneven ground
- **WHEN** an Ice rink is checked on ground no steeper than 4° that varies by 2 m under its footprint
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: Space taken

A leisure building SHALL be invalid with the reason "space taken" when its footprint overlaps any built lift, slope, building or parking lot. Trees and rocks under the footprint do not make it invalid. They are removed when the building is placed.

#### Scenario: Over a hotel
- **WHEN** a Spa & wellness is checked where its footprint overlaps a built hotel
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Level on a plinth

A placed leisure building SHALL rest with its floor level, and for the ice rink its ice level, at the altitude of the highest terrain point under its footprint. A stone plinth MUST close the gap down into the ground along the whole outline, so no gap shows.

#### Scenario: Plinth meets the ground
- **WHEN** an Ice rink is placed where the ground under it varies by 1 m
- **THEN** its ice surface is level at the highest point and the plinth reaches the ground on every side

### Requirement: Placement result is deterministic

The placement check and the resulting floor height SHALL depend only on the terrain heights, the map regions, the built structures, the design, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same design is checked twice at the same position and rotation on the same terrain
- **THEN** both checks give the same validity, reason and floor height
