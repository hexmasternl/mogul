# Spec Delta

## MODIFIED Requirements

### Requirement: The play area is made of named areas

The map SHALL be divided into named areas, each a closed outline on the map (in map metres). The play area is the union of the areas that have been revealed. Areas may touch or overlap, and their outlines and names are set in the play-area settings. Every map in the map catalogue has its own set of areas; a game uses the set of the map it is played on.

#### Scenario: Union of revealed areas
- **WHEN** two touching areas are revealed
- **THEN** a point in either of them is inside the play area, and a point in neither is outside it

#### Scenario: Areas follow the map
- **WHEN** a new game starts on a map other than the base map
- **THEN** the play area's named areas are those of that map, not those of the base map

### Requirement: A new game reveals only the start area

A new game SHALL reveal only the area marked as the start area of the map it is played on. On the base map, the default start area covers the valley floor, the apron and the lowest part of the ramp at the foot of the mountain: x 1448–2648 m and z 150–1350 m on the map, where z runs north and uphill. It is smaller than a quarter of the map. The next area uphill, Lower slopes, starts at the start area's northern edge (z 1350 m), so the two touch without overlapping.

#### Scenario: Start of a game
- **WHEN** the player starts a new game
- **THEN** only the start area is revealed, and its size is less than 25% of the 4,096 × 4,096 m map

#### Scenario: Room up the hill
- **WHEN** the player starts a new game on the base map and the points (2000, 1300) and (2000, 1400) are queried
- **THEN** the first is inside the play area and the second is not

#### Scenario: Slope up to the new edge
- **WHEN** the player draws a slope in a new game on the base map that stays within x 1448–2648 m and below z 1350 m
- **THEN** the slope is not refused for leaving the play area

#### Scenario: Lower slopes adds only new land
- **WHEN** Lower slopes is revealed after the start area on the base map
- **THEN** the play area reaches z 1800 m, and no point of Lower slopes lies inside the start area apart from their shared edge at z 1350 m
