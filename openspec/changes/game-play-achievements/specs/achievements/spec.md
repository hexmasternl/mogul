## ADDED Requirements

### Requirement: Achievement definitions

The game SHALL define its achievements in one ordered catalogue. Each achievement MUST have a stable id, a name, a description, an icon, a condition, a whole-number target of at least 1 and a hidden flag. An achievement with a target above 1 is counted and MUST expose its progress. The catalogue MUST contain at least 20 achievements, at least two of them hidden.

#### Scenario: Catalogue size
- **WHEN** the catalogue is read
- **THEN** it holds at least 20 achievements and at least two of them are hidden

#### Scenario: Counted achievement
- **WHEN** the achievement `season-10000` is read
- **THEN** its target is 10,000 and it is counted

### Requirement: Catalogue is checked

A test SHALL check that every achievement id is unique and kebab-case, every condition uses a known metric, every target is at least 1 and every icon exists.

#### Scenario: Duplicate id
- **WHEN** two catalogue rows share the id `first-lift`
- **THEN** the catalogue test fails

### Requirement: Evaluation timing

Achievements SHALL be evaluated in a running, eligible game every night after the milestones, straight after a lift, slope or building is built, and once at each season end for season-end conditions. They MUST NOT be evaluated while a save is restored; once it is restored they MUST be evaluated once. The catalogue MUST be walked in its fixed order, so the same state always gives the same result.

#### Scenario: Unlock on build
- **GIVEN** an eligible game and a profile without `first-detachable`
- **WHEN** the player builds a detachable chairlift while the game is paused
- **THEN** `first-detachable` is unlocked at once

#### Scenario: Season-end condition
- **GIVEN** an eligible game in which 3 lifts ran all season and none broke down
- **WHEN** the season ends
- **THEN** `no-breakdowns` is unlocked

#### Scenario: A breakdown spoils the season
- **GIVEN** an eligible game in which one lift broke down this season
- **WHEN** the season ends
- **THEN** `no-breakdowns` is not unlocked

### Requirement: Unlocks are permanent

An achievement SHALL unlock at most once per player profile and MUST stay unlocked whatever happens later in any game, including when the measured value falls, a save is deleted or a new game is started.

#### Scenario: Demolished lift
- **GIVEN** `first-lift` was unlocked
- **WHEN** the player demolishes the only lift
- **THEN** `first-lift` stays unlocked

#### Scenario: New game
- **GIVEN** `first-lift` was unlocked in an earlier game
- **WHEN** the player starts a new game
- **THEN** `first-lift` is still unlocked and is not announced again when a lift is built

### Requirement: Best progress is kept

For a counted achievement, the profile SHALL keep the highest progress value reached in any eligible game, capped at the target. A lower value in a later game MUST NOT reduce it.

#### Scenario: Progress across games
- **GIVEN** the profile's best progress for `season-10000` is 4,120
- **WHEN** a new game reaches 3,000 season visitors
- **THEN** the best progress stays 4,120

#### Scenario: Progress rises
- **GIVEN** the profile's best progress for `season-10000` is 4,120
- **WHEN** an eligible game reaches 5,000 season visitors
- **THEN** the best progress becomes 5,000

### Requirement: Achievements are stored per player profile

Unlocks (with their UTC date) and best progress SHALL be stored in `achievements.json` in the player data folder, separate from save files. Writing MUST go through a temporary file that replaces the real file, so a crash never leaves a half-written file. Unknown ids in the file MUST be kept when it is rewritten, and ids missing from the file MUST start locked.

#### Scenario: Survives a restart
- **GIVEN** `first-lift` was unlocked
- **WHEN** the player quits and starts the game again
- **THEN** the Achievements panel shows `first-lift` unlocked with the same date

#### Scenario: Unknown id kept
- **GIVEN** the file holds an unlock for an id that is not in the catalogue
- **WHEN** another achievement is unlocked and the file is written
- **THEN** the unknown id's unlock is still in the file

### Requirement: Damaged profile file

A missing, unreadable or malformed `achievements.json` SHALL be read as an empty profile without stopping the game. A malformed file MUST be copied to `achievements.json.bad` before it is overwritten.

#### Scenario: Malformed file
- **GIVEN** `achievements.json` holds invalid JSON
- **WHEN** the game starts and later unlocks `first-lift`
- **THEN** the game runs, the old content is in `achievements.json.bad` and the new file holds `first-lift`

### Requirement: Eligibility

Each game SHALL carry an achievements-enabled flag, on by default. Starting a game in sandbox mode MUST turn it off. The first time a developer debug cheat changes the game (such as the debug money buttons) MUST turn it off. Once off it MUST stay off for that game. An ineligible game MUST NOT unlock achievements or raise best progress. The flag MUST be saved, and a save without the flag MUST load as eligible.

#### Scenario: Sandbox game
- **GIVEN** a game started in sandbox mode
- **WHEN** the player builds the first lift
- **THEN** `first-lift` is not unlocked

#### Scenario: Debug money
- **GIVEN** an eligible game in a development build
- **WHEN** the player taps `+Tl 500,000` in the HUD debug panel
- **THEN** the game is ineligible from then on, also after saving and loading

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** the game is eligible

### Requirement: Unlock notification

An unlock SHALL raise an Info notification titled "Achievement unlocked: <name>" with the achievement's description as its message and no action. When more than 3 achievements unlock in one evaluation, one notification "<N> achievements unlocked" listing their names MUST be raised instead.

#### Scenario: One unlock
- **WHEN** `first-lift` unlocks
- **THEN** the notification pill takes over with "Achievement unlocked: Grand opening"

#### Scenario: Many unlocks
- **WHEN** an evaluation after loading an older save unlocks 5 achievements
- **THEN** one notification "5 achievements unlocked" lists the 5 names

### Requirement: Platform interface

Every unlock and every progress change SHALL be passed to an achievement platform interface with an unlock call (id) and a progress call (id, value, target). The default platform MUST do nothing beyond the local profile. At startup every unlocked id and every counted achievement's best progress MUST be passed to the platform again. A failing platform call MUST NOT stop the game or prevent the local unlock.

#### Scenario: Unlock reaches the platform
- **GIVEN** a test platform that records calls
- **WHEN** `first-gondola` unlocks
- **THEN** the platform receives `Unlock("first-gondola")`

#### Scenario: Catch-up at startup
- **GIVEN** a profile with 3 unlocked achievements
- **WHEN** the game starts with a test platform
- **THEN** the platform receives an unlock call for each of the 3 ids

#### Scenario: Platform failure
- **GIVEN** a platform whose unlock call throws
- **WHEN** `first-lift` unlocks
- **THEN** the unlock is stored locally, the notification is raised and the game keeps running
