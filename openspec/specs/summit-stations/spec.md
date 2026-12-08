# summit-stations Specification

## Purpose

Defines which lift stations count as summit stations, how that is shown and how other systems can ask for it, and the Summit view mark a Panorama restaurant gets when it stands near one.

## Requirements

### Requirement: Summit station

A built lift of any type SHALL be a summit lift, and its top station a summit station, when the ground at its top station's exit is at 2,600 m or higher.

#### Scenario: Cable car to the summit
- **WHEN** a cable car is built with its top station exit at 2,780 m
- **THEN** its top station is a summit station

#### Scenario: Below the summit band
- **WHEN** a detachable chairlift is built with its top station exit at 2,450 m
- **THEN** it is not a summit lift

### Requirement: Summit query

The simulation SHALL let other systems ask whether any built lift reaches the summit and which lifts do, and MUST raise an event the first time in a game that a summit lift is built.

#### Scenario: First summit lift
- **WHEN** the player builds the first lift whose top station is a summit station
- **THEN** the query reports that a lift reaches the summit and the first-summit-lift event is raised once

#### Scenario: Second summit lift
- **WHEN** a second summit lift is built in the same game
- **THEN** the query lists both lifts and no new first-summit-lift event is raised

### Requirement: Summit station is shown

The details panel of a summit lift SHALL show "Summit station" among its facts, by text and icon, reachable by click or tap.

#### Scenario: Panel of a summit lift
- **WHEN** the player taps the top station of a summit lift
- **THEN** its panel shows "Summit station"

### Requirement: Summit view for a Panorama restaurant

A built Panorama restaurant SHALL carry the Summit view mark while its footprint lies within 200 m, seen from above, of a summit station's exit. The mark MUST be updated when a summit lift or the restaurant is built or removed, shown in the restaurant's details panel as "Summit view", and available to other systems.

#### Scenario: Restaurant next to the summit station
- **WHEN** a Panorama restaurant is built 120 m from the exit of a cable car's summit station
- **THEN** its panel shows "Summit view"

#### Scenario: Built before the lift
- **WHEN** a Panorama restaurant stands 150 m from where a cable car's summit station is built later
- **THEN** the restaurant gets the Summit view mark when the cable car is built

#### Scenario: Other restaurants
- **WHEN** an Alpine hut is built 50 m from a summit station's exit
- **THEN** it does not get the Summit view mark

### Requirement: Summit facts are saved

Summit lifts and Summit view marks SHALL follow from the saved world after loading, and the first-summit-lift event MUST NOT be raised again for a game that already had a summit lift.

#### Scenario: Load a game with a summit lift
- **WHEN** a game with a summit cable car is saved and loaded
- **THEN** the cable car is a summit lift, nearby Panorama restaurants keep their mark, and no first-summit-lift event is raised
