## ADDED Requirements

### Requirement: Opening and closing the piste map

The Resort menu SHALL have a **Piste map** entry with an icon and its label. Choosing it MUST open the piste map as a full-screen panel inside the safe area, with the resort name as its title and a close button. The `M` key MAY also open and close it, but every action MUST be reachable without a keyboard. The map MUST close with its close button or Escape, and MUST NOT open on hover. While the map is open, input on it MUST NOT reach the game world, and the game MUST keep running.

#### Scenario: Open from the Resort menu
- **WHEN** the player opens the Resort menu and taps Piste map
- **THEN** the Resort menu closes and the piste map fills the screen with the resort name as title

#### Scenario: Close
- **WHEN** the piste map is open and the player taps the close button or presses Escape
- **THEN** the map closes and the 3D view is shown as before

#### Scenario: Input does not leak
- **WHEN** the player drags across the open map
- **THEN** the map pans and the game camera does not move

#### Scenario: Game keeps running
- **WHEN** the game runs at normal speed and the player opens the map
- **THEN** the game clock keeps advancing

### Requirement: What the map shows

The map SHALL draw, from the current resort, seen from one fixed oblique angle looking up the mountain from the valley:
- the terrain of the revealed areas as a stylised backdrop with snow, forest, rock and the village floor;
- locked areas greyed out and hatched, with their names;
- every built lift as a straight line between its base and top station, with a station mark at each end and a lift-type icon;
- every built slope as a line along its centre in its difficulty colour (green, blue, red, black) with a number badge;
- every building as an icon for its category (lodging, food and drink, shops and rental, services, parking, ski school);
- the village with a label.

Each slope's badge MUST show the slope's number and a shape for its colour (green circle, blue square, red diamond, black double diamond), so colour is never the only signal. A slope MUST be named "Slope <number>" while slopes have no other name.

#### Scenario: Small resort
- **GIVEN** a resort with one T-bar, two slopes (one blue, one red) and a hotel
- **WHEN** the player opens the map
- **THEN** the map shows one lift line with two station marks, a blue line with a square badge, a red line with a diamond badge and one lodging icon

#### Scenario: Locked area
- **WHEN** an area of the play area is not yet revealed
- **THEN** it is greyed out and hatched on the map and shows its name

### Requirement: Moving around the map

The player SHALL be able to pan the map by dragging (mouse or one finger) and zoom it with the scroll wheel, pinch, and on-screen **+** and **−** buttons. A **Fit** button MUST return to the view that shows the whole revealed resort, which is also the view the map opens with. Zoom MUST be limited between the fitted view and four times closer, and panning MUST keep part of the revealed resort on screen. The map MUST NOT rotate.

#### Scenario: Pinch to zoom
- **WHEN** the player pinches outward on the map
- **THEN** the map zooms in around the pinch centre, up to four times the fitted view

#### Scenario: Fit
- **WHEN** the player has zoomed in and taps Fit
- **THEN** the whole revealed resort is in view again

### Requirement: Selecting an item on the map

A click or tap on a lift, slope, station or building SHALL select it on the map and show an **info card** with its name, its kind, for a slope its colour (word and shape), its status, for a lift its wait, and a **Show in world** button. Each item MUST count as hit within 22 reference pixels of its line or icon, so the hit area is at least 44 px wide. When more than one item is within reach of the tap, a **Which one?** list of those items MUST appear instead, and choosing one shows its card. A drag MUST NOT select anything. Tapping empty map MUST close the card.

#### Scenario: Tap a lift
- **WHEN** the player taps on the line of a T-bar called "Dorfbahn"
- **THEN** the info card shows "Dorfbahn", T-bar, its status and its wait, with Show in world

#### Scenario: Tap near a crossing
- **WHEN** the player taps where a lift line crosses a slope line
- **THEN** a Which one? list shows both, and choosing the slope shows the slope's card

#### Scenario: Drag does not select
- **WHEN** the player drags starting on a lift line
- **THEN** the map pans and no card is shown

### Requirement: Show in world

**Show in world** SHALL close the map, move the game camera's focus to the item (the middle of a lift or slope line, or the building), and select the item so that its details panel opens where the item kind has one. Selecting MUST follow the same rules as selecting in the world, so an item kind that is not selectable in the world is only focused, not selected.

#### Scenario: Jump to a lift
- **WHEN** the player taps Show in world on a lift's info card
- **THEN** the map closes, the camera eases to the middle of the lift line and the lift's details panel opens

#### Scenario: Slope not yet selectable
- **GIVEN** slopes cannot be selected in the world
- **WHEN** the player taps Show in world on a slope's card
- **THEN** the map closes and the camera eases to the slope, and no details panel opens

### Requirement: Layers

The map SHALL have toggle buttons for the layers **Names**, **Status**, **Queue times** and **Grooming**. Names and Status MUST be on when a game starts; Queue times and Grooming MUST be off. The layer choice MUST be kept while the game runs and MAY be forgotten when the game is closed.
- **Names** shows the name of every lift and slope as a label next to it, and the village name; with Names off only the slope badges stay.
- **Status** draws every closed lift and slope as a dashed line with a closed icon. A lift is closed while the resort is closed and while it is broken down, closed for safety, being serviced or closed by the player; a slope is closed while the resort is closed or while it is closed by the player.
- **Queue times** shows a label at each lift's base station with its wait in minutes, or "Stopped".
- **Grooming** shows each slope's grooming state. Its button MUST be hidden while the game has no grooming service.

#### Scenario: Broken lift
- **GIVEN** the Status layer is on
- **WHEN** a lift breaks down while the map is open
- **THEN** within a second its line turns dashed and shows the closed icon

#### Scenario: Resort closed
- **GIVEN** the resort is closed to the public and the Status layer is on
- **WHEN** the player opens the map
- **THEN** every lift and slope is drawn as closed

#### Scenario: Queue times
- **GIVEN** the Queue times layer is on
- **WHEN** a running lift has a 12 min wait and another is broken down
- **THEN** the first shows "12 min" at its base station and the second shows "Stopped"

#### Scenario: No grooming yet
- **WHEN** the game has no grooming service
- **THEN** no Grooming button is shown

### Requirement: Legend

The map SHALL have a collapsible legend on an edge that lists the four slope colours with their badge shapes, the open and closed line styles, the lift station mark and every building category icon shown. The legend MUST only list layers that are switched on.

#### Scenario: Collapse the legend
- **WHEN** the player taps the legend's collapse button
- **THEN** the legend folds to a single button at the edge and the map uses the freed space

### Requirement: The map stays current

While the map is open, building, demolishing, moving or replacing a lift, slope or building, a terrain edit that changes a slope's colour, and revealing an area SHALL update the map within one second. Status and queue labels MUST refresh at least once a second. Opening the map MUST always show the resort as it is at that moment.

#### Scenario: Slope built while open
- **GIVEN** the map is open over a resort with two slopes
- **WHEN** a third slope is built
- **THEN** within a second the map shows three slope lines and badges

### Requirement: Export as an image

The map SHALL have a **Save image** button that writes a PNG of 3840×2160 pixels showing the whole revealed resort in the fitted view, with the resort name and the in-game date as title, the legend, and the layers that are switched on. The file MUST be named `<slug>-piste-map-<yyyyMMdd-HHmm>.png` after the resort's slug and the real time, and MUST be written to a `Screenshots` folder in the player's data folder, which is created when missing. On success an info notification "Piste map saved: <file name>" MUST be raised; on failure a warning notification with the reason MUST be raised and the game MUST keep running. Saving MUST NOT change the map on screen.

#### Scenario: Save the map
- **GIVEN** a resort with slug `alpenhof`
- **WHEN** the player taps Save image on 9 December 2026 at 14:05
- **THEN** `Screenshots/alpenhof-piste-map-20261209-1405.png` exists, is 3840×2160, and a notification names the file

#### Scenario: Folder not writable
- **WHEN** the Screenshots folder can't be written
- **THEN** a warning notification explains the file could not be saved and the map stays open

### Requirement: Touch, keyboard and theme

Every control on the map (close, +, −, Fit, layer toggles, legend collapse, Save image, Show in world, list entries) SHALL be a button of at least 44×44 reference pixels that works with a single tap or click. No information MUST need hover and no action MUST need a right-click. The panel MUST use the design tokens, follow the Day and Night theme, and keep every control fully visible at window sizes from 1280×720 to 3840×2160 and aspect ratios from 4:3 to 21:9 at every UI scale.

#### Scenario: Touch only
- **WHEN** the player uses only touch
- **THEN** they can open the map, pan, zoom, switch layers, inspect an item, jump to it and save the image

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 at the largest UI scale
- **THEN** every map control is fully visible and none overlap
