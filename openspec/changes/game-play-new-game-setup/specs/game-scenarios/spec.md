# Spec Delta

## Purpose

Scenarios: finite challenges with a start state, goals and a deadline that the player wins or loses, from the scenario catalogue through goal tracking to the win/lose screen.

## ADDED Requirements

### Requirement: Scenario catalogue

The game SHALL have a data catalogue of scenarios. Each scenario MUST have a unique id, a name, a description, a map id, a difficulty (five values), a start state, one or more goals and a deadline date. A start state is either the map's empty start or a committed start save. A scenario MUST be addable as one catalogue entry (plus its start save) without code changes.

#### Scenario: Catalogue check
- **WHEN** the catalogue holds two scenarios with the same id, a map id that is not in the map catalogue, a missing start save or a scenario without goals
- **THEN** the automated catalogue check fails and names the scenario and the problem

### Requirement: Goal metrics

A scenario goal SHALL have a metric, a target and a comparison (at least or at most). Goals MUST support every milestone metric plus **balance** (Taler) and **reputation** (0 to 100), measured the same way as milestones and the resort statistics.

#### Scenario: Balance goal
- **GIVEN** a goal "balance at least Tl 0"
- **WHEN** a goal evaluation runs with a balance of −Tl 40,000
- **THEN** the goal is not met and its progress reads "−Tl 40,000 / Tl 0"

### Requirement: Goal evaluation

Scenario goals SHALL be evaluated at the same moments as milestones. The scenario is **won** at the first evaluation where every goal is met at the same time, on or before the deadline. Goals are not latched: a goal that was met and falls back counts as not met.

#### Scenario: Won
- **GIVEN** the scenario goals "reputation at least 50" and "balance at least Tl 0", with reputation 51
- **WHEN** a nightly evaluation runs with a balance of Tl 12,000
- **THEN** the scenario is won

#### Scenario: Not all at once
- **GIVEN** reputation 51 on Monday and a positive balance only on Tuesday, when reputation has dropped to 48
- **WHEN** the nightly evaluations of Monday and Tuesday run
- **THEN** the scenario is not won on either night

### Requirement: Losing a scenario

A scenario SHALL be **lost** when its deadline passes without a win, or when the resort goes into administration. The outcome MUST be decided once and not change afterwards.

#### Scenario: Deadline passes
- **GIVEN** a deadline of 30 April 2029 and goals not met
- **WHEN** the game clock passes the end of 30 April 2029
- **THEN** the scenario is lost

#### Scenario: Administration
- **WHEN** the resort is put into administration during a scenario
- **THEN** the scenario is lost at once

### Requirement: Win and lose screen

When a scenario is won or lost, the game SHALL pause and show a modal outcome panel: the outcome ("Scenario won" or "Scenario lost") and its reason, every goal with its final value and met or not, and the date. A win offers **Keep playing**, **Try again** and **Main menu**; a loss offers **Try again** and **Main menu**. Every button is at least 44 × 44 px.

#### Scenario: Keep playing after a win
- **WHEN** the player chooses Keep playing on the win screen
- **THEN** the panel closes, the game continues paused with no deadline, and the Goals panel shows the scenario as won

#### Scenario: Try again
- **WHEN** the player chooses Try again on the lose screen
- **THEN** a new game of the same scenario starts with its start state and the same resort name suffixed so the slug is unique

### Requirement: Lost saves reopen on the outcome

A save of a lost scenario SHALL load showing the lose screen; it MUST NOT be playable further. A save of a won scenario loads as normal free play.

#### Scenario: Continue a lost scenario
- **WHEN** the newest save is a lost scenario and the player chooses Continue
- **THEN** the game loads paused with the lose screen open

### Requirement: Goals shown in the Goals panel

In a scenario, the Goals panel SHALL show a scenario section above the milestones: the scenario name, the deadline with the days left, and each goal with its progress as a bar and as text. Milestones keep working in scenarios.

#### Scenario: Progress visible
- **WHEN** the player opens the Goals panel in "Five thousand skiers" with yesterday's visitors at 1,240
- **THEN** the scenario section shows "1,240 / 5,000" daily visitors and the days left until the deadline

### Requirement: Shipped scenarios

The game SHALL ship at least these scenarios, each of which can be won and lost:
- **Rescue a failing resort:** base map, Normal; a prebuilt resort with a negative balance and low reputation; goals reputation at least 50 and balance at least Tl 0; deadline the end of the second season.
- **Five thousand skiers:** base map, Normal; empty start; goal 5,000 daily visitors; deadline the end of the third season.

#### Scenario: Rescue start state
- **WHEN** the player starts "Rescue a failing resort"
- **THEN** the resort has built lifts and buildings, a negative balance and a reputation below 50, and the Goals panel shows both goals and the deadline

#### Scenario: Can be won
- **WHEN** an automated play-through of each shipped scenario follows its scripted strategy
- **THEN** the scenario is won before its deadline

### Requirement: Scenario state is saved

The scenario id, the deadline, the goals' last evaluated values and the outcome SHALL be saved and restored, so a loaded scenario evaluates and ends exactly as the original would.

#### Scenario: Round trip
- **WHEN** a scenario game is saved and continued and both advance by one game week
- **THEN** both reach the same goal values and the same outcome
