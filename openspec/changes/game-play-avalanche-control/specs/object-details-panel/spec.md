# Spec Delta

## ADDED Requirements

### Requirement: Lift closure in the lift panel

Besides the statuses of Lift details, the lift panel SHALL show a closed lift's status with its reason: "Closed: avalanche", "Closed: avalanche control", "Closed: avalanche danger" or "Closed". It MUST have an Open or Close button of at least 44×44 reference pixels, disabled with its reason while a closure the player can't clear is present.

#### Scenario: Close from the panel
- **WHEN** the player taps Close in a running T-bar's panel
- **THEN** the status shows "Closed" once the last rider is up, and the button reads Open

#### Scenario: Closed by an avalanche
- **WHEN** the panel of a lift hit by an avalanche is open
- **THEN** the status shows "Closed: avalanche" and Open is disabled with "Avalanche control needed"

### Requirement: Avalanche facts in the lift panel

For an exposed lift, the lift panel SHALL show "Avalanche terrain" with the lift's area and effective danger as number and word, and the avalanche control controls of `avalanche-control`. A lift that is not exposed MUST show no avalanche line.

#### Scenario: Exposed chairlift
- **WHEN** the player opens the panel of an exposed chairlift in Summit at level 3
- **THEN** it shows "Avalanche terrain · Summit · 3 Considerable" and an Avalanche control button

#### Scenario: Valley lift
- **WHEN** the player opens the panel of a lift that is not exposed
- **THEN** there is no avalanche line and no Avalanche control button
