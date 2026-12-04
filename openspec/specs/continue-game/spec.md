# continue-game Specification

## Purpose

Defines how the player continues a saved resort from the main menu: when Continue is available, which save it loads, how the game is restored, and what happens when a save cannot be used.

## Requirements

### Requirement: Continue reflects the saves on disk

The main menu SHALL enable Continue when at least one readable save exists in the save folder, and disable it when none does. The saves are checked every time the main menu is shown. Files that are not readable saves MUST be ignored.

#### Scenario: First save enables Continue
- **WHEN** the player saves a game and returns to the main menu
- **THEN** Continue is enabled with the caption "Pick up where you left off"

#### Scenario: Stray files ignored
- **WHEN** the save folder contains only a text file renamed to `notes.mgl`
- **THEN** Continue is disabled with the caption "No saved games yet"

### Requirement: Continue loads the most recent save

Choosing Continue SHALL load the save with the most recent saved time and open the Game scene in exactly the state that was saved. That covers:
- the resort name
- money and the clock
- lifts, buildings and terrain
- removed trees and rocks
- snow
- the camera view

#### Scenario: Most recent wins
- **WHEN** saves exist for "Alpenrose" (saved yesterday) and "Bergblick" (saved today) and the player chooses Continue
- **THEN** Bergblick is loaded

#### Scenario: Back where they left off
- **WHEN** the player builds two tow lifts, flattens an area, saves, quits, starts the game again and chooses Continue
- **THEN** both lifts, the flattened ground, the cleared trees, the balance, the clock and the camera view are as they were when saved

### Requirement: Damaged saves fall back to the backup

When the main save file cannot be read (wrong checksum, cannot be decompressed or decoded), the game SHALL load `<slug>.mgl.bak` instead. When the backup cannot be used either, the game MUST return to the main menu and show a message that the save could not be loaded and why. The files MUST be left unchanged.

#### Scenario: Backup used
- **WHEN** `alpenrose.mgl` is damaged and `alpenrose.mgl.bak` is intact, and the player chooses Continue
- **THEN** the game loads from the backup

#### Scenario: Both damaged
- **WHEN** both `alpenrose.mgl` and its backup are damaged and the player chooses Continue
- **THEN** the main menu shows "This save could not be loaded" with the reason, and neither file is changed

### Requirement: Saves for another map are refused

A save SHALL only be loaded when its base map id and checksum match the map the game ships with. Otherwise the game MUST refuse it with a message, and the file MUST NOT be changed.

#### Scenario: Map changed
- **WHEN** a save refers to a base map checksum that differs from the shipped map
- **THEN** loading is refused with a message that the save was made for a different map
