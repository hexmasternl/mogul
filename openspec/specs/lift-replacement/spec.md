# lift-replacement Specification

## Purpose

TBD - created by archiving change game-play-lift-upgrades. Update Purpose after archive.

## Requirements

### Requirement: Replace button

The lift details panel SHALL have a **Replace** button of at least 44×44 px. It MUST be disabled with a reason while the lift is under works. It MAY be used on a broken-down or closed-for-safety lift.

#### Scenario: Replace a worn lift
- **WHEN** the panel of a lift that is closed for safety is open
- **THEN** the Replace button can be chosen

#### Scenario: Under works
- **WHEN** the panel of a lift under upgrade works is open
- **THEN** Replace is disabled and reads "Works in progress"

### Requirement: Eligible target types

Replace SHALL open a type choice with every lift type that the lift build tools can build, that is not the lift's own type, and that is a step up: a larger variant of the same family (Button lift → T-bar, Gondola 8 → Gondola 10, Cable car 80 → 100 → 150), or a family of a higher tier (tow lifts < fixed-grip chairlifts < detachable chairlifts < gondolas < cable cars). Locked types MUST be shown locked as `research-locks` describes and cannot be chosen. Each card MUST show the type's name, capacity at full speed, the replacement price and the work time. The choice MUST have a Cancel button.

#### Scenario: Choices for a Button lift
- **GIVEN** every lift type is unlocked
- **WHEN** the player chooses Replace on a Button lift
- **THEN** the choice offers the T-bar, Gondola 8, Gondola 10 and the three cable cars, and not the Button lift

#### Scenario: Choices for a Gondola 10
- **WHEN** the player chooses Replace on a Gondola 10
- **THEN** the choice offers only the cable cars

#### Scenario: Locked target
- **GIVEN** the gondola node is not invented
- **WHEN** the player chooses Replace on a T-bar
- **THEN** the gondola cards show a lock and Open Research and can't be chosen

### Requirement: Preview on the existing line

Choosing a type SHALL show a preview of the new lift with its base and top stations at the current stations' positions and facing, and its supports placed automatically by the new type's rules: poles about every 30 m for tow lifts, and the fewest towers that keep every span and ground clearance valid for gondolas and cable cars. The preview MUST run the new type's line, terrain, track and obstacle checks, ignoring the lift being replaced and its cleared corridor. A failing check MUST be shown with its reason in words and the problem marked, and Confirm MUST be disabled. The preview MUST show the price and the work time, with **Confirm**, **Back** (to the type choice) and **Cancel**. The preview MUST NOT be part of the world.

#### Scenario: Valid replacement
- **WHEN** the player chooses T-bar to replace a 400 m Button lift on even ground
- **THEN** a T-bar preview with poles is shown on the same stations, with its price, its work time and Confirm enabled

#### Scenario: Line too short
- **WHEN** the player chooses T-bar to replace a 200 m Button lift
- **THEN** the preview reads that the line is too short for a T-bar and Confirm is disabled

#### Scenario: Larger station in the way
- **WHEN** the new type's base station would overlap a hotel next to the old station
- **THEN** the preview reads "A building is in the way.", marks the hotel and Confirm is disabled

### Requirement: Replacement price

The replacement price SHALL be the new type's line price for the previewed line (stations and length, no tree clearing) minus a salvage credit of 20 % of the old lift's line price, and never below zero. Confirm MUST be disabled with "Not enough money" when the balance is below the price. Confirm MUST charge the price at once as a lift build expense.

#### Scenario: Salvage credit
- **WHEN** a T-bar with a line price of Tl 600,000 is replaced by a Gondola 8 with a line price of Tl 4,000,000
- **THEN** the replacement costs Tl 3,880,000

### Requirement: What a replaced lift keeps

On Confirm, the lift SHALL start replacement works as `lift-works` describes. When they finish, the lift MUST be of the new type on the previewed line, with the same lift id, name, opening hours, queue-closing time and queue statistics, and its slope connections MUST be updated from the new station entrance and exit. Its fitted upgrades MUST be removed, its condition MUST be 100 % and its last maintenance MUST be the finish time. The old supports and carriers MUST be removed and the new ones shown.

#### Scenario: Connections kept
- **GIVEN** a Button lift named "Dorfbahn" whose base lies in a slope's end zone and whose top lies in a slope's start zone
- **WHEN** it is replaced by a T-bar and the works finish
- **THEN** the lift is a T-bar named "Dorfbahn" with the same id, connected to both slopes

#### Scenario: Upgrades dropped
- **WHEN** a T-bar with Extra carriers is replaced by a gondola and the works finish
- **THEN** the gondola has no upgrades fitted and its condition is 100 %

### Requirement: Replacement is saved

A replacement under works SHALL be saved with its target type and its previewed line, and on load the works MUST continue and finish with the same result.

#### Scenario: Save during replacement
- **WHEN** a game is saved while a Button lift is being replaced by a T-bar and loaded again
- **THEN** the lift is still being replaced with the same days left, and becomes the same T-bar when the works finish
