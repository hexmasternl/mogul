# Spec Delta

## Purpose

How the player sets up a new game before it starts: the game mode, the resort name and the difficulty on the New game screen, and how that setup travels with the game into its saves.

## ADDED Requirements

### Requirement: Mode is the first step

The New game screen SHALL open on a mode step with three cards: **Career**, **Scenario** and **Sandbox**, each with a name and a one-line description as visible text. Career SHALL be selected when the step opens. **Next** goes to the selected mode's next step; **Back** returns to the main menu without starting a game.

#### Scenario: Mode cards
- **WHEN** the player chooses New game on the main menu
- **THEN** the mode step shows the Career, Scenario and Sandbox cards with their descriptions, and Career is selected

#### Scenario: Back to the main menu
- **WHEN** the player chooses Back on the mode step
- **THEN** the main menu is shown and no game has started

### Requirement: Career and Sandbox setup step

After choosing Career or Sandbox, the screen SHALL show the map cards, a resort name field and, for Career only, the difficulty choice. **Back** returns to the mode step and keeps the chosen mode. **Start** begins the game.

#### Scenario: Career setup
- **WHEN** the player selects Career and chooses Next
- **THEN** the map cards, the resort name field and the difficulty choice are shown, with the base map and Normal selected

#### Scenario: Sandbox setup has no difficulty
- **WHEN** the player selects Sandbox and chooses Next
- **THEN** the map cards and the resort name field are shown, and no difficulty choice is shown

### Requirement: Resort name on the setup step

The resort name field SHALL be filled with a suggested name and follow the resort-identity name rules. When the name breaks a rule or its slug is already used by a saved resort, the field MUST show the reason as text and **Start** MUST be disabled.

#### Scenario: Valid name
- **WHEN** the player types "Alpenrose" and chooses Start in a Career setup
- **THEN** the game starts with the resort named "Alpenrose" and its first save is `alpenrose.mgl`

#### Scenario: Slug already used
- **GIVEN** a saved resort with the slug `alpenrose`
- **WHEN** the player types "Alpenrose" on the setup step
- **THEN** the field says the name is already used and Start is disabled

### Requirement: Scenario step

After choosing Scenario, the screen SHALL show one card per scenario in the scenario catalogue, each with its name, description, map name, difficulty name and deadline as visible text, and a resort name field. The first scenario SHALL be selected. **Back** returns to the mode step; **Start** begins the selected scenario.

#### Scenario: Scenario list
- **WHEN** the player selects Scenario and chooses Next
- **THEN** one card per scenario is shown with its name, description, map, difficulty and deadline, and the first card is selected

### Requirement: Start uses the chosen setup

**Start** SHALL begin a new game with the chosen mode, map, resort name and difficulty, or with the selected scenario's map, difficulty and start state. The game MUST know its setup from its first frame.

#### Scenario: Hard career
- **WHEN** the player starts a Career game on Hard
- **THEN** the game runs with the Hard difficulty values and its setup reads Career, Hard

#### Scenario: Scenario start
- **WHEN** the player starts the scenario "Five thousand skiers"
- **THEN** the game runs in Scenario mode with that scenario's map, difficulty, start state and goals

### Requirement: Setup is saved with the game

The game's setup (mode, difficulty values, scenario id and scenario state) SHALL be written to every save and restored on load. A save that has no setup MUST load as Career with Normal difficulty.

#### Scenario: Round trip
- **WHEN** a Custom-difficulty Career game is saved and continued
- **THEN** the loaded game has the same mode and the same five difficulty values

#### Scenario: Older save
- **WHEN** a save written before game setups existed is continued
- **THEN** it loads as a Career game with Normal difficulty and plays exactly as before

### Requirement: The setup steps work with touch and keyboard

Every action on every setup step SHALL be reachable by tap or click on targets of at least 44 × 44 px, with nothing shown only on hover and no right-click. Card lists scroll when they don't fit a 1280 × 720 window. Arrow keys, Enter and Escape (move selection, Next or Start, Back) are optional extras.

#### Scenario: Touch only
- **WHEN** a player using touch alone sets up a Custom-difficulty Career game in a 1280 × 720 window
- **THEN** they can choose the mode, map, name and every difficulty value and start the game without a keyboard, hover or right-click

#### Scenario: Escape steps back
- **WHEN** the player presses Escape on the Career setup step
- **THEN** the mode step is shown with Career still selected
