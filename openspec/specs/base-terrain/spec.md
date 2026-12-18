# base-terrain Specification

## Purpose

The shared landform every Mogul game is played on: one valley for the village and one 1,600 m mountain above it. It is generated once, committed as a fixed map, and loaded read-only into every game.

## Requirements

### Requirement: Map size and altitude reference

The base map SHALL cover 4,096 × 4,096 m. Every point on it has an altitude in metres above sea level. The valley floor is the reference level, at 1,200 m.

#### Scenario: Map bounds
- **WHEN** the base map is loaded
- **THEN** its playable ground covers 4,096 m east–west and 4,096 m north–south

#### Scenario: Valley reference altitude
- **WHEN** the altitude is queried at the centre of the valley floor
- **THEN** it is 1,200 m (±15 m)

### Requirement: Mountain height

The mountain SHALL rise 1,600 m above the valley floor. Its summit is at 2,800 m (±10 m), and no point on the map is higher.

#### Scenario: Summit altitude
- **WHEN** the highest point of the base map is found
- **THEN** it lies on the mountain and its altitude is between 2,790 m and 2,810 m

### Requirement: Flat, empty valley floor

The map SHALL contain a valley floor of at least 1.2 km² at 1,200 m (±15 m), where at least 90% of the ground is 5° or flatter. The valley floor holds no trees, rocks, shacks, roads or other objects, so that the village can be built there.

#### Scenario: Valley is flat
- **WHEN** steepness is measured over the valley floor
- **THEN** at least 90% of its area is 5° or flatter and none of it is steeper than 10°

#### Scenario: Valley is empty
- **WHEN** the base map's objects are listed
- **THEN** none of them lies on the valley floor

### Requirement: Gentle apron at the foot of the mountain

Between the valley floor and the mountain, the ground SHALL stay at 10° or flatter for at least 300 m uphill from the valley edge, across a width of at least 400 m. The first drag lift and nursery slope always have room there.

#### Scenario: Apron measured uphill
- **WHEN** steepness is sampled along the fall line from the valley edge, anywhere across the apron's 400 m width
- **THEN** every 30 m stretch within the first 300 m is 10° or flatter

### Requirement: Steepness varies and grows with height

Steepness SHALL be measured along the fall line over 30 m stretches. Across the mountain (above the apron), at least 15% of the area SHALL be under 15°, at least 30% between 15° and 30°, at least 15% between 30° and 45°, and at least 2% steeper than 45°. The share of ground steeper than 30° SHALL be larger above the treeline than below it.

#### Scenario: Steepness mix
- **WHEN** the mountain's area is grouped by steepness
- **THEN** each band meets its minimum share

#### Scenario: Steeper higher up
- **WHEN** the share of ground steeper than 30° is compared above and below 2,200 m
- **THEN** the share above 2,200 m is larger

### Requirement: Cliffs and rock walls

The mountain SHALL include rock walls: connected areas steeper than 45°, with at least one drop of 80 m or more in height. Most of the rock walls lie above the treeline.

#### Scenario: A sheer drop exists
- **WHEN** the base map is searched for connected ground steeper than 45°
- **THEN** at least one such area spans 80 m or more in height

### Requirement: An easy way down exists

At least one continuous corridor, 30 m wide or wider, SHALL lead from the treeline down to the apron, with no 30 m stretch along it steeper than 25°. The corridor may wind and may pass through forest.

#### Scenario: Blue corridor from the treeline
- **WHEN** a route search runs from 2,200 m to the apron, using only ground of 25° or less along a 30 m wide path
- **THEN** at least one route is found

### Requirement: Generated once and committed

The base map SHALL be produced by a generator that is given a seed and a set of settings. The same seed and settings MUST always produce the same landform and the same objects. The output is committed to the repository. The game MUST NOT generate the map while it runs.

#### Scenario: Regeneration is stable
- **WHEN** the generator runs twice with the same seed and settings
- **THEN** both runs produce the same heights (within 1 cm) and the same objects at the same positions

#### Scenario: No generation at runtime
- **WHEN** a new game starts
- **THEN** the committed base map is loaded, and the generator does not run

### Requirement: Every game uses the same base map

Every new game, in every level or scenario, SHALL start on the committed base map. Things that differ per game (money, unlocked areas, buildings) are added on top of it and never replace it.

#### Scenario: Two new games
- **WHEN** the player starts a new game, returns to the main menu and starts another new game
- **THEN** both games show the same landform, forest, rocks, roads and shacks

### Requirement: Play never changes the committed map

A running game SHALL work on its own copy of the base map. Nothing that happens in a game, including in the editor's Play mode, may change the committed map.

#### Scenario: Terrain edited during play
- **WHEN** a game changes the height of the ground or removes a tree, and Play mode is then left
- **THEN** the committed base map is unchanged

### Requirement: Altitude and steepness can be queried

The game SHALL be able to give the altitude (m) and the steepness (degrees, over 30 m along the fall line) at any point on the base map. Other systems use these values, for example piste colours and weather by altitude.

#### Scenario: Query a point
- **WHEN** the altitude and steepness are queried at a point on the apron
- **THEN** the altitude is between 1,200 m and 1,300 m and the steepness is 10° or less

### Requirement: The Game scene shows the base map

When a game starts, the Game scene SHALL show the base map from a fixed overview, with the valley in front and the summit in view. A single sun lights it, and there is a sky and distance fog. The map's outer edges MUST NOT show as a drop into empty space.

#### Scenario: Overview on start
- **WHEN** a new game starts
- **THEN** the valley floor and the summit are both visible, lit by the sun, with sky behind the mountain

#### Scenario: No visible map edge
- **WHEN** the overview is shown
- **THEN** no edge of the map shows as a drop into empty space

### Requirement: Fits the frame budget

With the full map and all its objects shown from the overview, terrain and objects together SHALL take no more than 4 ms of GPU time per frame at 1920×1080 on the Medium quality tier, on the reference laptop (integrated graphics, 2022 or newer).

#### Scenario: Profiled overview
- **WHEN** the overview is profiled on the reference laptop at 1080p Medium
- **THEN** terrain, trees, rocks and shacks together take no more than 4 ms of GPU time per frame

### Requirement: Buildable start area

The start area of a new game (x 1448–2648 m, z 150–1350 m) SHALL be mostly buildable: at least 85% of its area SHALL be 30° or flatter, and no connected patch of ground steeper than 35° inside it SHALL cover more than 2,500 m². To get there, the foot of the mountain across the start area reaches at most 80 m further into the valley, with a longer, gentler climb. All other `base-terrain` requirements still hold.

#### Scenario: Buildable share
- **WHEN** steepness is measured over the start area of the committed base map
- **THEN** at least 85% of its area is 30° or flatter

#### Scenario: No large steep rock patch
- **WHEN** the start area is searched for connected ground steeper than 35°
- **THEN** no such patch covers more than 2,500 m²

#### Scenario: Valley still large enough
- **WHEN** the valley floor of the committed base map is measured
- **THEN** it covers at least 1.2 km² at 1,200 m (±15 m), at least 90% of it is 5° or flatter, and the valley road lies on it

### Requirement: Foot reshaping leaves the upper mountain unchanged

The foot reshaping SHALL change heights only inside its band at the foot of the mountain and the band's blend zone. Ground above the band and outside the start area's width plus blend MUST keep the heights the generator gives without the reshaping. With its settings at zero the reshaping MUST change nothing.

#### Scenario: Upper mountain unchanged
- **WHEN** the generator runs twice with the same seed and settings, once with the foot reshaping and once without
- **THEN** heights above the band's top line and outside its width plus blend are the same within 1 cm, and heights inside the band differ

#### Scenario: Reshaping off
- **WHEN** the generator runs with the foot-reshaping settings at zero
- **THEN** it produces the same heights as before the reshaping step was added
