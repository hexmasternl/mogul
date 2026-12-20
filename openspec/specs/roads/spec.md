# roads Specification

## Purpose

Roads in the valley that connect parking lots and bus stops to the outside world: the fixed valley road every game starts with, the road tool the player draws new roads with, and the road network cars and buses drive on.

## Requirements

### Requirement: Road card in the Services picker

The Services picker SHALL show a Road card. Choosing it MUST start the road tool; Cancel in the tool MUST end it and leave no road behind.

#### Scenario: Start the road tool
- **WHEN** the player opens Build, Services and chooses Road
- **THEN** the road tool starts and asks for a starting point on an existing road

### Requirement: Drawing a road point by point

A new road SHALL start on an existing road. The player MUST add points one at a time by click or tap; each new segment runs from the last point to the new one and is previewed with its length and price. An Undo last point button MUST remove the last point.

#### Scenario: Draw by touch
- **GIVEN** the road tool is active
- **WHEN** the player taps a point on the valley road, then taps two points on the valley floor
- **THEN** a two-segment road preview is shown from the valley road, with its total length and price

#### Scenario: Start off the road
- **WHEN** the player's first tap is not on an existing road
- **THEN** no point is added and the tool shows "Start on a road"

#### Scenario: Undo
- **GIVEN** a preview with three points
- **WHEN** the player chooses Undo last point
- **THEN** the preview has two points

### Requirement: Road placement rules

Every road segment SHALL be 6 m wide, lie fully on the valley floor inside the play area, and be no steeper than 7° along its length. It MUST NOT cross a building, a parking lot, a bus stop, a lift station, a lift corridor or a slope. Roads MAY cross or join other roads.

#### Scenario: Too steep
- **WHEN** the player adds a point that makes a segment steeper than 7° along its length
- **THEN** that segment shows as invalid with the reason "Too steep" and Confirm is disabled

#### Scenario: Building in the way
- **WHEN** a segment of the preview crosses an apartment
- **THEN** that segment shows as invalid with the reason "A building is in the way" and Confirm is disabled

#### Scenario: Off the valley floor
- **WHEN** a segment leaves the valley floor
- **THEN** that segment shows as invalid with the reason "Roads stay in the valley" and Confirm is disabled

### Requirement: Confirm and Cancel

The road tool SHALL show Confirm and Cancel buttons of at least 44 × 44 reference pixels. Confirm MUST be enabled only when the preview has at least two points and every segment is valid; it builds the road. Cancel MUST discard the preview.

#### Scenario: Confirm
- **GIVEN** a valid preview of 120 m
- **WHEN** the player confirms
- **THEN** a 120 m road is built and its price is taken from the balance

#### Scenario: Cancel
- **WHEN** the player cancels a preview
- **THEN** no road is built and the balance is unchanged

### Requirement: Road costs

A road SHALL cost its price per metre from the price list, quoted before Confirm and charged on Confirm, and MUST NOT be built when the balance cannot pay it. Every built road MUST have a running cost per metre per game hour, booked as snow clearing.

#### Scenario: Not enough money
- **GIVEN** a balance below the quoted price of a valid road preview
- **WHEN** the player tries to confirm
- **THEN** no road is built and the tool says the money is short

### Requirement: Roads look like roads

Built roads and the main road SHALL be shown as a cleared, dark road surface following the ground, with snow banks or edge posts along both sides, in the design system's palette. They MUST keep this look after snowfall, and MUST be clearly told apart from the snow around them at the default camera distance in both the Day and the Night theme. At the look-and-feel level (`docs/look-and-feel.md` §7.13):

- The surface MUST be in the `road-surface` colour with the shared `asphalt` surface detail at real-world scale. It shows a faint centre line, and the two wheel tracks of each lane are slightly darker.
- Snow banks MUST have a rounded cross-section with a wide, shallow skirt into the ground snow. The banks are in the `road-bank` colour, with a dirty grey-brown band along their lower edge on the road side.
- Edge posts MUST be upright road posts in the `road-post` colour, about 1.2 m tall, with a dark top cap and a silver reflector band. The reflector band MUST NOT glow at night.
- The road surface, banks and posts MUST use only the shared materials, with baked or computed shading that is darker where a bank meets the road and where a post meets the ground.

#### Scenario: Built road
- **WHEN** a road is built
- **THEN** it is shown as a 6 m wide cleared surface along its points, with snow banks or edge posts on both sides

#### Scenario: Visible on snow
- **GIVEN** a new game on a snowy map, seen from the default camera
- **WHEN** the scene is shown in the Day theme and then in the Night theme
- **THEN** the main road is clearly visible against the snow in both themes

#### Scenario: Road up close
- **WHEN** a road is viewed from the closest game camera distance in daylight
- **THEN** its surface shows an asphalt texture with a faint centre line, the banks are rounded with a darker, dirty lower edge, and the edge posts show a dark cap and a silver reflector band

#### Scenario: Posts at night
- **WHEN** a road is viewed at 22:00
- **THEN** the edge posts and their reflector bands are lit only like the rest of the scene and do not glow

#### Scenario: Shared materials
- **WHEN** the materials used to draw roads, banks and edge posts are listed
- **THEN** they are the shared detail materials only, and the edge posts are drawn instanced

### Requirement: Road network

The main road and all built roads SHALL form one road network where roads join at shared points and crossings. A place is reachable by road when a path along the network leads to it from either end of the main road.

#### Scenario: Joined road
- **GIVEN** a road built from the main road to a parking lot entrance
- **WHEN** the lot's road connection is checked
- **THEN** the lot is reachable from both ends of the main road

### Requirement: Roads are saved

Built roads SHALL be saved with the game and restored on load with the same points.

#### Scenario: Round trip
- **WHEN** the player builds a road, saves and loads
- **THEN** the road is in the same place with the same points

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
