# game-clock Specification

## Purpose

The game's calendar date and time of day: where a game starts, how fast time passes, how the night is skipped, the calendar rules, and how the clock is saved and restored.

## Requirements

### Requirement: New game start moment

A new game SHALL start on Sunday 1 November 2026 at 08:00 game time, paused. The clock MUST stay at that moment until the player picks a running speed (`time-controls`).

#### Scenario: First moment of a new game
- **WHEN** the player starts a new game
- **THEN** the game clock reads Sunday 1 November 2026, 08:00

#### Scenario: Clock waits for the first Play
- **WHEN** the player starts a new game, builds for 2 real minutes without picking a speed, and then selects Play
- **THEN** the game clock reads 08:00 when Play is selected and 08:01 four real seconds later

### Requirement: Clock advances with the simulation

The game clock SHALL advance only as the simulation advances, in whole fixed simulation steps. It MUST stand still while the simulation is paused, and the same number of steps MUST always give the same clock time, whatever the frame rate.

#### Scenario: Paused
- **WHEN** the simulation speed is set to zero for 30 real seconds
- **THEN** the game clock shows the same time before and after

#### Scenario: Frame rate independent
- **WHEN** the same 600 simulation steps are run once at 30 frames per second and once at 144 frames per second
- **THEN** both runs end at the same game time, to the second

### Requirement: Game day runs from 08:00 to 21:00

The game day SHALL run from 08:00 to 21:00. When the clock reaches 21:00, the night up to 08:00 the next morning MUST be fast-forwarded in about 10 real seconds at normal speed. The clock MUST land exactly on 08:00, and the date MUST advance by one day.

#### Scenario: Night is skipped
- **WHEN** the clock reaches 21:00 on Sunday 1 November 2026
- **THEN** within 10 ± 1 real seconds the clock reads Monday 2 November 2026, 08:00, and from then on the daytime rate applies again

#### Scenario: Exact morning
- **WHEN** a fixed step would carry the night fast-forward past 08:00
- **THEN** the clock stops at 08:00:00 and the rest of the step runs at the daytime rate

### Requirement: Calendar rules

The date SHALL follow the Gregorian calendar, including month ends, year ends and leap years. Weekdays MUST follow the real calendar. Summer time MUST start on the last Sunday of March at 02:00, when the clock goes forward one hour, and end on the last Sunday of October at 03:00, when it goes back one hour.

#### Scenario: Year end
- **WHEN** the clock passes 21:00 on Thursday 31 December 2026
- **THEN** the next game day is Friday 1 January 2027

#### Scenario: Leap day
- **WHEN** the clock passes 21:00 on 28 February 2028
- **THEN** the next game day is Tuesday 29 February 2028

#### Scenario: Summer time
- **WHEN** the night of Saturday 27 to Sunday 28 March 2027 is fast-forwarded
- **THEN** the clock reads 08:00 summer time on Sunday 28 March 2027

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
