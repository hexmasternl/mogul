# feature-availability Specification

## Purpose

Keeps, per game, which buildable features (lift types, accommodation, food and drink venues, services and slopes) are available or still locked, so that systems such as the resort valuation only consider what the player could build.

## Requirements

### Requirement: Feature catalogue

The game SHALL define a catalogue of buildable features. It MUST contain at least: Button lift, T-bar lift, fixed-grip chairlift, detachable chairlift, regular apartment, luxurious apartment, regular hotel, luxurious hotel, restaurant, bar, dancing, ski school, maintenance garage, rescue station, medical centre, parking lot and slopes. Each feature MUST have a stable id and a player-readable name.

#### Scenario: Catalogue content
- **WHEN** the feature catalogue is loaded
- **THEN** it contains every feature listed above, each with a unique id and a name

### Requirement: Feature state

Every feature SHALL be either available or locked in a game. Every catalogue feature MUST have exactly one state at any time.

#### Scenario: Query a feature
- **WHEN** any system asks whether a catalogue feature is available
- **THEN** it gets a definite answer, available or locked

### Requirement: Starting availability

A new or loaded game SHALL start with the features of the starting set available and every other feature locked. Until a way to unlock features in play exists, the starting set MUST contain every feature that the player can build.

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** every feature the build menu lets the player build is available

#### Scenario: Restricted starting set
- **GIVEN** a starting set that contains only the Button lift, the T-bar lift, regular apartments and slopes
- **WHEN** a game starts with that set
- **THEN** those four features are available and every other feature is locked

### Requirement: Making a feature available

The game SHALL let a locked feature become available during play. Making an available feature available again MUST change nothing. A feature, once available, MUST NOT become locked again within the game.

#### Scenario: Unlock
- **GIVEN** the detachable chairlift is locked
- **WHEN** it is made available
- **THEN** it reports available from then on

#### Scenario: Repeat unlock
- **GIVEN** the T-bar lift is available
- **WHEN** it is made available again
- **THEN** nothing changes and no change is signalled

### Requirement: Availability change signal

The game SHALL signal every change of a feature's state, naming the feature, so that other systems can react.

#### Scenario: Signal on unlock
- **WHEN** a locked feature becomes available
- **THEN** a change signal naming that feature is raised once

### Requirement: Deterministic availability

The available features SHALL depend only on the starting set and the features made available since, never on game speed or frame timing.

#### Scenario: Same history, same state
- **WHEN** two games start with the same starting set and make the same features available
- **THEN** both report the same state for every feature
