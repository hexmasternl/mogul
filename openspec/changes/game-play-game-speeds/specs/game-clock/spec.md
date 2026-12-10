## REMOVED Requirements

### Requirement: Default daytime rate
**Reason**: Reworded for the 15x clock and the five speeds (issue #105); its scenarios were named after the old rates and speeds.
**Migration**: See "Daytime clock rate".

## ADDED Requirements

### Requirement: Daytime clock rate

During the game day, the clock SHALL advance 15 game seconds per simulation second (one game hour per four real minutes at Play). The rate MUST be a single tunable value, and a simulation speed factor MUST scale it. The clock MUST advance by exactly the rate times the simulation time, carrying any fraction of a game second from step to step, so rounding never makes it run faster or slower.

#### Scenario: One hour in four minutes
- **WHEN** the clock reads 08:00 and 240 real seconds pass at Play
- **THEN** the clock reads 09:00

#### Scenario: Speed factor 4
- **WHEN** the simulation speed factor is 4 and 60 real seconds pass from 10:00
- **THEN** the clock reads 11:00

#### Scenario: No rounding drift
- **WHEN** 10 000 fixed steps of 0.1 simulation seconds run by day from 08:00
- **THEN** the clock has advanced exactly 15 000 game seconds and reads 12:10:00

## MODIFIED Requirements

### Requirement: New game start moment

A new game SHALL start on Sunday 1 November 2026 at 08:00 game time, paused. The clock MUST stay at that moment until the player picks a running speed (`time-controls`).

#### Scenario: First moment of a new game
- **WHEN** the player starts a new game
- **THEN** the game clock reads Sunday 1 November 2026, 08:00

#### Scenario: Clock waits for the first Play
- **WHEN** the player starts a new game, builds for 2 real minutes without picking a speed, and then selects Play
- **THEN** the game clock reads 08:00 when Play is selected and 08:01 four real seconds later

### Requirement: Clock is saved and restored

A save SHALL contain the game clock: the game time, any fraction of a game second carried between steps, and any partial step. Loading a save MUST resume at exactly the saved date and time. Saves written before the clock existed (save format version 1) MUST load with the clock at 1 November 2026, 08:00, and saves without a carried fraction MUST load with none.

#### Scenario: Continue where left off
- **WHEN** the player saves at Wednesday 9 December 2026, 14:37 and later continues that save
- **THEN** the game clock reads Wednesday 9 December 2026, 14:37 and advances from there

#### Scenario: Old save
- **WHEN** a save in format version 1 is loaded
- **THEN** it loads without error and the game clock reads Sunday 1 November 2026, 08:00

#### Scenario: Save mid-second
- **WHEN** the player saves after an odd number of fixed steps by day and continues that save, then runs one more fixed step
- **THEN** the clock reads the same time as a game that ran the same steps without saving
