# hud-debug-panel Specification

## Purpose

TBD - created by archiving change game-ui-debug-money-nudge. Update Purpose after archive.

## Requirements

### Requirement: Debug money buttons

In the editor and in development builds, the HUD debug panel SHALL have two money buttons that change the balance by Tl 500,000 per click or tap: one adds Tl 500,000 and one subtracts it. They MUST be labelled `+Tl 500,000` and `−Tl 500,000`, in the HUD number format with U+2212 as the minus sign.

#### Scenario: Labels
- **WHEN** the player opens the HUD debug panel
- **THEN** it shows a `+Tl 500,000` button and a `−Tl 500,000` button

#### Scenario: Subtract by click
- **GIVEN** a new game with a balance of Tl 2,000,000
- **WHEN** the player clicks `−Tl 500,000`
- **THEN** the money pill reads Tl 1,500,000

#### Scenario: Add by tap
- **GIVEN** a balance of Tl 1,500,000
- **WHEN** the player taps `+Tl 500,000`
- **THEN** the money pill reads Tl 2,000,000

### Requirement: Debug money changes act like bookings

A debug money change SHALL go through the same booking path as other balance changes: an increase MUST trigger the money pill's income flash and a decrease MUST NOT. The minus button MAY take the balance below zero.

#### Scenario: Flash on increase only
- **WHEN** the player clicks `−Tl 500,000` and then taps `+Tl 500,000`
- **THEN** the money pill flashes once, after the increase

#### Scenario: Into overdraft
- **GIVEN** a balance of Tl 200,000
- **WHEN** the player clicks `−Tl 500,000`
- **THEN** the balance is −Tl 300,000 and the money pill shows it as a negative balance

### Requirement: Debug money buttons fit at every scale

Each money button MUST be at least 44×44 px, and its full label MUST fit inside it and inside the panel at every supported resolution and UI scale.

#### Scenario: Fits at mobile scale
- **WHEN** the debug panel is opened at 1920×1080 and at a mobile-scale resolution
- **THEN** both money buttons are at least 44×44 px, show their full labels, and lie inside the panel

### Requirement: No debug panel in release builds

Release builds MUST NOT contain the HUD debug panel or its money buttons.

#### Scenario: Not in release builds
- **WHEN** a release build is made
- **THEN** it contains no HUD debug panel and no money buttons
