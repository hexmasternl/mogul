# service-build-tool Specification

## Purpose

Defines how the player builds a service building: choosing Services in the build row, picking one of the three buildings, moving and rotating a preview over the terrain, seeing whether the spot is valid and why, and placing or cancelling by mouse, touch or keyboard. Also defines what a built service building leaves in the game: the building with its parked vehicles, kept in the session and in saves.

## Requirements

### Requirement: Services in the build row

The build row SHALL show a Services option after Accommodation, with an icon and the label "Services", at the same size and spacing as the other options (at least 72×72 reference pixels, at least 8 reference pixels apart). Choosing it MUST fold the row away, hide the Build button and start the service build tool.

#### Scenario: Option shown
- **WHEN** the player opens the build row in a new game
- **THEN** it shows Slopes, Lifts, Accommodation and Services from left to right, each with an icon and its label

#### Scenario: Start the tool
- **WHEN** the player chooses Services
- **THEN** the row folds away, the Build button is hidden and the service building choice is shown

### Requirement: Choose one of the service buildings

The tool SHALL first show every building in the service building catalogue as a card with its name, footprint, included vehicles and where it may stand, plus a Cancel button. The same picker MAY also show cards for other service items, such as the ski garden and ski school; there is one Services picker. Choosing a card MUST start placement of that building; Cancel MUST end the tool.

#### Scenario: All buildings offered
- **WHEN** the building choice is shown
- **THEN** it has a card for the Maintenance garage, the Rescue station and the Medical centre, in that order

#### Scenario: Card content
- **WHEN** the Rescue station card is shown
- **THEN** it shows "Rescue station", 12 × 16 m, "1 snowmobile, 1 snowmobile with rescue sled" and that it may stand anywhere on the map

#### Scenario: No vehicles
- **WHEN** the Medical centre card is shown
- **THEN** it shows that no vehicles are included and that it stands in the valley only

### Requirement: Placement preview on the terrain

During placement the tool SHALL show a preview of the chosen building, with its plinth and its included vehicles parked on the forecourt, standing where the placement check puts it. The preview MUST not count as a built building, remove trees or receive snow changes. It first stands at the terrain point in the centre of the screen.

#### Scenario: Preview matches the check
- **WHEN** the preview of a Maintenance garage stands on uneven ground
- **THEN** its floor is at the floor height the placement check gives and two piste groomers stand on its forecourt

### Requirement: Moving the preview with mouse and touch

With a mouse, the preview SHALL follow the cursor over the terrain, and a click (press and release within the tap distance) MUST place the building when the spot is valid and only move the preview when it is not. A mouse drag MUST be left to the camera. With touch, a tap MUST move the preview to the tapped point, a drag that starts on the preview MUST move it, any other drag MUST be left to the camera, and a tap MUST never place.

#### Scenario: Mouse click places
- **WHEN** the mouse preview stands on a valid spot and the player clicks there
- **THEN** the building is built there

#### Scenario: Touch tap never places
- **WHEN** a touch player taps a valid spot
- **THEN** the preview moves there and nothing is built

### Requirement: Rotating the preview

The step bar SHALL have Rotate left and Rotate right buttons that turn the preview by 15° around its centre. The first preview MUST face its forecourt downhill, rounded to 15°.

#### Scenario: Rotate twice
- **WHEN** the player presses Rotate right twice
- **THEN** the preview has turned 30° and the placement is checked again

### Requirement: Validity feedback

The step bar SHALL show at all times whether the current spot is valid and, if not, the reason ("outside the map", "outside the valley", "too steep", "too uneven", "space taken") by colour, icon and text, never by colour alone. The preview MUST be tinted with the invalid colour on an invalid spot. The Place button MUST be disabled on an invalid spot.

#### Scenario: Medical centre on the mountain
- **WHEN** the Medical centre preview is moved onto the mountain
- **THEN** the step bar shows "outside the valley" with the invalid icon, the preview is tinted and Place is disabled

### Requirement: Trees to be removed are marked

The preview SHALL mark the trees that building at the current spot would remove.

#### Scenario: Trees marked
- **WHEN** the preview stands where 3 trees lie inside its footprint
- **THEN** those 3 trees are marked and no others

### Requirement: Placing builds the building and its vehicles

Placing on a valid spot SHALL add the building to the game session with its design, position, rotation and floor height, add its included vehicles parked at their spots, remove the trees under it, show the building and its vehicles in the world and end the tool, bringing back the Build button. An invalid placement MUST change nothing.

#### Scenario: Maintenance garage with groomers
- **WHEN** the player places a Maintenance garage on a valid spot
- **THEN** the session holds one Maintenance garage with 2 piste groomers, both groomers stand parked on its forecourt in the world, and the Build button is back

#### Scenario: Rescue station with snowmobiles
- **WHEN** the player places a Rescue station on a valid spot
- **THEN** the session holds one Rescue station with 1 snowmobile and 1 snowmobile with rescue sled, both parked on its forecourt

#### Scenario: Medical centre without vehicles
- **WHEN** the player places a Medical centre on a valid spot in the valley
- **THEN** the session holds one Medical centre with no vehicles

### Requirement: Back and Cancel leave no trace

Back SHALL return from placement to the building choice, and Cancel SHALL end the tool. Neither MUST build anything, remove any tree or leave a preview or tree mark in the world.

#### Scenario: Cancel in a forest
- **WHEN** the player moves the preview into a forest and presses Cancel
- **THEN** every tree is still there, no preview remains and the Build button is back

### Requirement: Mouse, touch and keyboard

Every action of the tool SHALL be reachable by on-screen buttons at least 44×44 reference pixels, with nothing needing hover or right-click. Keyboard shortcuts are optional extras: Enter places, Q and E rotate left and right, Escape goes back from placement to the building choice and ends the tool from there.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a Rescue station
- **THEN** they can choose it, move it, rotate it, place it and cancel with taps and drags alone

#### Scenario: Escape twice
- **WHEN** the player presses Escape during placement and again at the building choice
- **THEN** the tool first returns to the building choice and then ends

### Requirement: Built service buildings are saved

A save SHALL contain every built service building with its design, position, rotation and floor height, and its vehicles with their kind. Continuing the saved game MUST show the same buildings with the same vehicles parked at them, and saving it again MUST give the same content.

#### Scenario: Save and continue
- **WHEN** a game with a Maintenance garage and a Rescue station is saved and continued
- **THEN** both buildings stand at the same place with 2 piste groomers and with a snowmobile and a snowmobile with rescue sled parked at them
