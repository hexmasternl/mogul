## ADDED Requirements

### Requirement: Starting balance of a new game

A new game SHALL start with a balance of Tl 2,000,000. The amount is one constant of the game, the same in every new game. Loading a saved game MUST restore the saved balance instead.

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** the balance is Tl 2,000,000 before anything is built

#### Scenario: Loaded game keeps its money
- **WHEN** the player loads a game that was saved with a balance of Tl 640,000
- **THEN** the balance is Tl 640,000
