# Spec Delta

## ADDED Requirements

### Requirement: Leisure in the build row

The build row SHALL show a Leisure option directly after Services, with an icon and the label "Leisure", at the same size and spacing as the other options (at least 72×72 reference pixels, at least 8 reference pixels apart). Choosing it MUST fold the row away, hide the Build button and start the leisure build tool.

#### Scenario: Option shown
- **WHEN** the player opens the build row
- **THEN** it shows a Leisure option with its icon and label directly after Services

#### Scenario: Start the tool
- **WHEN** the player chooses Leisure
- **THEN** the row folds away, the Build button is hidden and the leisure building choice is shown

### Requirement: Choose a leisure building

The tool SHALL first show every design in the leisure catalogue as a card with its name, footprint, capacity, opening hours, build price and "Valley only", plus a Cancel button. Where the game locks buildable items behind research, a locked design MUST show "Requires research: …" and cannot be chosen. Choosing an available card MUST start placement of that design; Cancel MUST end the tool.

#### Scenario: Both designs offered
- **WHEN** the leisure building choice is shown
- **THEN** it has a card for Spa & wellness and one for Ice rink, in that order

#### Scenario: Card content
- **WHEN** the Ice rink card is shown
- **THEN** it shows "Ice rink", 36 × 22 m, 60 skaters, open 10:00–21:00, its build price and "Valley only"

### Requirement: Placement preview

During placement the tool SHALL show a preview of the chosen design with its plinth, standing where the placement check puts it. The preview MUST NOT count as a built building, remove trees or receive snow changes. It first stands at the terrain point in the centre of the screen. The step bar MUST show the build price.

#### Scenario: Preview matches the check
- **WHEN** the Spa & wellness preview stands on uneven valley ground
- **THEN** its floor is at the floor height the placement check gives and the step bar shows its price

### Requirement: Moving and rotating the preview

The preview SHALL move and rotate as in the service build tool. With a mouse, it follows the cursor and a click places on a valid spot. With touch, a tap moves the preview, a drag that starts on the preview moves it, any other drag is left to the camera, and a tap never places. Rotate left and Rotate right buttons turn it by 15°.

#### Scenario: Touch tap never places
- **WHEN** a touch player taps a valid spot
- **THEN** the preview moves there and nothing is built

#### Scenario: Rotate
- **WHEN** the player presses Rotate right twice
- **THEN** the preview has turned 30° and the placement is checked again

### Requirement: Validity and affordability feedback

The step bar SHALL show at all times whether the current spot is valid and, if not, the reason ("outside the map", "outside the valley", "too steep", "too uneven", "space taken") by colour, icon and text, never by colour alone. It MUST also show when the resort cannot pay the price. The preview MUST be tinted with the invalid colour on an invalid spot, and the trees the building would remove MUST be marked. Place MUST be disabled on an invalid spot or when the price cannot be paid.

#### Scenario: Spa on the mountain
- **WHEN** the Spa & wellness preview is moved onto the mountain
- **THEN** the step bar shows "outside the valley" with the invalid icon, the preview is tinted and Place is disabled

#### Scenario: Not enough money
- **GIVEN** a balance of Tl 400,000
- **WHEN** the Ice rink preview stands on a valid spot
- **THEN** the step bar says the resort cannot pay Tl 600,000 and Place is disabled

### Requirement: Placing builds the leisure building

Placing on a valid spot SHALL charge the build price, add the building to the game session with its design, position, rotation, floor height, build date and default entry fee, remove the trees under it, show it in the world and end the tool, bringing back the Build button. An invalid placement MUST change nothing.

#### Scenario: Build an ice rink
- **GIVEN** a balance of Tl 1,000,000
- **WHEN** the player places an Ice rink on a valid spot
- **THEN** the session holds one Ice rink with an entry fee of Tl 8, the balance is Tl 400,000 and the Build button is back

### Requirement: Back and Cancel leave no trace

Back SHALL return from placement to the building choice, and Cancel SHALL end the tool. Neither MUST build anything, charge anything, remove any tree or leave a preview or tree mark in the world.

#### Scenario: Cancel in a forest
- **WHEN** the player moves the preview into a forest and presses Cancel
- **THEN** every tree is still there, the balance is unchanged, no preview remains and the Build button is back

### Requirement: Mouse, touch and keyboard

Every action of the tool SHALL be reachable by on-screen buttons at least 44×44 reference pixels, with nothing needing hover or right-click. Keyboard shortcuts are optional extras: Enter places, Q and E rotate left and right, Escape goes back from placement to the building choice and ends the tool from there.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a Spa & wellness
- **THEN** they can choose it, move it, rotate it, place it and cancel with taps and drags alone

### Requirement: Built leisure buildings are saved

A save SHALL contain every built leisure building with its design, position, rotation, floor height, build date and entry fee. Continuing the saved game MUST show the same buildings with the same fees, and saving it again MUST give the same content. A save from before leisure buildings existed MUST load with none.

#### Scenario: Save and continue
- **WHEN** a game with a Spa & wellness at Tl 30 and an Ice rink at Tl 8 is saved and continued
- **THEN** both stand at the same place with the same entry fees

#### Scenario: Older save
- **WHEN** a save from the previous format version is continued
- **THEN** it loads with no leisure buildings
