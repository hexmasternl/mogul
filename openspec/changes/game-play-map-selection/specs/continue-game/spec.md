# Spec Delta

## MODIFIED Requirements

### Requirement: Saves for another map are refused

A save SHALL be loaded on the map its header names. It is only loaded when that map id is in the map catalogue and the checksum matches the map the game ships with under that id. Otherwise the game MUST refuse it with a message, and the file MUST NOT be changed.

#### Scenario: Map changed
- **WHEN** a save refers to a map checksum that differs from the shipped map with the same id
- **THEN** loading is refused with a message that the save was made for a different map

#### Scenario: Save on another catalogue map
- **WHEN** the newest save was made on the low range and the player chooses Continue
- **THEN** the game loads the low range and restores the resort on it

#### Scenario: Unknown map
- **WHEN** a save names a map id that is not in the map catalogue
- **THEN** loading is refused with a message that the save's map is not available, and the file is unchanged
