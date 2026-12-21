# apartment-build-tool Specification

## Purpose

Defines how the player builds an apartment: choosing Apartments in the build menu, picking one of the 8 designs, moving and rotating a preview over the terrain, seeing whether the spot is valid and why, and placing or cancelling, by mouse, touch or keyboard.

## Requirements

### Requirement: Apartments in the build menu

The build menu SHALL offer an Apartments entry, after Lifts. Choosing it MUST close the menu, hide the Build button and start the apartment build tool.

#### Scenario: Entry shown
- **WHEN** the player opens the build menu in a new game
- **THEN** it shows Lifts and Apartments, in that order

#### Scenario: Start the tool
- **WHEN** the player chooses Apartments
- **THEN** the build menu closes, the Build button is hidden and the apartment design choice is shown

### Requirement: Choose one of all apartment designs

The tool SHALL first show an accommodation choice with every design in the apartment catalogue (8), the lodging catalogue (9) and the hotel catalogue (6), grouped under the headings Apartments, Chalets, Guesthouses, Hostels and Hotels, in that order, plus a Cancel button. Each design MUST be a build card (`build-cards`) with the design's name, picture, maximum guests, number of levels, footprint, included services and build price; lodging cards MUST also show where the design may stand ("Valley only" or "Valley and mountain"). Hotel cards MUST follow `hotel-build-tool`: stories instead of levels, and the guests, footprint and price of the smallest layout as "from" values. Included services that don't fit the overlay MUST end with "+N more". The choice MUST scroll when it does not fit the screen. Choosing an available card MUST start placement of that design; Cancel MUST end the tool.

#### Scenario: All designs offered
- **WHEN** the accommodation choice is shown
- **THEN** it has 8 apartment cards under Apartments, 3 cards each under Chalets, Guesthouses and Hostels, and 6 cards under Hotels, 23 in all

#### Scenario: Card content
- **WHEN** the Luxurious Large apartment card is shown
- **THEN** it reads 18 guests, 4 levels, 15 × 11 m and its build price, and lists sauna, extra bathroom, breakfast, whirlpool, private indoor pool and butler in that order as far as they fit, followed by "+N more" for the rest

#### Scenario: Lodging card content
- **WHEN** the Hostel Medium card is shown
- **THEN** it reads 48 guests, 3 levels, 18 × 12 m, lists shared kitchen and common room, and reads "Valley only"

#### Scenario: Hotels come last
- **WHEN** the player scrolls the accommodation choice to the end
- **THEN** the last group is Hotels, after Hostels

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the accommodation choice
- **THEN** the tool ends, nothing is built and the Build button is shown again

### Requirement: Placement preview on the terrain

During placement the tool SHALL show a preview of the chosen design standing on the terrain exactly as it would be built: floor height, rotation and poles as its placement check gives them (`apartment-placement` for apartments, `lodging-placement` for chalets, guesthouses and hostels). The step bar MUST show "Place the apartment", "Place the chalet", "Place the guesthouse" or "Place the hostel" for the chosen type, the design's name, a **Place** button, **Rotate left** and **Rotate right** buttons, a **Back** button that returns to the accommodation choice, and a **Cancel** button.

#### Scenario: Preview matches the build
- **WHEN** the preview of an apartment stands on a valid 8° slope
- **THEN** its floor is level at the highest terrain point under its footprint and its poles reach down into the ground, as in apartment-placement

#### Scenario: First position
- **WHEN** the player chooses the Small chalet
- **THEN** the preview appears at the terrain point in the centre of the screen and the step bar shows "Place the chalet" with the design's name

### Requirement: Preview follows the mouse

With a mouse, the preview SHALL follow the cursor over the terrain while the cursor is not over UI. A click on the terrain MUST place the apartment when the spot is valid, and MUST do nothing but move the preview there when it is invalid. A drag MUST move the camera, not the preview.

#### Scenario: Follow the cursor
- **WHEN** the player moves the mouse across the terrain during placement
- **THEN** the preview moves with the cursor and its validity updates as it moves

#### Scenario: Click places
- **WHEN** the player clicks the terrain where the spot is valid
- **THEN** the apartment is built there and the tool ends

#### Scenario: Click on an invalid spot
- **WHEN** the player clicks a 20° bank
- **THEN** nothing is built, the preview stays there shown as invalid, and the tool stays in placement

#### Scenario: Drag moves the camera
- **WHEN** the player drags with the mouse on the terrain
- **THEN** the camera moves and nothing is built

### Requirement: Touch moves the preview, Place builds

With touch, a tap on the terrain SHALL move the preview there, and a drag that starts on the preview MUST move it along the terrain. Any other drag MUST move the camera. A tap MUST NOT build; the apartment is built only with the Place button.

#### Scenario: Tap moves
- **WHEN** the player taps a valid spot on the terrain with touch
- **THEN** the preview moves there, is shown as valid, and nothing is built yet

#### Scenario: Drag the preview
- **WHEN** the player starts a touch drag on the preview and moves the finger
- **THEN** the preview follows the finger along the terrain and the camera does not move

#### Scenario: Place with the button
- **WHEN** the preview is on a valid spot and the player taps Place
- **THEN** the apartment is built there and the tool ends

### Requirement: Rotating the preview

Rotate left and Rotate right SHALL turn the preview by 15° around its centre, anticlockwise and clockwise seen from above, and the validity MUST be checked again at once. A new preview MUST start with its front facing downhill.

#### Scenario: Rotate
- **WHEN** the player chooses Rotate right twice
- **THEN** the preview has turned 30° clockwise and its validity reflects the new rotation

#### Scenario: Rotation can fix a placement
- **WHEN** a Large apartment is too uneven along a slope and the player rotates it so its short side runs downhill
- **THEN** the check runs on the rotated footprint and may become valid

### Requirement: Validity feedback

The tool SHALL show at all times whether the current spot is valid, with a colour, an icon and a text, never by colour alone. An invalid preview MUST be tinted with the invalid colour, Place MUST be disabled, and the step bar MUST show the reason: "Ground too steep here.", "Ground too uneven here.", "Outside the map.", "Outside the valley." or "Space taken by another building."

#### Scenario: Valid spot
- **WHEN** the preview stands on a valid spot
- **THEN** it is shown in its own colours, the step bar shows the valid icon with "Good spot for the <type>." (apartment, chalet, guesthouse or hostel) and Place is enabled

#### Scenario: Too steep
- **WHEN** the preview stands where part of the ground is 20° steep
- **THEN** the preview is tinted invalid, the step bar shows the warning icon with "Ground too steep here." and Place is disabled

#### Scenario: Space taken
- **WHEN** the preview overlaps a built apartment
- **THEN** the step bar shows "Space taken by another building." and Place is disabled

#### Scenario: Hostel outside the valley
- **WHEN** a hostel preview stands on the mountain
- **THEN** the step bar shows "Outside the valley." and Place is disabled

### Requirement: Trees to be removed are marked

While the preview is valid, the trees that placing would remove SHALL be marked in the world, and the step bar MUST show how many there are.

#### Scenario: Preview in a forest
- **WHEN** a valid preview stands where 3 trees are under its footprint
- **THEN** those 3 trees are marked and the step bar reads "3 trees removed"

### Requirement: Placing builds the apartment

Placing SHALL build the chosen design at once at the previewed position and rotation: it is added to the game, its build price is charged, it appears in the world on its poles as the preview showed, the marked trees are removed, and the tool ends with the Build button shown again.

#### Scenario: Build
- **WHEN** the player places a Regular Medium apartment on a valid spot
- **THEN** a Regular Medium apartment stands there in the world, the trees under it are gone, and the Build button is shown again

#### Scenario: Build a guesthouse
- **WHEN** the player places a Small guesthouse on a valid valley spot
- **THEN** a Small guesthouse stands there, its build price is taken from the balance and the Build button is shown again

#### Scenario: Built apartment blocks the next
- **WHEN** the player builds an apartment and then tries to place another on the same spot
- **THEN** the second preview is invalid with "Space taken by another building."

### Requirement: Cancel leaves no trace

Cancel during placement SHALL end the tool without building anything. While the tool is active, the preview MUST NOT change the world: no trees are removed, no apartment is added, and later placement checks do not see the preview.

#### Scenario: Cancel in a forest
- **WHEN** the player moves the preview through a forest and then cancels
- **THEN** every tree is still there, no apartment was added, and the Build button is shown again

### Requirement: Mouse, touch and keyboard

Every action in the tool SHALL be reachable by click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed, and every button MUST be at least 44×44 reference pixels. On a keyboard, the submit action MUST place when Place is enabled, Q and E MUST rotate left and right, and the cancel action MUST go back to the design choice from placement and end the tool from the design choice.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds an apartment
- **THEN** they can choose a design, move and rotate the preview, move the camera, place and cancel with taps and drags alone

#### Scenario: Escape during placement
- **WHEN** the player presses Escape during placement
- **THEN** the preview is removed and the design choice is shown again
