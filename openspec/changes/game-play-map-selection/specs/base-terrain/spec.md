# Spec Delta

## MODIFIED Requirements

### Requirement: Generated once and committed

The base map, like every map in the map catalogue, SHALL be produced by a generator that is given a seed and a set of settings. The same seed and settings MUST always produce the same landform and the same objects. The output is committed to the repository. The game MUST NOT generate the map while it runs.

#### Scenario: Regeneration is stable
- **WHEN** the generator runs twice with the same seed and settings
- **THEN** both runs produce the same heights (within 1 cm) and the same objects at the same positions

#### Scenario: No generation at runtime
- **WHEN** a new game starts
- **THEN** the committed map chosen for that game is loaded, and the generator does not run

## REMOVED Requirements

### Requirement: Every game uses the same base map

**Reason**: The game now ships several maps (map-catalogue) and the player chooses one when starting a new game (map-selection).
**Migration**: Replaced by "Every game keeps the map it started on" below. The base map stays the default choice, keeps its id and checksum, and existing saves keep loading on it.

## ADDED Requirements

### Requirement: Every game keeps the map it started on

Every new game SHALL start on the map chosen on the New game screen, and stays on that map for its whole life, including after saving and loading. Things that differ per game (money, unlocked areas, buildings) are added on top of the map and never replace it.

#### Scenario: Two new games on the same map
- **WHEN** the player starts a new game on the base map, returns to the main menu and starts another new game on the base map
- **THEN** both games show the same landform, forest, rocks, roads and shacks

#### Scenario: Reloaded game keeps its map
- **WHEN** a game started on the glacier range is saved and loaded again
- **THEN** it shows the glacier range
