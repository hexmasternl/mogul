# hotel-placement Specification

## Purpose

Defines where a hotel can stand and how it sits on the ground: only in the valley, only on fairly flat ground, with its ground floor level at the highest point under it and a stone plinth closing the gap to the terrain.

## Requirements

### Requirement: Valley only

A hotel SHALL be placeable only where its whole footprint, every module of every wing, lies inside the valley region of the map. Placement on the apron or the mountain MUST be invalid with the reason "outside the valley". A footprint partly outside the playable map MUST be invalid with the reason "outside the map".

#### Scenario: In the valley
- **WHEN** a Medium hotel is checked on flat ground fully inside the valley
- **THEN** the placement is valid

#### Scenario: Wing reaches the apron
- **WHEN** a hotel is checked where its entrance block is in the valley but one end cap lies on the apron
- **THEN** the placement is invalid with the reason "outside the valley"

#### Scenario: Off the map
- **WHEN** a hotel is checked where part of a wing lies outside the playable map
- **THEN** the placement is invalid with the reason "outside the map"

### Requirement: Flatness check

A placement SHALL be invalid when the ground anywhere under the footprint is steeper than 5°, or when the highest and lowest terrain points under the footprint are more than 1.5 m apart. The check MUST give the reason, "too steep" or "too uneven", so the build tool can show it. "Too steep" takes priority when both apply.

#### Scenario: Gentle valley floor
- **WHEN** a hotel is checked on valley ground no steeper than 2° that varies by 0.8 m under the footprint
- **THEN** the placement is valid

#### Scenario: Too steep
- **WHEN** a hotel is checked where part of the ground under one wing is 8° steep
- **THEN** the placement is invalid with the reason "too steep"

#### Scenario: Too uneven
- **WHEN** a wide Large hotel is checked on an even 3° slope where the ground under its footprint drops 2.5 m
- **THEN** the placement is invalid with the reason "too uneven"

### Requirement: Wider hotels are checked as a whole

The check SHALL cover the hotel's full footprint for its current shape and sections per wing, so adding a section can turn a valid placement invalid, and removing one can make it valid again.

#### Scenario: Section pushes onto a slope
- **WHEN** a section is added to a valid hotel so that the new end of that wing lies on ground steeper than 5°
- **THEN** the placement becomes invalid with the reason "too steep"

#### Scenario: Angled footprint
- **WHEN** an Angled hotel is checked
- **THEN** the ground under both wings is checked along their angled direction, not along a straight line

### Requirement: Ground floor at the highest point

A placed hotel SHALL rest with its ground floor horizontal and at the altitude of the highest terrain point under its footprint, so no part of the building is below the ground. All modules MUST share that one floor height.

#### Scenario: Floor height
- **WHEN** a hotel is placed where the terrain under its footprint ranges from 1,200.2 m to 1,201.1 m
- **THEN** its ground floor is at 1,201.1 m and level along all wings

### Requirement: Plinth meets the ground

A placed hotel SHALL stand on a continuous stone plinth along its whole outline that reaches from the ground floor down into the terrain everywhere, so no gap shows between the building and the ground.

#### Scenario: No gap
- **WHEN** a hotel is placed on ground that varies by 1 m under its footprint
- **THEN** along the whole outline the plinth reaches down to or below the terrain, and it is tallest where the ground is lowest

### Requirement: Placement result is deterministic

The placement check and the resulting floor height and plinth depth SHALL depend only on the terrain heights, the valley region, the layout, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same layout is checked twice at the same position and rotation on the same terrain
- **THEN** both checks give the same validity, reason, floor height and plinth depth

### Requirement: No overlap with other buildings

A hotel placement SHALL be invalid with the reason "space taken" when any module of its footprint, for its current shape and sections per wing, overlaps the footprint of a standing building: an apartment, chalet, guesthouse, hostel, another hotel, a food and drink venue, a retail or service building, a ski school, a ski garden or a parking lot. In turn, every other building's placement check MUST treat a standing hotel's full footprint, both wings, as taken. "Outside the map" and "outside the valley" take priority over "space taken", and "space taken" takes priority over "too steep" and "too uneven".

#### Scenario: Wing over a chalet
- **WHEN** a hotel is checked where the end cap of its right wing overlaps a built chalet
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Apartment beside an Angled hotel
- **WHEN** an apartment is checked where it overlaps only the left wing of a built Angled hotel
- **THEN** the apartment placement is invalid with the reason "space taken"

#### Scenario: Next to each other
- **WHEN** a hotel is checked right next to a built apartment, with no part of their footprints overlapping
- **THEN** the hotel placement is not refused for space
