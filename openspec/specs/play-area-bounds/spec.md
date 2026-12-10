# play-area-bounds Specification

## Purpose

The revealed part of the base map that the player can look at and use. A new game reveals only a small start area at the foot of the mountain, and the play area grows as more named areas are revealed, so the resort opens up step by step.

## Requirements

### Requirement: The play area is made of named areas

The map SHALL be divided into named areas, each a closed outline on the map (in map metres). The play area is the union of the areas that have been revealed. Areas may touch or overlap, and their outlines and names are set in the play-area settings.

#### Scenario: Union of revealed areas
- **WHEN** two touching areas are revealed
- **THEN** a point in either of them is inside the play area, and a point in neither is outside it

### Requirement: A new game reveals only the start area

A new game SHALL reveal only the area marked as the start area. The default start area covers the valley floor, the apron and the lowest part of the ramp at the foot of the mountain: x 1448–2648 m and z 150–1350 m on the map, where z runs north and uphill. It is smaller than a quarter of the map. The next area uphill, Lower slopes, starts at the start area's northern edge (z 1350 m), so the two touch without overlapping.

#### Scenario: Start of a game
- **WHEN** the player starts a new game
- **THEN** only the start area is revealed, and its size is less than 25% of the 4,096 × 4,096 m map

#### Scenario: Room up the hill
- **WHEN** the player starts a new game and the points (2000, 1300) and (2000, 1400) are queried
- **THEN** the first is inside the play area and the second is not

#### Scenario: Slope up to the new edge
- **WHEN** the player draws a slope in a new game that stays within x 1448–2648 m and below z 1350 m
- **THEN** the slope is not refused for leaving the play area

#### Scenario: Lower slopes adds only new land
- **WHEN** Lower slopes is revealed after the start area
- **THEN** the play area reaches z 1800 m, and no point of Lower slopes lies inside the start area apart from their shared edge at z 1350 m

### Requirement: Areas are revealed one at a time

The game SHALL be able to reveal any area that is not yet revealed. The play-area settings give a default reveal order. Revealing an area adds it to the play area at once and never removes another area. An area that is already revealed stays revealed.

#### Scenario: Reveal the next area
- **WHEN** the next area in the reveal order is revealed
- **THEN** the play area contains both the start area and the new area

#### Scenario: Revealing twice
- **WHEN** an area that is already revealed is revealed again
- **THEN** the play area does not change

#### Scenario: Everything revealed
- **WHEN** every area in the reveal order has been revealed
- **THEN** there is no next area to reveal, and asking for one changes nothing

### Requirement: The camera's focus point stays in the play area

The camera's focus point SHALL stay inside the play area. Panning or zooming towards the outside stops the focus point at the edge, sliding along the edge rather than stopping dead. The camera itself may be outside the play area, so the player can see the scenery beyond it.

#### Scenario: Pan into a locked area
- **WHEN** the player pans towards the edge of the start area and keeps dragging past it
- **THEN** the focus point stops at the edge of the play area and does not go further

#### Scenario: Slide along the edge
- **WHEN** the player pans diagonally against a straight edge of the play area
- **THEN** the focus point keeps moving along the edge

#### Scenario: Scenery beyond is visible
- **WHEN** the focus point is at the edge of the start area and the view looks towards the summit
- **THEN** the mountain beyond the play area is shown on screen

### Requirement: Revealed areas open to the camera at once

After an area is revealed, the camera SHALL be able to move its focus point into that area straight away, with no reload of the scene.

#### Scenario: Pan into a new area
- **WHEN** the area uphill of the start area is revealed and the player then pans uphill
- **THEN** the focus point moves past the old edge into the new area

### Requirement: The play area can be queried

Other systems SHALL be able to ask whether a map point lies inside the play area, which areas are revealed, and be told when an area is revealed. Build tools and the locked-areas overlay use this.

#### Scenario: Point query
- **WHEN** a point in the start area and a point on the summit are queried at the start of a game
- **THEN** the first is inside the play area and the second is not

#### Scenario: Reveal notice
- **WHEN** an area is revealed
- **THEN** every listener registered for reveal notices is told which area was revealed

### Requirement: Reveal the next area for development

The camera read-out in the editor and development builds SHALL have a Reveal next area button that reveals the next area in the reveal order, and a Reset areas button that goes back to only the start area. Release builds MUST NOT include them.

#### Scenario: Test expansion
- **WHEN** a developer presses Reveal next area twice and then Reset areas
- **THEN** the play area first grows by two areas and then shrinks back to the start area, and the camera's focus point is moved back inside it

### Requirement: Revealed areas are saved

A save SHALL contain the ids of the revealed areas. Loading MUST restore exactly those areas before the camera is placed, so the camera and the build tools use the saved play area at once. A save from an older format, which has no revealed areas, MUST load with only the start area revealed. An unknown area id in a save MUST be skipped and logged.

#### Scenario: Round trip
- **GIVEN** the start area and Lower slopes are revealed
- **WHEN** the game is saved and continued
- **THEN** the play area is the start area and Lower slopes, and the camera can move into Lower slopes

#### Scenario: Older save
- **WHEN** a save from the previous format version is loaded
- **THEN** only the start area is revealed

### Requirement: Building only inside the play area

Every build tool SHALL refuse to place anything outside the play area: lift stations and poles, buildings, parking lots, slopes and terrain edits. A preview that reaches outside MUST be shown as invalid with the reason "Outside your land". After an area is revealed, placement in it MUST be allowed at once.

#### Scenario: Lift into locked land
- **WHEN** the player places a tow lift's end station in Lower slopes while only the start area is revealed
- **THEN** the preview is invalid with the reason "Outside your land" and Confirm is disabled

#### Scenario: After the purchase
- **WHEN** Lower slopes is bought and the player places the same end station again
- **THEN** the play-area check no longer refuses it
