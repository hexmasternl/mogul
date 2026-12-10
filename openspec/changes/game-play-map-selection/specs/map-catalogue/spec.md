# Spec Delta

## Purpose

The list of mountain ranges the game ships with: what each map is, its altitudes, climate and play areas, and the rules every map must meet to be playable and fast enough.

## ADDED Requirements

### Requirement: The game ships a catalogue of maps

The game SHALL ship a catalogue of at least three maps: the base map (id `base`) and at least two more. Each map has a unique id, a name, a short description, a preview image, a climate preset and a difficulty hint (Easy, Normal or Hard).

#### Scenario: Catalogue contents
- **WHEN** the map catalogue is read
- **THEN** it holds at least three maps, one of them with id `base`, and every map has a non-empty id, name, description, preview image, climate preset and difficulty hint

#### Scenario: Unique ids
- **WHEN** the ids of all maps in the catalogue are compared
- **THEN** no two maps share an id

### Requirement: Each map has its own altitude profile

Every map SHALL define its valley floor altitude, treeline altitude, summit band altitude and summit altitude. Rules that depend on altitude (tree placement, summit lifts, weather heights) MUST use the profile of the map being played.

#### Scenario: Base map profile
- **WHEN** the base map's profile is read
- **THEN** its valley floor is 1,200 m, its treeline 2,200 m, its summit band 2,600 m and its summit 2,800 m

#### Scenario: Summit lift on another map
- **WHEN** a lift's top station is placed just above the summit band of a map whose summit band is not 2,600 m
- **THEN** the lift counts as a summit lift on that map

### Requirement: The new maps differ in altitude and character

The catalogue SHALL include a low range, whose valley floor is at least 300 m lower than the base map's and whose summit is below 2,200 m, and a high range, whose valley floor is at least 300 m higher than the base map's and whose summit is above 3,200 m.

#### Scenario: Low and high ranges
- **WHEN** the profiles of the catalogue's maps are compared with the base map's
- **THEN** one map has a valley floor at or below 900 m and a summit below 2,200 m, and another has a valley floor at or above 1,500 m and a summit above 3,200 m

### Requirement: Every map is generated once and committed

Every map SHALL be produced in the editor by the map generator from its own fixed seed and settings, and committed to the repository. The same seed and settings MUST produce the same map. The game MUST NOT generate a map while it runs.

#### Scenario: Regenerating a map
- **WHEN** the generator runs twice for one catalogue map with that map's seed and settings
- **THEN** both runs give the same heights (within 1 cm) and the same objects at the same positions

### Requirement: Every map is playable

Every map SHALL pass the map audit relative to its own profile: a flat, empty valley floor of at least 1.2 km²; a gentle apron (10° or flatter for 300 m uphill across 400 m); an easy way down from its treeline to the apron (no 30 m stretch steeper than 25°); and at least one rock wall with a drop of 80 m or more.

#### Scenario: Audit of a new map
- **WHEN** the map audit runs on any catalogue map
- **THEN** it reports the valley floor, apron, easy way down and rock wall checks as passed, measured against that map's valley floor and treeline

### Requirement: Each map has its own play areas and start view

Every map SHALL define its own named play areas, which one is the start area, and the camera view a new game opens with. The start area MUST contain the map's valley floor and apron and be smaller than a quarter of the map.

#### Scenario: Start area on a new map
- **WHEN** a new game starts on a map other than the base map
- **THEN** only that map's start area is revealed, it holds the valley floor and the apron, and its size is less than 25% of the map

### Requirement: Each map has a climate preset

Every map SHALL have a climate preset made of a temperature offset (°C) and a precipitation factor. The base map's preset MUST be neutral (offset 0 °C, factor 1), so its weather is unchanged.

#### Scenario: Neutral base preset
- **WHEN** the base map's climate preset is read
- **THEN** its temperature offset is 0 °C and its precipitation factor is 1

### Requirement: Every map fits the frame budget

With the full map and its objects shown from its start view, terrain and objects together SHALL take no more than 4 ms of GPU time per frame at 1920×1080 on the Medium quality tier on the reference laptop. A map SHALL load no more than 25% slower than the base map.

#### Scenario: Profiled start view of each map
- **WHEN** each catalogue map's start view is profiled on the reference laptop at 1080p Medium
- **THEN** terrain, trees, rocks and shacks together take no more than 4 ms of GPU time per frame
