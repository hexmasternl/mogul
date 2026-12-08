## ADDED Requirements

### Requirement: Gondola details

A gondola's lift panel SHALL show, in addition to the lift details, its type, whether it has a mid-station, that it carries riders up and down, and a cabin colour choice of the six cabin colours as swatches of at least 44×44 px, each with a text name and the current one marked by more than colour alone. Choosing a swatch MUST change the lift's cabin colour at once.

#### Scenario: Recolour from the panel
- **WHEN** the player opens a gondola's panel and taps the third colour swatch
- **THEN** every cabin of that gondola shows the third colour and the swatch is marked as current with a check mark

#### Scenario: Mid-station shown
- **WHEN** the player opens the panel of a gondola with a mid-station
- **THEN** the panel says it has a mid-station and that it carries riders up and down
