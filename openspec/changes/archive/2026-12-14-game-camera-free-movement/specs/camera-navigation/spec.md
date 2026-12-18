## ADDED Requirements

### Requirement: The camera roams the whole map

From the first frame of a game the camera focus SHALL be free to move to any point on the map, including areas that are not revealed or bought and ground outside the play area. The heading MUST be free to turn a full 360°. Looking at ground does not make it buildable: where building is allowed is decided by the play area alone (see `play-area-bounds`).

#### Scenario: Pan into locked land
- **WHEN** the player starts a new game and keeps panning north up the hill past z = 1350 m
- **THEN** the focus keeps moving uphill into the land that is not yet bought

#### Scenario: Pan towards the valley
- **WHEN** the player starts a new game and keeps panning south past the start area
- **THEN** the focus keeps moving south until it reaches the map edge

#### Scenario: Full turn from the start
- **WHEN** the player starts a new game and keeps rotating clockwise
- **THEN** the heading passes 20°, 180° and 360° without stopping

#### Scenario: Same with every input
- **WHEN** the player pans past the start area once by left-drag, once with the arrow keys, once with a one-finger drag and once by zooming in towards a point outside the play area
- **THEN** in each case the focus moves outside the play area

#### Scenario: Looking does not allow building
- **WHEN** the focus is in an area that is not yet bought and the player places a tow lift's end station there
- **THEN** the preview is invalid with the reason "Outside your land"

### Requirement: The focus stays on the map

The camera focus SHALL stay inside the map rectangle inset by the map-edge margin from the camera settings (default 100 m), unless Ignore limits is on. Panning, zooming or following towards the outside stops the focus at that edge and slides along it rather than stopping dead. Beyond the map edge the view shows the land and ridges around the map, never empty space.

#### Scenario: Stop at the south edge
- **WHEN** the player keeps panning south with the default margin
- **THEN** the focus stops at z = 100 m and does not go further south

#### Scenario: Slide along the edge
- **WHEN** the focus is at z = 100 m and the player pans diagonally south-east
- **THEN** the focus keeps moving east along z = 100 m until it reaches the east edge at x = 3,996 m

#### Scenario: Zoom towards a point beyond the edge
- **WHEN** the focus is at the west edge and the player zooms in towards a point on the land beyond the map
- **THEN** the focus stays at x = 100 m and the distance still shrinks

#### Scenario: No empty space at the edge
- **WHEN** the focus is at a corner of the map at the maximum distance and the minimum pitch, looking outward
- **THEN** every part of the screen below the horizon shows terrain or the land around the map

#### Scenario: Margin from the settings
- **WHEN** a developer sets the map-edge margin to 0 m and pans south
- **THEN** the focus stops at z = 0 m

### Requirement: Ignore limits for tuning

The camera read-out SHALL have an Ignore limits toggle. While it is on, the zoom and pitch limits and the map edge do not confine the camera, but the terrain clearance still applies. Turning it off moves the camera back within the limits and onto the map smoothly.

#### Scenario: Look beyond the map edge
- **WHEN** a developer turns Ignore limits on and pans past the edge of the map
- **THEN** the view keeps moving, and when Ignore limits is turned off the focus point returns onto the map, inside the map-edge margin

#### Scenario: Zoom past the limits
- **WHEN** a developer turns Ignore limits on and keeps scrolling back past the maximum distance
- **THEN** the distance grows beyond the maximum, and when Ignore limits is turned off it eases back to the maximum

## MODIFIED Requirements

### Requirement: Start view of a new game

A new game SHALL open at the start view set in the camera settings: a focus point, heading, pitch and distance. The default start view looks at the apron from close by, with the foot of the mountain in view, and lies inside the start area of the play area. The start view does not limit where the camera can go afterwards.

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** the camera shows the start view from the camera settings, with its focus point inside the play area

#### Scenario: Start view changed in settings
- **WHEN** a developer changes the start view in the camera settings and starts a new game
- **THEN** the game opens at the new start view

## REMOVED Requirements

### Requirement: Start bounds of a new game

**Reason**: The camera no longer has start bounds, progression bounds or a heading arc (issue #122). Building is confined by the play area, so the camera limit only got in the way.

**Migration**: See "The camera roams the whole map" and "The focus stays on the map". The start bounds setting is removed from the camera settings; no save holds camera bounds.

### Requirement: Ignore limits while tuning

**Reason**: There is no play-area limit left to lift (issue #122); Ignore limits now lifts the zoom and pitch limits and the map edge. Its scenario "Look beyond the play area" no longer holds.

**Migration**: See "Ignore limits for tuning". The toggle, its name and its place in the camera read-out are unchanged.
