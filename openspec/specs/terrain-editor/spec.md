# terrain-editor Specification

## Purpose

Defines the terrain editor: the build tool the player uses to reshape the ground of the running game. Its first option is Flatten surface, which levels a square patch of ground and blends its edges into the surrounding slope. All of it works by mouse, touch and keyboard, with a preview before anything changes.

## Requirements

### Requirement: Terrain editor in the build menu

The build menu SHALL have a **Slopes** entry that starts the terrain editor. While the editor runs it MUST show an options bar with its options. It MUST also show a **Close** button that ends the editor and brings the Build button back.

#### Scenario: Open the terrain editor
- **WHEN** the player opens the build menu and chooses Slopes
- **THEN** the build menu closes, the Build button is hidden and the terrain editor shows its options bar with Draw slope and Flatten surface and a Close button

#### Scenario: Close the terrain editor
- **WHEN** the player chooses Close in the terrain editor
- **THEN** the editor ends, no mask or preview stays on the ground, and the Build button is shown again

### Requirement: Flatten surface option

The options bar SHALL offer **Draw slope** and **Flatten surface**, in that order, each with an icon and its text label, and a hit target of at least 44×44 reference pixels. Draw slope MUST be selected when the editor opens. Choosing the other option MUST end the current option's preview without changing anything. The selected option MUST be marked by more than colour alone.

#### Scenario: Draw slope selected on open
- **WHEN** the terrain editor opens
- **THEN** Draw slope is shown selected, with its label, and the start zone preview is shown on the ground

#### Scenario: Flatten surface selected on open
- **WHEN** the player has placed a start zone and then chooses Flatten surface
- **THEN** Flatten surface is shown selected, the slope preview disappears, nothing is built or charged, and the flatten mask is shown on the ground

### Requirement: Square mask on the ground

With Flatten surface active, the editor SHALL draw a square **mask** on the ground, lined up with the map's north–south and east–west directions. It MUST also draw the **blend band** around the square, styled differently from the square itself. While the mask is not pinned, it MUST follow the mouse pointer over the ground. On touch, it MUST start at the ground point at the centre of the screen.

#### Scenario: Mask follows the mouse
- **WHEN** Flatten surface is active, the mask is not pinned and the player moves the mouse over the terrain
- **THEN** the square and its blend band move with the pointer and lie on the ground

#### Scenario: Touch start
- **WHEN** Flatten surface becomes active on a device with touch and no mouse
- **THEN** the mask is shown on the ground at the centre of the screen

### Requirement: Mask size by wheel and buttons

The square's side SHALL run from 4 m to 80 m and start at 16 m. One mouse-wheel notch up makes it one step larger and one notch down one step smaller. A step is 2 m below 20 m and 4 m from 20 m on. The editor MUST show **Smaller** and **Larger** buttons that change the size by one step, so the size can be changed without a wheel. It MUST also show the current size, e.g. "16 × 16 m".

#### Scenario: Wheel resizes the mask
- **WHEN** Flatten surface is active with a 16 m mask and the player scrolls one notch up
- **THEN** the mask becomes 18 m wide, the size reads "18 × 18 m" and the camera does not zoom

#### Scenario: Size limits
- **WHEN** the mask is 80 m and the player scrolls up or chooses Larger
- **THEN** the mask stays 80 m

#### Scenario: Resize by touch
- **WHEN** the player taps Smaller with a 24 m mask
- **THEN** the mask becomes 20 m

### Requirement: The wheel belongs to the tool

While Flatten surface is active, the mouse wheel over the terrain SHALL resize the mask and MUST NOT zoom the camera. The camera's on-screen zoom buttons, pinch-to-zoom and every other camera control MUST keep working. The wheel MUST zoom the camera again as soon as the editor closes.

#### Scenario: Camera zoom while flattening
- **WHEN** Flatten surface is active and the player taps the camera's zoom-in button
- **THEN** the camera zooms in and the mask keeps its size

#### Scenario: Wheel after closing
- **WHEN** the player closes the terrain editor and scrolls the wheel over the terrain
- **THEN** the camera zooms

### Requirement: Pin the mask to preview

A click or tap on the ground SHALL **pin** the mask there and show a preview of the flattened ground. While the mask is pinned:
- a click or tap elsewhere MUST move the pinned mask there
- a drag that starts on the square MUST move it
- any other drag MUST move the camera
- resizing MUST update the preview

#### Scenario: Pin and preview
- **WHEN** the player clicks the terrain with Flatten surface active
- **THEN** the mask stays at that spot, the flattened ground and blend band are previewed there, and Confirm and Cancel are shown

#### Scenario: Move the pinned mask
- **WHEN** the mask is pinned and the player taps another spot on the terrain
- **THEN** the mask and its preview move to that spot

#### Scenario: Drag elsewhere moves the camera
- **WHEN** the mask is pinned and the player drags on the terrain away from the square
- **THEN** the camera moves and the mask stays pinned where it was

### Requirement: Preview shows what will change

While the mask is pinned, the step bar SHALL show:
- the size
- the flat height, as an altitude in metres
- the volume of earth moved, in m³ (cut plus fill)
- whether the spot is valid, with the reason when it is not

The preview MUST NOT change the world.

#### Scenario: Preview figures
- **WHEN** the player pins a 16 m mask on a gentle slope
- **THEN** the step bar shows "16 × 16 m", the flat height in metres and the earth moved in m³, and Confirm is enabled

#### Scenario: Cancel leaves no trace
- **WHEN** the player pins the mask and then chooses Cancel
- **THEN** the ground, trees and rocks are exactly as before, the mask is unpinned and follows the pointer again

### Requirement: Flat at the average height

Applying a flatten SHALL set every ground point inside the square to one **flat height**: the average height of the untouched ground inside the square. After the flatten, the steepness measured anywhere inside the square, away from its edges, MUST be 0° within the map's height precision.

#### Scenario: Flatten on a slope
- **WHEN** the player pins a 20 m mask on a uniform 10° slope and confirms
- **THEN** every ground point inside the square is within 0.05 m of the average height the ground there had before

#### Scenario: Flat ground stays as it is
- **WHEN** the player flattens a square on ground that is already level
- **THEN** no ground point changes by more than 0.05 m and the earth moved reads 0 m³

### Requirement: Blend band smooths the edges

Around the square, the ground SHALL ease from the flat height back to the untouched ground across a **blend band**. The band is half the square's side wide, at least 6 m, and wider where the flatten cuts or fills deeply. There MUST be no step or ridge at the square's edge or at the band's outer edge. Ground beyond the band MUST NOT change.

#### Scenario: Smooth edges on a slope
- **WHEN** the player flattens a 20 m square on a uniform 15° slope
- **THEN** the ground in the band meets the flat square and the untouched slope without a step, and no point in the band is steeper than 30°

#### Scenario: Beyond the band is untouched
- **WHEN** a flatten is applied
- **THEN** every ground point outside the square and its blend band has exactly the height it had before

### Requirement: Spots that cannot be flattened

The pinned mask SHALL be shown as invalid, with its reason, and Confirm MUST be disabled, when the square or its blend band:
- covers a lift (a station, a tower or the line between them)
- covers a shack or another building
- reaches outside the revealed play area or the map
- would raise or lower any ground point by more than 8 m

An invalid mask MUST be marked by its outline style and the reason text, not by colour alone.

#### Scenario: Lift in the way
- **WHEN** the player pins the mask over a tow lift's base station or the line between its stations
- **THEN** the mask is shown as invalid with "A lift is in the way." and Confirm is disabled

#### Scenario: Building in the way
- **WHEN** the player pins the mask over a shack
- **THEN** the mask is shown as invalid with "A building is in the way." and Confirm is disabled

#### Scenario: Outside the play area
- **WHEN** the player pins the mask so that its blend band reaches past the edge of the revealed area
- **THEN** the mask is shown as invalid with "Outside the area you can build in." and Confirm is disabled

#### Scenario: Too deep
- **WHEN** the player pins an 80 m mask on a 30° slope
- **THEN** the mask is shown as invalid with "Too steep to flatten this much. Try a smaller square." and Confirm is disabled

#### Scenario: Becomes valid after resizing
- **WHEN** the pinned mask is invalid only because it is too deep and the player makes it smaller until the deepest change is 8 m or less
- **THEN** the mask is shown as valid and Confirm is enabled

### Requirement: Confirm applies the flatten

Confirm SHALL apply the flatten to the running game's ground, then unpin the mask and keep the terrain editor open for the next flatten. The change MUST show at once in the drawn terrain, with no seam where terrain tiles meet. It MUST also show in everything that reads the ground: the camera, lift building, steepness and the snow on the ground.

#### Scenario: Apply
- **WHEN** the player confirms a valid pinned mask
- **THEN** the drawn terrain shows the flat square and blend band in the next frame, the mask is unpinned and the editor stays open

#### Scenario: Across a tile seam
- **WHEN** the player flattens a square that straddles the border between two terrain tiles
- **THEN** both tiles show the flattened ground with no gap or step along the border

#### Scenario: Lift tools see the new ground
- **WHEN** the player flattens a patch and then places a tow lift base station on it
- **THEN** the base station reads the flattened ground as level

### Requirement: Trees and rocks are cleared

When a flatten is applied, every tree, boulder and rock outcrop standing inside the square or its blend band SHALL be removed from the game. The preview MUST show which trees and rocks will go.

#### Scenario: Clear the forest patch
- **WHEN** the player confirms a flatten in the forest
- **THEN** no tree or rock stands inside the square or its blend band, and the trees outside it are unchanged

### Requirement: Keyboard shortcuts are extras

Every action of the terrain editor SHALL be reachable by mouse or touch alone through its on-screen controls. On a keyboard:
- Escape MUST unpin a pinned mask, and close the editor when nothing is pinned
- Enter MUST confirm a valid pinned mask
- `[` and `]` MUST make the mask smaller and larger

#### Scenario: Escape steps back
- **WHEN** the mask is pinned and the player presses Escape, then presses Escape again
- **THEN** the first press unpins the mask and the second closes the terrain editor

#### Scenario: Touch only
- **WHEN** a player with only a touch screen opens the terrain editor
- **THEN** they can pick the size with Smaller and Larger, pin the mask by tapping, move it, confirm, cancel and close, all with taps and drags
