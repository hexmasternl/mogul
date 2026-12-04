# ski-school-build-tool Specification

## Purpose

TBD - created by archiving change assets-ski-school. Update Purpose after archive.

## Requirements

### Requirement: Services in the build row

The build row SHALL show a Services option after Accommodation, with an icon and a text label, at least 72 × 72 reference pixels. Choosing it MUST fold the row away and open the service picker.

#### Scenario: Option shown
- **WHEN** the build row is open
- **THEN** it shows Slopes, Lifts, Accommodation and Services from left to right

#### Scenario: Open the picker
- **WHEN** the player chooses Services
- **THEN** the build row folds away, the Build button is hidden and the service picker is shown

### Requirement: Service picker

The service picker SHALL include a card for the ski garden (name, 40 × 20 m, 30 m conveyor) and a card for the ski school (name, 3–10 instructors), each at least 44 × 44 px, next to any other service buildings it offers, and a Cancel button that ends the tool.

#### Scenario: Cards
- **WHEN** the service picker is shown
- **THEN** it includes a Ski garden card and a Ski school card, and a Cancel button

### Requirement: Ski school locked until a garden exists

The Ski school card SHALL be disabled, with the visible caption "Place a ski garden first", while the resort has no ski garden. Choosing it then MUST do nothing. As soon as a ski garden is built, or a game with a ski garden is loaded, the card MUST be enabled.

#### Scenario: No garden yet
- **WHEN** the service picker is shown in a new game
- **THEN** the Ski school card is disabled with the caption "Place a ski garden first" and choosing it starts nothing

#### Scenario: After the first garden
- **WHEN** the player has built a ski garden and opens the service picker
- **THEN** the Ski school card is enabled

### Requirement: Placement preview

Choosing an enabled card SHALL start placement with a preview of the item standing on the terrain exactly as it would be built. The first garden preview MUST stand at the terrain point in the centre of the screen with its conveyor pointing uphill.

#### Scenario: First garden preview
- **WHEN** the player chooses Ski garden on a slope
- **THEN** the preview appears at the screen-centre terrain point with the conveyor running uphill

### Requirement: Placement step bar

During placement the step bar SHALL show "Place the ski garden" or "Place the ski school", the item's name, the number of trees that would be removed, a **Place** button, **Rotate left** and **Rotate right** buttons that turn the preview by 15°, a **Back** button to the picker and a **Cancel** button.

#### Scenario: Step bar content
- **WHEN** the player chooses Ski garden
- **THEN** the step bar reads "Place the ski garden" and shows Place, Rotate left, Rotate right, Back and Cancel

#### Scenario: Rotate
- **WHEN** the player chooses Rotate right
- **THEN** the preview turns 15° clockwise

### Requirement: Moving the preview by mouse and touch

With a mouse the preview SHALL follow the cursor over the terrain, and a click on a valid spot MUST place the item. With touch, a tap MUST move the preview to the tapped point and a drag that starts on the preview MUST move it; taps never place. The Place button MUST place the item with every input.

#### Scenario: Touch tap
- **WHEN** the player taps the terrain during placement on a touch screen
- **THEN** the preview moves to the tapped point and nothing is built

### Requirement: Validity feedback

The preview and the step bar SHALL show at all times whether the spot is valid, by colour, icon and text, and when invalid the reason: "too steep", "too uneven", "outside the map" or "space taken". The Place button MUST be disabled on an invalid spot.

#### Scenario: Too steep garden
- **WHEN** the garden preview is moved onto 35 % ground
- **THEN** the preview turns to the invalid colour, the step bar shows a cross and "too steep", and Place is disabled

### Requirement: Placing and cancelling

Placing SHALL build the item at once: it is added to the game session, appears in the world, the trees under it are removed, and the tool ends with the Build button shown again. Cancel MUST end the tool without building. One item is placed per tool run.

#### Scenario: Place a garden
- **WHEN** the player places a ski garden on a valid spot
- **THEN** the garden appears in the world, the session has one ski garden and the Build button is shown again

#### Scenario: Cancel
- **WHEN** the player chooses Cancel during placement
- **THEN** nothing is built and the Build button is shown again

### Requirement: Keyboard shortcuts

Enter SHALL place when Place is enabled, Q and E MUST rotate left and right, and Escape MUST go back to the picker during placement and end the tool from the picker. Every one of these actions MUST also be reachable by an on-screen button.

#### Scenario: Rotate with E
- **WHEN** the player presses E during placement
- **THEN** the preview turns 15° clockwise

### Requirement: Built ski facilities are saved

Saving a game SHALL store every built ski garden and ski school with its position, rotation and, for a school, its instructor count, and continuing the game MUST restore them in the same places with the same counts. A save made before this change MUST load with no gardens or schools.

#### Scenario: Save and continue
- **WHEN** a game with one ski garden and a ski school with 5 instructors is saved and continued
- **THEN** the garden and the school stand in the same places, the school has 5 instructors and the Ski school card is enabled

#### Scenario: Older save
- **WHEN** a save made before this change is continued
- **THEN** it loads with no ski gardens or ski schools
