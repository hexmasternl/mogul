## MODIFIED Requirements

### Requirement: On-screen camera controls

The Game scene SHALL offer on-screen camera controls for zoom in, zoom out, rotate left, rotate right, tilt up, tilt down and Turn to north, in a panel at the right screen edge inside the safe area. Each is at least 44 × 44 px at the reference resolution and works with a click and a tap; the zoom, rotate and tilt buttons repeat while held. The panel can be collapsed behind the compass button.

#### Scenario: Buttons without a mouse
- **WHEN** the player opens the panel and taps rotate left, zoom in and tilt down on a touch screen
- **THEN** the heading, distance and pitch change as with the matching gestures

#### Scenario: Held button repeats
- **WHEN** the player holds the zoom-in button
- **THEN** the view keeps zooming in until the button is released or the minimum distance is reached

#### Scenario: Collapse the controls
- **WHEN** the player collapses the camera controls
- **THEN** only the compass button, which expands them again, stays on screen

### Requirement: Compass shows north and resets the heading

The compass button SHALL point to map north at the current heading, whether the panel is shown or hidden. The Turn to north button in the camera controls panel SHALL turn the view back to a heading of 0° smoothly, within one second, without moving the focus point.

#### Scenario: Compass follows the heading
- **WHEN** the panel is hidden and the player rotates the view by a two-finger twist to a heading of 90°
- **THEN** the compass button's needle points to map north on screen

#### Scenario: Back to north
- **WHEN** the heading is 135° and the player opens the panel and taps Turn to north
- **THEN** within one second the heading is 0° and the focus point has not moved

## ADDED Requirements

### Requirement: Compass button toggles the camera controls

The Game scene SHALL show a round compass button at the right screen edge, inside the safe area, with a hit target of at least 44 × 44 px. A click or tap on it MUST show the camera controls panel, and the next click or tap MUST hide it. The compass button stays on screen in both states. The panel MUST be hidden each time a game is entered.

#### Scenario: Collapsed on entering a game
- **WHEN** the player starts a new game or continues a saved one
- **THEN** only the compass button is shown at the right edge and the camera controls panel is hidden

#### Scenario: Open and close the panel
- **WHEN** the player taps the compass button, and then taps it again
- **THEN** the first tap shows the camera controls panel and the second hides it, and the compass button stays visible throughout
