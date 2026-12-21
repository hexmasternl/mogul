# hotel-build-tool Specification

## Purpose

TBD - created by archiving change game-play-hotel-build-tool. Update Purpose after archive.

## Requirements

### Requirement: Hotel cards in the accommodation choice

The accommodation choice SHALL list the 6 hotel designs under the heading Hotels, in the order Small, Medium, Large, each Regular first and Luxurious second. Each hotel card MUST be a build card (`build-cards`) with the design's name, its thumbnail, its number of stories, and the guests, footprint and build price of its smallest layout (no sections, Straight). The guests and price MUST read as a starting value: "from 36 guests" and "from Tl <price>". The card MUST also read "Valley only".

#### Scenario: Hotel cards offered
- **WHEN** the accommodation choice is shown in a game where both hotel research items are invented
- **THEN** it shows 6 cards under Hotels: Small Regular, Small Luxurious, Medium Regular, Medium Luxurious, Large Regular and Large Luxurious, in that order

#### Scenario: Small Regular card
- **WHEN** the Small Regular hotel card is shown
- **THEN** it reads 4 stories, "from 36 guests", the footprint of the smallest Small layout, "from Tl <price>" with the smallest layout's build price, and "Valley only"

### Requirement: Hotel cards follow research

A Regular hotel card SHALL be locked until the research project **Hotels** is invented, and a Luxurious hotel card until **Luxury hotels** is invented, as `research-locks` describes. A locked card MUST show the lock icon, "Requires research: Hotels" or "Requires research: Luxury hotels", and an Open Research button. Choosing the body of a locked card MUST NOT start placement.

#### Scenario: New game
- **WHEN** the accommodation choice is shown in a new game
- **THEN** all 6 hotel cards are shown, the Regular ones with "Requires research: Hotels" and the Luxurious ones with "Requires research: Luxury hotels"

#### Scenario: Locked card does nothing
- **WHEN** the player taps the body of the locked Medium Regular card
- **THEN** no placement starts and the accommodation choice stays open

#### Scenario: Unlocked while open
- **WHEN** the accommodation choice is open and Hotels is invented
- **THEN** the three Regular hotel cards lose their lock and can be chosen, and the Luxurious cards stay locked

### Requirement: Hotel preview starts small and facing downhill

Choosing an unlocked hotel card SHALL start placement with a preview of that design in its smallest layout: Straight, no sections on either wing. The preview appears at the terrain point in the centre of the screen with its front facing downhill. The preview MUST stand on the terrain exactly as `hotel-placement` would build it: floor height and plinth included. The step bar MUST show "Place the hotel" with the design's name.

#### Scenario: Start placement
- **WHEN** the player chooses the unlocked Small Regular card
- **THEN** a Straight Small Regular hotel with no sections stands at the centre of the screen, its front facing downhill, and the step bar shows "Place the hotel" and "Small Regular hotel"

### Requirement: Moving and rotating the hotel preview

The hotel preview SHALL move and rotate as the accommodation preview does in `apartment-build-tool`: with a mouse it follows the cursor over the terrain and a click on a valid spot places; with touch a tap moves it, a drag that starts on the preview moves it, and only Place builds; Rotate left and Rotate right turn it by 15° around the entrance block, and the spot is checked again at once.

#### Scenario: Touch tap moves the hotel
- **WHEN** the player taps a valid valley spot with touch during hotel placement
- **THEN** the preview moves there, is shown as valid, and nothing is built yet

#### Scenario: Rotate the hotel
- **WHEN** the player chooses Rotate right twice
- **THEN** the hotel preview has turned 30° clockwise around its entrance block and its validity reflects the new rotation

### Requirement: Editing the layout during placement

During hotel placement the step bar SHALL offer a Shape control that switches between Straight and Angled, and, for each wing, a remove section (−) and an add section (+) button, with the wing's number of sections between them. Each change MUST update the preview, the validity, the rooms, the guests and the price at once, as `hotel-layout` describes. The + button of a wing MUST be disabled when that wing has the size's section limit, and its − button when the wing has no sections. Changing the layout MUST keep the entrance block where it is.

#### Scenario: Widen the right wing
- **WHEN** the player taps + on the right wing of a Small hotel preview with no sections, twice
- **THEN** the right wing shows 2 sections, the left wing 0, the entrance block has not moved, and the step bar reads 42 rooms and 84 guests

#### Scenario: Limit reached
- **WHEN** a Small hotel preview has 4 sections on its left wing
- **THEN** the left wing's + button is disabled and its − button is enabled

#### Scenario: Switch to Angled
- **WHEN** the player switches the Shape control of a hotel preview with 2 sections on each wing from Straight to Angled
- **THEN** the preview bends 30° at the entrance block, the rooms stay the same and the spot is checked again

#### Scenario: Wider hotel becomes invalid
- **WHEN** the player adds a section that pushes the end of a wing onto ground steeper than 5°
- **THEN** the preview is shown as invalid with "Ground too steep here." and Place is disabled

### Requirement: Hotel validity feedback

The hotel tool SHALL show at all times whether the current spot is valid, with a colour, an icon and a text, never by colour alone. An invalid preview MUST be tinted with the invalid colour, Place MUST be disabled, and the step bar MUST show the reason: "Ground too steep here.", "Ground too uneven here.", "Outside the map.", "Outside the valley." or "Space taken by another building.". A valid spot MUST read "Good spot for the hotel.". While the spot is valid, the trees that placing would remove MUST be marked in the world and counted in the step bar.

#### Scenario: Hotel on the mountain
- **WHEN** a hotel preview stands with one end cap on the apron
- **THEN** the step bar shows the warning icon with "Outside the valley." and Place is disabled

#### Scenario: Hotel over an apartment
- **WHEN** a hotel preview's wing overlaps a built apartment
- **THEN** the step bar shows "Space taken by another building." and Place is disabled

#### Scenario: Valid in a forest
- **WHEN** a valid hotel preview stands where 7 trees are under its footprint
- **THEN** those 7 trees are marked, the step bar reads "Good spot for the hotel." and "7 trees removed", and Place is enabled

### Requirement: Placing builds the hotel

Place SHALL check the spot again and, when it is valid and the balance covers the price, build the hotel at once: with its design, shape, sections per wing, position and rotation as previewed, its rooms and guests as `hotel-layout` gives them, its price charged, and the marked trees removed. The hotel MUST appear in the world as the preview showed it, and the tool ends with the Build button shown again. When the spot is no longer valid or the balance is too low, nothing MUST be built or charged and the reason MUST be shown.

#### Scenario: Build an Angled hotel
- **WHEN** the player places a valid Angled Medium Luxurious hotel with 1 section on the left and 3 on the right
- **THEN** that hotel stands there in the world with 1 and 3 sections, bent at its entrance block, with 7 × 22 = 154 rooms and 308 guests, its price is taken from the balance and the Build button is shown again

#### Scenario: Not enough money
- **WHEN** the player taps Place while the balance is lower than the shown price
- **THEN** nothing is built, nothing is charged and the step bar shows that the money is short

### Requirement: Cancel leaves no hotel

Cancel during hotel placement SHALL go back to the accommodation choice without building anything, and Cancel in the choice ends the tool. While the tool is active the preview MUST NOT change the world: no trees are removed, no hotel is added, and later placement checks do not see the preview.

#### Scenario: Cancel after widening
- **WHEN** the player widens a hotel preview in a forest and then cancels
- **THEN** every tree is still there, no hotel was added, and the accommodation choice is shown again

### Requirement: Built hotels keep their layout

A built hotel SHALL keep its design, shape, sections per wing, position and rotation for as long as it stands, through saving and loading. It MUST be drawn in the world from those values every time the game is shown or loaded. A saved hotel without a layout (from a save made before this rule) MUST load as Straight, with rotation 0° and the sections that give its saved room count split as evenly as possible over the wings, the extra section on the right; its saved room count MUST be kept.

#### Scenario: Save and load
- **WHEN** the player builds an Angled Large Regular hotel with 2 sections on the left and 5 on the right, rotated 45°, then saves and loads
- **THEN** the hotel stands in the same place, rotated 45°, Angled, with 2 and 5 sections and the same rooms

#### Scenario: Old save
- **WHEN** a save from before this rule holds a Small Regular hotel with 42 rooms and no layout
- **THEN** it loads as a Straight Small Regular hotel with 1 section on the left and 1 on the right, rotation 0°, and 42 rooms

### Requirement: Hotel tool works by mouse, touch and keyboard

Every action in the hotel tool, choosing a card, moving, rotating, the Shape control, the wing buttons, Place and Cancel, SHALL be reachable by a click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed. Every button MUST be at least 44×44 reference pixels. On a keyboard, Q and E MUST rotate left and right, the submit action MUST place when Place is enabled, and the cancel action MUST go back from placement to the accommodation choice.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a hotel
- **THEN** they can choose a hotel, move it, rotate it, change its shape and wings, move the camera, place and cancel with taps and drags alone

#### Scenario: Step bar fits
- **WHEN** hotel placement is shown at 1280 × 720, 1440 × 900 and 1920 × 1080
- **THEN** every step bar control is visible, none overlaps another, and each is at least 44×44 reference pixels
