# map-overlays Specification

## Purpose

Map overlays the player turns on with on-screen buttons to colour the terrain and label structures with planning data: slope steepness, snow depth, guest density, lift queue times and locked areas, one at a time, each with a legend.

## Requirements

### Requirement: Overlays button

The Game scene SHALL show an Overlays button in the bottom-left corner, inset from the safe area by the `space-6` token, at least 44×44 reference pixels, with an icon and the label "Overlays". Clicking or tapping it SHALL unfold a column of overlay buttons directly above it, and fold the column away when it is open. Folding the column MUST NOT turn the active overlay off.

#### Scenario: Open the column
- **WHEN** the player clicks or taps Overlays while the column is folded
- **THEN** a column with the buttons Steepness, Snow depth, Guest density, Queue times and Locked areas unfolds above it, each at least 44×44 reference pixels with an icon and a name

#### Scenario: Fold the column with an overlay on
- **GIVEN** the steepness overlay is on and the column is open
- **WHEN** the player taps Overlays
- **THEN** the column folds away, the steepness overlay stays on and the Overlays button shows the steepness icon with a selected ring

#### Scenario: Unavailable overlay
- **GIVEN** the game has no lift queue statistics
- **WHEN** the player opens the column
- **THEN** the Queue times button is not shown

### Requirement: One overlay at a time

At most one map overlay SHALL be on at any time. Turning an overlay on MUST turn off the one that was on; clicking or tapping the active overlay's button MUST turn it off. The active overlay's button MUST be marked by fill and ring, not by colour alone.

#### Scenario: Switch overlays
- **GIVEN** the snow depth overlay is on
- **WHEN** the player taps Guest density
- **THEN** the snow depth overlay is gone and only the guest density overlay is shown

#### Scenario: Turn off
- **GIVEN** the guest density overlay is on
- **WHEN** the player taps Guest density again
- **THEN** no overlay is shown and no overlay button is marked active

### Requirement: Legend

While an overlay is on, a legend panel anchored to the left edge SHALL show the overlay's name and one row per band with a swatch, an icon and a text label including its numbers (for example "60–100 cm"). The legend MUST have a collapse button that reduces it to its title bar and a close button that turns the overlay off. Each control MUST be at least 44×44 reference pixels.

#### Scenario: Steepness legend
- **WHEN** the steepness overlay is turned on
- **THEN** the legend shows Green up to 12°, Blue 12–20°, Red 20–28°, Black 28–38° and Too steep over 38°, each with its swatch and icon

#### Scenario: Close from the legend
- **GIVEN** the queue times overlay is on
- **WHEN** the player taps the legend's close button
- **THEN** no overlay is shown and the legend is gone

#### Scenario: Collapse the legend
- **WHEN** the player taps the legend's collapse button
- **THEN** only the legend's title bar stays on screen and the overlay stays on

### Requirement: Steepness overlay

The steepness overlay SHALL tint the ground inside the play area by the piste colour a slope there would get, using the same steepness measure and limits as the slope creator (green up to 12°, blue up to 20°, red up to 28°, black above), and MUST mark ground steeper than 38° as too steep with its own colour and hatch. After the terrain changes, the tint MUST match the new ground within one second.

#### Scenario: Gentle meadow
- **GIVEN** a stretch of ground in the start area with a steepness of 8°
- **WHEN** the steepness overlay is on
- **THEN** that ground is tinted green

#### Scenario: Cliff
- **GIVEN** ground with a steepness of 42°
- **WHEN** the steepness overlay is on
- **THEN** that ground is tinted and hatched as too steep

#### Scenario: Same answer as the slope creator
- **GIVEN** the steepness overlay shows a stretch as red
- **WHEN** the player draws a slope along that stretch
- **THEN** the slope creator classifies that stretch as red

### Requirement: Snow depth overlay

The snow depth overlay SHALL shade the ground inside the play area by the natural snow depth at its height in the bands below 30 cm, 30–60 cm, 60–100 cm, 100–150 cm and 150 cm or more. The natural depth at a height MUST be interpolated linearly between the Valley depth at village height and the Top depth at Top height, clamped to that range. Each built slope MUST carry a label with its snow base in whole centimetres, and a slope below 30 cm MUST carry a thin-snow icon.

#### Scenario: Deeper on top
- **GIVEN** a Valley depth of 64 cm and a Top depth of 114 cm
- **WHEN** the snow depth overlay is on
- **THEN** the village floor is shaded in the 60–100 cm band and the ground at Top height in the 100–150 cm band

#### Scenario: Thin slope
- **GIVEN** a slope whose snow base is 22 cm
- **WHEN** the snow depth overlay is on
- **THEN** the slope's label reads "22 cm" with the thin-snow icon

#### Scenario: Fresh snow
- **GIVEN** the snow depth overlay is on
- **WHEN** the Valley depth rises from 58 cm to 62 cm
- **THEN** within one second the village floor moves from the 30–60 cm band to the 60–100 cm band

### Requirement: Guest density overlay

The guest density overlay SHALL show a heat map of the visitors on the ground (skiing, walking or queueing) counted on a 25 m grid and smoothed over neighbouring cells, in five bands from empty to crowded. Visitors riding a lift or inside a building MUST NOT be counted. The heat map MUST reflect visitor movement within half a second of real time.

#### Scenario: Crowd at a lift
- **GIVEN** 40 visitors queue at a tow lift and no one else is near
- **WHEN** the guest density overlay is on
- **THEN** the cells around the base station are shown in the most crowded band and the empty slopes are untinted

#### Scenario: Riders not counted
- **GIVEN** 30 visitors are riding a chairlift and none are on the ground below it
- **WHEN** the guest density overlay is on
- **THEN** the ground under the lift line is untinted

### Requirement: Queue times overlay

The queue times overlay SHALL show a label above every lift's base station with its current wait in whole minutes ("12 min") or "Stopped", with an icon and colour per band (under 5, 5–9, 10–19, 20 or more minutes). Each label MUST be at least 44×44 reference pixels, and clicking or tapping it MUST select the lift and open its details panel. The overlay SHALL only be available when the game keeps per-lift wait statistics.

#### Scenario: Short and long waits
- **GIVEN** lift A has a wait of 3 min and lift B a wait of 24 min
- **WHEN** the queue times overlay is on
- **THEN** lift A shows "3 min" with the under-5 icon and lift B shows "24 min" with the 20-or-more icon

#### Scenario: Open the lift from its label
- **WHEN** the player taps lift B's label
- **THEN** lift B is selected and its details panel opens

#### Scenario: Broken-down lift
- **GIVEN** a lift is broken down
- **WHEN** the queue times overlay is on
- **THEN** its label reads "Stopped" with the stopped icon

### Requirement: One wait label per lift

While the queue times overlay is on, the lifts' wait badges SHALL NOT be shown, so each lift has exactly one wait label. When the overlay is turned off, the wait badges MUST return.

#### Scenario: Badge replaced by the label
- **GIVEN** a lift with a 12 min wait shows its wait badge
- **WHEN** the queue times overlay is turned on
- **THEN** the badge is hidden and the lift shows only the overlay label

#### Scenario: Badge back
- **WHEN** the queue times overlay is turned off
- **THEN** the lift's wait badge is shown again

### Requirement: Locked areas overlay

The locked areas overlay SHALL grey and hatch every area that is not revealed, show each locked area's name at its centre and outline the edge of the play area. When an area is on offer for purchase, it MUST be marked "For sale" with a distinct hatch, and clicking or tapping its name MUST open the expansion panel. After an area is revealed, the overlay MUST update within one second.

#### Scenario: New game
- **GIVEN** a new game where only the start area is revealed
- **WHEN** the locked areas overlay is on
- **THEN** every other area is greyed and hatched with its name shown, and the start area's edge is outlined

#### Scenario: Area revealed
- **GIVEN** the locked areas overlay is on
- **WHEN** the area uphill of the start area is revealed
- **THEN** within one second that area is no longer greyed and the outline follows the new edge

### Requirement: Overlays update live

An active overlay SHALL reflect changes in the resort state within half a second of real time for guest density and queue times, and within one second for steepness, snow depth and locked areas, at every game speed. While the game is paused, the overlay MUST stay shown with its last values.

#### Scenario: Paused game
- **GIVEN** the queue times overlay is on
- **WHEN** the player pauses the game
- **THEN** the labels stay shown with the waits from when the game was paused

### Requirement: Overlays never need hover and keep selection working

Every overlay control and label SHALL work with a click or a tap; no overlay information MAY be shown only on hover and no right-click MAY be needed. With an overlay on, clicking or tapping a lift, slope or building MUST still select it, and the overlay control and labels MUST NOT pass input through to the game world.

#### Scenario: Select a building with an overlay on
- **GIVEN** the guest density overlay is on
- **WHEN** the player taps a hotel
- **THEN** the hotel's details panel opens and the overlay stays on

#### Scenario: Touch only
- **WHEN** the player uses only touch to open the column, turn on Snow depth, collapse the legend and turn the overlay off
- **THEN** each step works as it does with a mouse

### Requirement: Overlays fit every supported window shape

The Overlays button, its column and the legend SHALL stay fully visible and MUST NOT overlap the Build button, the build row, the camera controls or the top HUD pills at any window size from 1280×720 to 3840×2160 and any aspect ratio from 4:3 to 21:9, at every UI scale the settings allow.

#### Scenario: Narrow window with everything open
- **WHEN** the window is 1440×1080 at the largest UI scale with the build row, the overlay column and the legend open
- **THEN** none of their bounds intersect each other or the camera controls

### Requirement: Overlays follow the theme

Overlay colours, labels and the legend SHALL take their colours from the design tokens and MUST switch with the Day and Night themes in the same frame as the rest of the UI. Every band MUST be told apart by its icon and text label as well as its colour.

#### Scenario: Night skiing
- **GIVEN** the steepness overlay is on
- **WHEN** the theme changes to Night
- **THEN** the tint and the legend use the Night piste colours in the same frame

### Requirement: Overlay performance

With any one overlay on, the Game scene SHALL keep the 60 fps target of `docs/engine.md` §10, and the overlay with its labels MUST add no more than 1 ms per frame and allocate no managed memory per frame after it has been turned on.

#### Scenario: Busy resort
- **GIVEN** a resort with 500 visitors and 10 lifts on the reference laptop at 1080p Medium
- **WHEN** the guest density overlay is on and the camera pans across the map
- **THEN** the frame time stays within 16.7 ms and the overlay's own cost in the Profiler is at most 1 ms

### Requirement: The active overlay is not saved

The active overlay SHALL be kept for the current session only. A loaded or new game MUST start with no overlay on.

#### Scenario: Continue a game
- **GIVEN** the player saved with the snow depth overlay on
- **WHEN** the player continues that game
- **THEN** no overlay is shown

### Requirement: Roads overlay button

The Overlays column SHALL include a Roads button after the other overlay buttons, at least 44×44 reference pixels, with a road icon and the label "Roads". It MUST always be available in a game. Clicking or tapping it MUST turn the roads overlay on, and clicking or tapping it while the roads overlay is on MUST turn it off, following the one-overlay-at-a-time rule.

#### Scenario: Turn the roads overlay on
- **GIVEN** the Overlays column is open and no overlay is on
- **WHEN** the player taps Roads
- **THEN** the roads overlay is shown, the Roads button is marked active by fill and ring, and the roads legend is shown

#### Scenario: Turn it off again
- **GIVEN** the roads overlay is on
- **WHEN** the player taps Roads again
- **THEN** no overlay is shown and no overlay button is marked active

#### Scenario: Switch from steepness to roads
- **GIVEN** the steepness overlay is on
- **WHEN** the player taps Roads
- **THEN** the steepness tint is gone and only the roads overlay is shown

### Requirement: Roads overlay tint

While the roads overlay is on, the ground of the whole map SHALL be tinted on a grid of at most 2 m cells: every cell of the road network (the valley road and every built road, 6 m wide) in the `road` colour, every cell of the base map's service road in the `service-road` colour with a hatch, and every other cell with a dimming tint so the roads stand out. The walking paths of the base map MUST NOT be tinted as roads.

#### Scenario: Valley road on a new game
- **GIVEN** a new game on the committed base map
- **WHEN** the roads overlay is on
- **THEN** every cell along the valley road from the map edge onto the valley floor is tinted in the road colour, without a gap, and the cells next to it that are not on the road are dimmed

#### Scenario: Service road
- **WHEN** the roads overlay is on
- **THEN** the service road from the valley edge to above the treeline is tinted and hatched in the service road colour, and the walking paths are only dimmed

### Requirement: Road cells

The roads overlay SHALL count a cell as a road cell when its centre lies within half the road's width of the road's centre line, and every cell the centre line passes through MUST count as well, so a road is never shown broken up.

#### Scenario: Exactly the road cells
- **GIVEN** the road network and the service road of a generated map
- **WHEN** the roads overlay classifies the map
- **THEN** a cell is a road cell exactly when its centre lies within 3 m of a road centre line or the centre line passes through it, and a service road cell by the same rule for the service road

### Requirement: Roads overlay legend

While the roads overlay is on, the legend SHALL be titled "Roads" and show a "Road" band with the label "Drivable, 6 m" and a "Service road" band with the label "Groomers only", each with its swatch and its own icon, so the bands never depend on colour alone.

#### Scenario: Roads legend
- **WHEN** the roads overlay is turned on
- **THEN** the legend shows "Road" and "Service road", each with a swatch, an icon and its label

### Requirement: Roads overlay follows the road network

While the roads overlay is on, the tint SHALL match the current road network within one second after a road is built or the network changes otherwise, at every game speed and while the game is paused.

#### Scenario: New road
- **GIVEN** the roads overlay is on
- **WHEN** the player builds a 120 m road from the valley road
- **THEN** within one second its cells are tinted in the road colour

#### Scenario: Road built while the overlay is off
- **GIVEN** the roads overlay is off
- **WHEN** the player builds a road and then turns the roads overlay on
- **THEN** the new road is tinted from the first frame the overlay is shown

### Requirement: Roads overlay colours

The `road` and `service-road` colours and the dimming tint SHALL come from design tokens with Day and Night values, and MUST switch with the theme in the same frame as the rest of the UI. The road colour MUST stand out against snow in both themes, with a contrast ratio of at least 3:1 against the snow colour of the theme.

#### Scenario: Night theme
- **GIVEN** the roads overlay is on
- **WHEN** the theme changes to Night
- **THEN** the road, service road and dimming tints and the legend swatches use their Night values in the same frame
