## ADDED Requirements

### Requirement: Main road

Every game SHALL have a main road: a fixed, 6 m wide, two-way road with two ends on the map edge. Seen from the default camera, which looks north at the mountain, it MUST enter at the west map edge in the valley and run towards the mountain. Near the foot of the mountain it MUST make a smooth right turn and follow the foot of the mountain eastwards across the start area. It MUST then make a second smooth right turn and run south to the south map edge. Every turn has a radius of at least 60 m. At least 1 km of the main road MUST lie inside the start area on the valley floor. The main road MUST be in place in a new game and in every loaded game, cost nothing to build or run, and MUST NOT be removable. Cars enter and leave the map at either of its two ends.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the main road runs from the west map edge to the south map edge with two right turns, at least 1 km of it lies inside the start area, and the balance is unchanged

#### Scenario: Two ends
- **WHEN** the road network of a new game is queried for its map-edge ends
- **THEN** it has exactly two: one on the west map edge and one on the south map edge

### Requirement: Where a road can start

While the road tool waits for its first point, every road it can start from (road points inside the play area) SHALL be highlighted, and the tool MUST show the hint "Tap a road to start" with a **Show road** button of at least 44 × 44 reference pixels. Show road MUST move the camera smoothly so that the main road point inside the play area nearest the current focus point is at the centre of the screen. The highlight MUST end when the first point is placed or the tool is cancelled.

#### Scenario: Highlight on start
- **WHEN** the player chooses the Road card
- **THEN** the main road and every built road inside the play area are highlighted, and the hint "Tap a road to start" is shown with Show road

#### Scenario: Show road by touch
- **GIVEN** the road tool is waiting for its first point and the camera looks at the mountain
- **WHEN** the player taps Show road
- **THEN** the camera moves until a point of the main road inside the play area is at the centre of the screen

#### Scenario: Start on the main road
- **GIVEN** the road tool is waiting for its first point
- **WHEN** the player taps a highlighted point of the main road inside the start area
- **THEN** the point is added and the highlight ends

### Requirement: Older saves keep their roads connected

When a save from before this change is loaded, the main road SHALL be laid. When a built road or a parking lot entrance was joined to the old valley road stub, the stub MUST stay in place as a fixed, free connector, extended in a straight line to the nearest point of the main road, so every place that was reachable by road stays reachable. When nothing was joined to the stub, it MUST be dropped.

#### Scenario: Road joined to the old stub
- **GIVEN** an older save with a built road starting on the old valley road stub and a connected lot at its end
- **WHEN** the save is loaded
- **THEN** the main road is in place, the stub joins it, and the lot is still connected

#### Scenario: Nothing on the stub
- **GIVEN** an older save with no road or lot joined to the old valley road stub
- **WHEN** the save is loaded
- **THEN** only the main road is in place

## MODIFIED Requirements

### Requirement: Roads look like roads

Built roads and the main road SHALL be shown as a cleared, dark road surface following the ground, with snow banks or edge posts along both sides, in the design system's palette. They MUST keep this look after snowfall, and MUST be clearly told apart from the snow around them at the default camera distance in both the Day and the Night theme.

#### Scenario: Built road
- **WHEN** a road is built
- **THEN** it is shown as a 6 m wide cleared surface along its points, with snow banks or edge posts on both sides

#### Scenario: Visible on snow
- **GIVEN** a new game on a snowy map, seen from the default camera
- **WHEN** the scene is shown in the Day theme and then in the Night theme
- **THEN** the main road is clearly visible against the snow in both themes

### Requirement: Road network

The main road and all built roads SHALL form one road network where roads join at shared points and crossings. A place is reachable by road when a path along the network leads to it from either end of the main road.

#### Scenario: Joined road
- **GIVEN** a road built from the main road to a parking lot entrance
- **WHEN** the lot's road connection is checked
- **THEN** the lot is reachable from both ends of the main road

## REMOVED Requirements

### Requirement: Valley road

**Reason**: The short valley road stub with one map-edge end is replaced by the two-ended main road, which players can find and start roads from.

**Migration**: See *Main road* and *Older saves keep their roads connected*: the main road is laid in every game, and the old stub is kept as a connector only when something was joined to it.
