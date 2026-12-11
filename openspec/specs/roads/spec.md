# roads Specification

## Purpose

Roads in the valley that connect parking lots and bus stops to the outside world: the fixed valley road every game starts with, the road tool the player draws new roads with, and the road network cars and buses drive on.

## Requirements

### Requirement: Valley road

Every game SHALL have a valley road: a 6 m wide road that enters the map at a fixed point on its edge and runs onto the valley floor. It MUST be in place in a new game and in every loaded game, cost nothing to build or run, and MUST NOT be removable. Cars and buses enter and leave the map at its end on the map edge.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the valley road is shown from the map edge onto the valley floor, and the balance is unchanged

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** the valley road is in place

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

Built roads SHALL be shown as a cleared, packed surface following the ground, with clear edges, in the design system's palette, and MUST carry the same packed-snow look as the service road after snowfall.

#### Scenario: Built road
- **WHEN** a road is built
- **THEN** it is shown as a 6 m wide packed surface along its points

### Requirement: Road network

The valley road and all built roads SHALL form one road network where roads join at shared points and crossings. A place is reachable by road when a path along the network leads to it from the valley road's map-edge end.

#### Scenario: Joined road
- **GIVEN** a road built from the valley road to a parking lot entrance
- **WHEN** the lot's road connection is checked
- **THEN** the lot is reachable from the map edge

### Requirement: Roads are saved

Built roads SHALL be saved with the game and restored on load with the same points.

#### Scenario: Round trip
- **WHEN** the player builds a road, saves and loads
- **THEN** the road is in the same place with the same points
