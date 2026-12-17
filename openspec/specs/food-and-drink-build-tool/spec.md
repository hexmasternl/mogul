# food-and-drink-build-tool Specification

## Purpose

TBD - created by archiving change game-play-food-drink-catalogue-expansion. Update Purpose after archive.

## Requirements

### Requirement: Food & drink in the build row

The build row SHALL show a Food & drink option after Services, with an icon and the label "Food & drink", at the same size and spacing as the other options (at least 72×72 reference pixels, at least 8 reference pixels apart). Choosing it MUST fold the row away, hide the Build button and show the food and drink picker.

#### Scenario: Option shown
- **WHEN** the player opens the build row
- **THEN** a Food & drink option with icon and label follows the Services option

#### Scenario: Start the tool
- **WHEN** the player chooses Food & drink
- **THEN** the row folds away, the Build button is hidden and the food and drink picker is shown

### Requirement: Grouped picker with build cards

The picker SHALL show three groups, Restaurants, Bars & clubs and Mountain, each selectable by a tab of at least 44×44 reference pixels, and a build card for each buildable design in the chosen group, in catalogue order. A card MUST show the design's name, thumbnail, size, seats (indoor and terrace), opening hours, build price and placement rule in text: "Valley only", "Anywhere on the map" or "Next to a slope that runs to the valley". Legacy designs MUST NOT have a card. A design that is not yet researched MUST show its research lock and MUST NOT start placement. The picker MUST have a Cancel button.

#### Scenario: Slopeside card explains its rule
- **WHEN** the player opens the Mountain group
- **THEN** the Mountain Party Alm card shows "Next to a slope that runs to the valley" as text on the card, without hover

#### Scenario: Locked design
- **GIVEN** a game where Fine dining is not invented
- **WHEN** the player taps the Steakhouse Grill card
- **THEN** no placement starts and the card shows "Requires research: Fine dining"

### Requirement: Placement preview with Confirm and Cancel

Choosing a card SHALL show a preview of the design on the terrain, resting as it would be built (on its plinth or its poles), which the player moves by mouse or by dragging with touch, and turns with on-screen Rotate left and Rotate right buttons. The preview MUST show whether the placement is valid and, when invalid, the reason. It MUST show the price including clearing, whether the player can afford it, and the trees that would be removed. For a slopeside design it MUST highlight the party slopes the position would use. Placement MUST only happen on an explicit Place (Confirm) button; a tap on the terrain only moves the preview. Back MUST return to the picker and Cancel MUST end the tool, both leaving no trace. Every button MUST be at least 44×44 reference pixels.

#### Scenario: Touch-only build
- **WHEN** a player using only touch picks the Pizzeria, drags the preview to flat valley ground, taps Rotate left and taps Place
- **THEN** the Pizzeria is built there, turned, and its build price is taken from the balance

#### Scenario: Tap never places
- **WHEN** the player taps the terrain while a valid preview is shown
- **THEN** the preview moves to the tap and nothing is built

#### Scenario: Invalid slopeside preview
- **WHEN** the player moves a Snow Lounge preview away from every slope
- **THEN** the preview shows invalid with the reason "no slope to the valley nearby" and Place is disabled

#### Scenario: Cancel leaves no trace
- **WHEN** the player cancels a preview standing in a forest
- **THEN** every tree is still there and the balance is unchanged

### Requirement: Keyboard shortcuts are optional extras

The tool SHALL accept Enter for Place, Q and E for rotating and Escape for Back then Cancel, and every one of these actions MUST also be reachable through an on-screen button.

#### Scenario: Escape twice
- **WHEN** the player presses Escape twice during a preview
- **THEN** the first press returns to the picker and the second ends the tool

### Requirement: Building charges and records the venue

Placing SHALL charge the design's build price plus clearing, remove the marked trees, record the build date and add the venue with its design, position, rotation and floor height. Placing MUST be refused when the balance cannot cover the price, as for other buildings.

#### Scenario: Charged on Place
- **GIVEN** a balance of Tl 500,000
- **WHEN** the player places a Village Pub priced at Tl 120,000 with no trees to clear
- **THEN** the balance is Tl 380,000 and the pub stands with today's build date

#### Scenario: Too little money
- **GIVEN** a balance of Tl 100,000
- **WHEN** the player tries to place a Nightclub priced at Tl 800,000
- **THEN** nothing is built and the balance is unchanged

### Requirement: Built venues are saved

Built venues SHALL be saved and loaded with their design, position, rotation, floor height and build date, so that a save, load and save again gives identical venue data.

#### Scenario: Round trip
- **WHEN** a game with a Snow Lounge and a Pizzeria is saved and loaded
- **THEN** both stand at the same place and turn, with the same build dates
