## MODIFIED Requirements

### Requirement: Panel layout and input

The panel SHALL be anchored to the left edge inside the safe area, between the top HUD row and the bottom bar, and MUST scroll when its content does not fit. Its rows MUST use the details panel's compact rows and type from the design system. Every button and other control MUST have a hit target of at least 44×44 reference pixels; read-only rows need none. No information MUST be reachable by hover only. The panel MUST close with its Close button, by tapping outside it, or with Escape. The Milestones panel and the Resort value panel MUST NOT be open at the same time: opening one closes the other.

#### Scenario: Small window
- **WHEN** the panel is open in a 1280×720 window at the largest UI scale
- **THEN** all its content can be reached by scrolling, and no HUD element overlaps it

#### Scenario: Close
- **WHEN** the player taps Close, taps outside the panel, or presses Escape
- **THEN** the panel closes

#### Scenario: One panel
- **GIVEN** the Resort value panel is open
- **WHEN** the player taps the Goals pill
- **THEN** the Resort value panel closes and the Milestones panel opens

#### Scenario: Claim button keeps its hit target
- **WHEN** the panel shows an unclaimed completed milestone and an active milestone, at any UI scale
- **THEN** the Claim button is at least 44×44 reference pixels and the active milestone's progress text is a read-only compact row
