# lift-speed-control Specification

## Purpose

Defines how the player sets a detachable chairlift's line speed from its details panel, and how the speed changes the lift's capacity, running cost and wear.

## Requirements

### Requirement: Speed control on detachable lifts

A detachable chairlift's or gondola's panel SHALL show its line speed with − and + buttons that change it in steps of 0.5 m/s between 1.0 m/s and the type's maximum. A button MUST be disabled at its limit. Other lift types MUST show their speed without controls.

#### Scenario: Slow down a Quad
- **WHEN** the player taps − on a Quad running at 5.0 m/s
- **THEN** its line speed is set to 4.5 m/s and the lift slows down smoothly

#### Scenario: At the maximum
- **WHEN** a Quad runs at its maximum of 5.0 m/s
- **THEN** the + button is disabled

#### Scenario: Gondola maximum
- **WHEN** the player taps + on a Gondola 8 running at 5.5 m/s
- **THEN** its line speed is set to 6.0 m/s and the + button is disabled

#### Scenario: T-bar
- **WHEN** the player opens a T-bar's panel
- **THEN** its speed is shown without − and + buttons

### Requirement: Speed sets capacity

The capacity per hour shown in the panel SHALL follow the set line speed, as the detachable lift catalogue calculates it.

#### Scenario: Faster is more riders
- **WHEN** the player raises a Six from 4.0 to 5.0 m/s
- **THEN** the shown capacity per hour rises

### Requirement: Speed sets running cost

A running detachable lift's running cost per hour SHALL be its type's running cost × (0.6 + 0.4 × set speed ÷ maximum speed). At the maximum speed it MUST equal the type's running cost.

#### Scenario: Half speed
- **WHEN** a Quad with a maximum of 5.0 m/s and a running cost of Tl 100 per hour is set to 2.5 m/s
- **THEN** it costs Tl 80 per hour

### Requirement: Speed sets wear

A running detachable lift's wear per hour SHALL be its type's wear rate × (0.85 + 0.15 × set speed ÷ maximum speed). At the maximum speed it MUST equal the type's wear rate.

#### Scenario: Slower wears less
- **WHEN** a Quad runs one game hour at 2.5 m/s
- **THEN** it loses 92.5 % of the condition it would lose at 5.0 m/s

### Requirement: Speed is saved

The set line speed of every detachable lift SHALL be saved with the game and restored on load. A save from before this change MUST load every detachable lift at its type's maximum speed.

#### Scenario: Round trip
- **WHEN** an Eight set to 3.5 m/s is saved and loaded
- **THEN** it runs at 3.5 m/s

### Requirement: Gondola speed follows the detachable rules

A gondola's set line speed SHALL change its capacity as the gondola catalogue calculates it, its running cost per hour as type's running cost × (0.6 + 0.4 × set speed ÷ maximum speed), and its wear per hour as type's wear rate × (0.85 + 0.15 × set speed ÷ maximum speed), and MUST be saved with the game and restored on load. A new gondola MUST start at its maximum speed.

#### Scenario: Half speed gondola
- **WHEN** a Gondola 10 with a running cost of Tl 300 per hour is set to 3.0 m/s
- **THEN** it costs Tl 240 per hour and its capacity is 1,500 people per hour

#### Scenario: Gondola speed saved
- **WHEN** a Gondola 8 set to 4.5 m/s is saved and loaded
- **THEN** it runs at 4.5 m/s
