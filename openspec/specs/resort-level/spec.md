# resort-level Specification

## Purpose

The resort level: one number that says how far the resort has grown, derived from the revealed areas, shown to the player and readable by other systems.

## Requirements

### Requirement: Level follows the revealed areas

The resort level SHALL equal the number of revealed areas: 1 when only the start area is revealed, up to the number of areas on the map. It is derived from the revealed areas and is not stored on its own.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the resort level is 1

#### Scenario: After a purchase
- **WHEN** the player buys Lower slopes
- **THEN** the resort level is 2

### Requirement: Level titles

Each level SHALL have a player-facing title from the unlock settings. The default titles are: 1 Bunny hill, 2 Lower mountain, 3 West flank, 4 East flank, 5 Upper mountain, 6 Full mountain.

#### Scenario: Title of level 2
- **WHEN** the resort level is 2
- **THEN** its title is "Lower mountain"

### Requirement: Level change notice

Other systems SHALL be able to read the resort level and title, and be told when the level changes. Loading a save MUST NOT be reported as a level change.

#### Scenario: Listener told
- **WHEN** an area is revealed
- **THEN** every level listener is told the new level once

### Requirement: Level shown in the HUD

The Resort pill SHALL show the resort level as a number, and the Resort menu SHALL show the level and its title as text, for example "Level 2 · Lower mountain". Both MUST update as soon as the level changes.

#### Scenario: HUD after a purchase
- **WHEN** the player buys Lower slopes
- **THEN** the Resort pill shows 2 and the Resort menu reads "Level 2 · Lower mountain"
