# Spec Delta

## ADDED Requirements

### Requirement: Close lift button

The lift panel SHALL have a **Close lift** button on a lift that is not closed by the player and an **Open lift** button on one that is (`lift-closures`), at least 44×44 reference pixels and reachable by click or tap without hover or right-click. No confirmation MUST be asked. While the lift is under works, Close lift MUST be disabled with the reason "Not available during works".

#### Scenario: Close and reopen
- **WHEN** the player taps Close lift in a running T-bar's panel
- **THEN** the button reads Open lift without reopening the panel, and tapping it opens the lift again

#### Scenario: Under works
- **WHEN** the panel of a lift under upgrade works is open
- **THEN** Close lift is disabled and shows "Not available during works"

### Requirement: Player closure status

The lift panel SHALL show the status "Closing" while a lift closed by the player winds down and "Closed" once it has stopped; Wait now MUST then read Closed. Works statuses and the statuses of *Lift details* other than Running MUST take precedence; the player closure MUST take precedence over the *Lift hours status*. The panel MUST update while open.

#### Scenario: Winding down
- **GIVEN** the open panel of a running chairlift with 12 riders
- **WHEN** the player taps Close lift
- **THEN** the status reads "Closing" until the last rider is off, then "Closed", without reopening the panel

#### Scenario: At night
- **WHEN** the panel of a lift the player closed is opened at 21:00
- **THEN** the status reads "Closed", not "Closed – opens 08:30"

#### Scenario: Broken down and closed
- **WHEN** the panel of a broken-down lift that the player closed is open
- **THEN** the status reads "Broken down"
