## MODIFIED Requirements

### Requirement: Steepness overlay while drawing

While Draw slope is active, the map's steepness overlay SHALL be shown, replacing any other map overlay. When Draw slope ends, the overlay that was on before Draw slope opened MUST be restored, or no overlay when none was on. If the player turns on a different overlay while drawing, that overlay MUST stay on when Draw slope ends.

#### Scenario: Overlay on open
- **WHEN** the player selects Draw slope
- **THEN** the steepness overlay is shown on the terrain

#### Scenario: Previous overlay restored
- **GIVEN** the guest density overlay is on
- **WHEN** the player opens Draw slope and then cancels it
- **THEN** the steepness overlay is shown while drawing, and the guest density overlay is on again afterwards

#### Scenario: Nothing on before
- **GIVEN** no overlay is on
- **WHEN** the player confirms a slope and Draw slope ends
- **THEN** no overlay is shown

#### Scenario: Player picks another overlay while drawing
- **GIVEN** Draw slope is active with the steepness overlay shown
- **WHEN** the player turns on the snow depth overlay and then ends Draw slope
- **THEN** the snow depth overlay stays on
