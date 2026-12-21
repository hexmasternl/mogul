# Spec Delta

## MODIFIED Requirements

### Requirement: Saves contain the full game state

A save SHALL contain everything needed to continue the game exactly as it was:
- the resort name and slug
- the game setup: mode, the five difficulty values, and in a scenario its id, deadline, last goal values and outcome
- the game clock
- money
- every built lift, with the inputs it was built from and its running state
- every building
- terrain edits
- removed trees and rocks
- snow state
- the state of every seeded random stream
- the camera view

Saving and then loading MUST give a game whose own save is identical in content. Saving and loading MUST also give a game that runs on exactly as the original would. Any state later added to the running game MUST be added to the save, or be explicitly declared as not saved with a reason.

#### Scenario: Round trip
- **WHEN** a game with tow, chair and detachable lifts, cleared trees, fallen snow and a renamed resort is saved, loaded and saved again
- **THEN** the second save's content is identical to the first

#### Scenario: The running state continues
- **WHEN** a game is saved, the saved game is loaded, and both the original and the loaded game advance by 60 seconds of game time
- **THEN** both are in the same state, including every lift carrier's position

#### Scenario: Unsaved state is caught
- **WHEN** a developer adds new state to the running game without adding it to the save or declaring it not saved
- **THEN** the automated tests fail and name the missing state

#### Scenario: Setup round trip
- **WHEN** a Hard Career game, a Sandbox game and a scenario game are each saved, loaded and saved again
- **THEN** each second save holds the same mode, difficulty values and scenario state as the first
