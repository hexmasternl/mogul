## MODIFIED Requirements

### Requirement: New game start moment

A new game SHALL start on Sunday 1 November 2026 at 08:00 game time, paused. The clock MUST stay at that moment until the player picks a running speed (`time-controls`).

#### Scenario: First moment of a new game
- **WHEN** the player starts a new game
- **THEN** the game clock reads Sunday 1 November 2026, 08:00

#### Scenario: Clock waits for the first Play
- **WHEN** the player starts a new game, builds for 2 real minutes without picking a speed, and then selects Play
- **THEN** the game clock reads 08:00 when Play is selected and 08:01 one real second later
