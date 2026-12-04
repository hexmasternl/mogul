# resort-value-panel Specification

## Purpose

Defines how the player sees the resort value and reputation: a Resort value entry in the Resort menu and a panel with the score, stars, reputation trend, every factor and the top reasons, usable by mouse, touch and keyboard.

## Requirements

### Requirement: Resort value menu entry

The Resort menu SHALL contain a **Resort value** entry, with an icon and its label, below Settings. It MUST be at least 44 reference pixels tall. Choosing it closes the menu and opens the Resort value panel.

#### Scenario: Open the panel
- **WHEN** the player taps or clicks Resort value in the Resort menu
- **THEN** the menu closes and the Resort value panel opens

### Requirement: Panel content

The panel SHALL show:
- the resort value as a number, its label and its stars;
- the reputation, its label and its 7-night trend;
- every factor with its score as a bar and number, or "Not available yet";
- the top reasons.

#### Scenario: New resort
- **GIVEN** a new game with one tow lift and no other facilities
- **WHEN** the panel opens
- **THEN** it shows reputation "Unknown", a Lift service score, factors whose systems don't exist as "Not available yet", and at least one reason

### Requirement: Factor explanations without hover

Each factor row SHALL expand on tap or click to explain what drives its score and what would raise it. No information in the panel MUST be reachable by hover only.

#### Scenario: Expand a factor
- **WHEN** the player taps the Lift service row
- **THEN** the row expands with its explanation, and tapping it again collapses it

### Requirement: Panel layout and input

The panel SHALL be anchored to a screen edge inside the safe area. It MUST scroll when its content does not fit. Every row and button MUST have a hit target of at least 44×44 reference pixels. The panel MUST close with its Close button, by tapping outside it, or with Escape.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Close
- **WHEN** the player taps the Close button, taps outside the panel, or presses Escape
- **THEN** the panel closes

### Requirement: Live values

While the panel is open, it SHALL update when the resort value or the reputation changes.

#### Scenario: Night passes
- **WHEN** a night passes while the panel is open
- **THEN** the shown reputation and trend update without reopening the panel
