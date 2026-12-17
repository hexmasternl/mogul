# camera-navigation Specification

## Purpose

How the player moves the game camera around the map: pan, zoom, rotate and tilt with the mouse, the keyboard, touch gestures and on-screen controls. It covers the limits the camera stays within, the view a new game opens with, and a development read-out for tuning these values.

## Requirements

### Requirement: The camera orbits a focus point on the ground

The game camera SHALL look at a focus point that lies on the terrain surface. Its view is fully described by the focus point (map x, z), the heading (0–360°, 0 = looking north), the pitch (degrees below the horizon) and the distance from the focus point (m). The focus point stays centred on screen.

#### Scenario: View is determined by four values
- **WHEN** the camera is set to a focus point, heading, pitch and distance
- **THEN** the camera looks at that point on the terrain from that heading, pitch and distance, and the point is at the centre of the screen

#### Scenario: Focus point follows the ground
- **WHEN** the focus point is moved from the valley floor onto the apron
- **THEN** the focus point's altitude changes with the terrain, so it always lies on the ground

### Requirement: Pan by dragging

Dragging with the left mouse button or with one finger SHALL move the view so that the ground point under the pointer when the drag started stays under the pointer while it moves. A press that moves less than the drag threshold before release MUST count as a click or tap, not a pan.

#### Scenario: Ground follows the pointer
- **WHEN** the player presses the left mouse button on a point on the ground and drags 300 px to the right
- **THEN** that ground point is still under the pointer (within 2 px) and the view has moved left across the map

#### Scenario: Touch pan
- **WHEN** the player drags one finger across the screen
- **THEN** the view pans in the same way as a left-drag with the mouse

#### Scenario: A click is not a pan
- **WHEN** the player presses and releases the left mouse button with less than the drag threshold of movement
- **THEN** the view does not move, and the press is delivered as a click

### Requirement: Pan with the keyboard

W, A, S, D and the arrow keys SHALL pan the view forward, left, back and right relative to the current heading, at a speed that grows with the camera distance, so that a held key crosses the screen in about the same time at every zoom level.

#### Scenario: Forward follows the heading
- **WHEN** the heading is 90° (looking east) and the player holds W
- **THEN** the focus point moves east

### Requirement: Zoom with the scroll wheel and pinch

The scroll wheel and a two-finger pinch SHALL change the distance, keeping the ground point under the pointer (or between the fingers) in place on screen. Scrolling forward or spreading the fingers zooms in.

#### Scenario: Zoom towards the cursor
- **WHEN** the pointer is over a shack and the player scrolls forward one notch
- **THEN** the distance shrinks and the shack stays under the pointer (within 4 px)

#### Scenario: Pinch zoom
- **WHEN** the player spreads two fingers apart on a touch screen
- **THEN** the distance shrinks, centred on the point between the fingers

### Requirement: Zoom limits

The distance SHALL stay between a minimum and a maximum that are set in the camera settings. Zoom input beyond a limit leaves the distance at the limit.

#### Scenario: Zooming past the minimum
- **WHEN** the player keeps scrolling forward after reaching the minimum distance
- **THEN** the distance stays at the minimum and the view does not move closer

#### Scenario: Zooming past the maximum
- **WHEN** the player keeps pinching in after reaching the maximum distance
- **THEN** the distance stays at the maximum

### Requirement: Rotate around the focus point

Dragging with the right or middle mouse button horizontally, a two-finger twist, and the Q and E keys SHALL change the heading, turning the view around the focus point. The focus point stays where it is.

#### Scenario: Right-drag rotates
- **WHEN** the player drags with the right mouse button to the left
- **THEN** the heading changes and the focus point's map position does not

#### Scenario: Twist rotates
- **WHEN** the player twists two fingers 45° clockwise on a touch screen
- **THEN** the view turns by about 45° around the point between the fingers

#### Scenario: Full turn
- **WHEN** the player keeps rotating in one direction
- **THEN** the heading wraps past 360° with no limit and no jump in the view

### Requirement: Tilt within limits

Two-finger vertical drag, Ctrl + right-drag vertically, and the R and F keys SHALL change the pitch, which stays between a minimum and a maximum set in the camera settings.

#### Scenario: Tilt stops at the limit
- **WHEN** the player keeps tilting the view upward after reaching the minimum pitch
- **THEN** the pitch stays at the minimum

#### Scenario: Two-finger tilt
- **WHEN** the player drags two fingers upward together on a touch screen
- **THEN** the pitch changes and the heading and distance do not

### Requirement: Pitch follows zoom

When pitch-follows-zoom is turned on in the camera settings, zooming SHALL move the pitch towards a flatter view near the minimum distance and a steeper view near the maximum distance. A pitch the player set by tilting is kept as an offset on top.

#### Scenario: Zooming in flattens the view
- **WHEN** pitch-follows-zoom is on and the player zooms from the maximum to the minimum distance without tilting
- **THEN** the pitch at the minimum distance is smaller (flatter) than at the maximum distance

### Requirement: The camera never goes into the terrain

The camera SHALL stay at least a clearance height (set in the camera settings) above the terrain directly below it. When an orbit, tilt or zoom would take it lower, the camera is raised instead, and it moves smoothly.

#### Scenario: Looking uphill from close in
- **WHEN** the focus point is at the foot of a steep slope and the player rotates the view so the camera is uphill of the focus point
- **THEN** the camera stays at least the clearance height above the ground below it and the terrain never fills the screen from inside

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

### Requirement: No camera action needs hover, right-click or a keyboard

Every camera action (pan, zoom, rotate, tilt, reset heading) SHALL be possible with touch alone and with a left-click-only mouse. Keyboard keys, the right and middle mouse buttons and the scroll wheel are shortcuts only.

#### Scenario: Left-button mouse only
- **WHEN** the player uses a mouse with only a left button and no wheel
- **THEN** they can pan by dragging and zoom, rotate and tilt with the on-screen controls

### Requirement: Camera input does not leak through the UI

Pointer, scroll and touch input that starts on a HUD element or panel MUST NOT move the camera. A drag that starts on the map keeps controlling the camera when it passes over the UI.

#### Scenario: Scrolling over a panel
- **WHEN** the player scrolls the wheel while the pointer is over a HUD panel
- **THEN** the camera does not zoom

#### Scenario: Dragging across the HUD
- **WHEN** the player starts a drag on the ground and moves the pointer over the Build button
- **THEN** the view keeps panning until the button is released

### Requirement: Camera movement is smooth and frame-rate independent

Camera input SHALL move the view the same amount at every frame rate. Zoom, rotate and keyboard pan ease out over at most 0.3 s after input stops. A drag pan follows the pointer directly, with no lag.

#### Scenario: Same zoom at 30 and 144 fps
- **WHEN** the same scroll input is given once at 30 fps and once at 144 fps
- **THEN** the resulting distance differs by less than 1%

### Requirement: Start view of a new game

A new game SHALL open at the start view set in the camera settings: a focus point, heading, pitch and distance. The default start view looks at the apron from close by, with the foot of the mountain in view, and lies inside the start area of the play area. The start view does not limit where the camera can go afterwards.

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** the camera shows the start view from the camera settings, with its focus point inside the play area

#### Scenario: Start view changed in settings
- **WHEN** a developer changes the start view in the camera settings and starts a new game
- **THEN** the game opens at the new start view

### Requirement: Camera read-out for development

The editor and development builds SHALL offer a camera read-out, opened by a toggle. It shows live, at least 4 times per second: the focus point (map x and z in m, altitude in m), the camera position (map x, z, altitude), the heading and pitch (°), the distance (m) and the zoom level (0% at the maximum distance, 100% at the minimum). Release builds MUST NOT include it.

#### Scenario: Read the view
- **WHEN** a developer opens the read-out and zooms in
- **THEN** the distance and zoom level shown change while zooming, and settle on the values of the final view

#### Scenario: Release build
- **WHEN** the game is built as a release build
- **THEN** the camera read-out and its toggle are not present

### Requirement: Copy the current view

The camera read-out SHALL have a Copy view button that puts the current focus point, heading, pitch and distance on the clipboard as text in the format the camera settings accept as a start view.

#### Scenario: Copy and reuse a view
- **WHEN** a developer copies the view, pastes it as the start view in the camera settings and starts a new game
- **THEN** the game opens at the copied view (within 1 m and 0.5°)

### Requirement: Follow a target

The camera SHALL be able to follow a target, such as a selected visitor: while following, the focus point MUST move smoothly and frame-rate independently to the target's ground position every frame, and zoom, rotate and tilt MUST keep working. Any pan input (drag, keyboard or on-screen pan control) MUST end following. When the target is inside a building, the focus MUST hold at that building.

#### Scenario: Skier moves
- **WHEN** the camera follows a skier going down a slope
- **THEN** the skier stays near the centre of the view

#### Scenario: Zoom while following
- **WHEN** the player pinches to zoom while following
- **THEN** the camera zooms and keeps following

#### Scenario: Pan ends following
- **WHEN** the player drags to pan while following
- **THEN** the camera pans and no longer follows the target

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

### Requirement: Compass button toggles the camera controls

The Game scene SHALL show a round compass button at the right screen edge, inside the safe area, with a hit target of at least 44 × 44 px. A click or tap on it MUST show the camera controls panel, and the next click or tap MUST hide it. The compass button stays on screen in both states. The panel MUST be hidden each time a game is entered.

#### Scenario: Collapsed on entering a game
- **WHEN** the player starts a new game or continues a saved one
- **THEN** only the compass button is shown at the right edge and the camera controls panel is hidden

#### Scenario: Open and close the panel
- **WHEN** the player taps the compass button, and then taps it again
- **THEN** the first tap shows the camera controls panel and the second hides it, and the compass button stays visible throughout
