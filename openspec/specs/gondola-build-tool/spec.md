# gondola-build-tool Specification

## Purpose

TBD - created by archiving change game-play-gondola-lift. Update Purpose after archive.

## Requirements

### Requirement: Start from the lift type choice

Choosing Gondola 8 or Gondola 10 in the lift type choice SHALL start the gondola build tool at step 1 for that type. The tool has three steps in this order: **base station**, **towers** (with the optional mid-station), **end station**.

#### Scenario: Pick a gondola
- **WHEN** the player chooses Lifts in the build menu and then Gondola 10
- **THEN** the gondola build tool starts at step 1 for a Gondola 10

### Requirement: Step 1 places the base station

In step 1 the tool SHALL show a preview of the base station on the terrain and whether the spot is valid, with the reason if it is not: ground too steep to level for the station (`lift-station-levelling`), a levelling or footprint that touches something it may not, a building in the way, or outside the play area. When the station needs levelling, the preview MUST show its levelled area and blend band. The step bar MUST show "Place the base station", a **Confirm** button that is disabled while the spot is invalid, and a **Cancel** button. The station preview MUST turn to face a direction the player chooses with a rotate control.

#### Scenario: Levelled base spot
- **WHEN** the base station preview stands on ground steeper than its station allows, and levelling it stays within the limits
- **THEN** the preview is shown as valid with its levelled area and blend band, and Confirm is enabled

#### Scenario: Invalid base spot
- **WHEN** the base station preview stands where levelling would need more than 8 m of cut or fill
- **THEN** the preview is marked invalid with "Ground too steep to level for the base station.", and Confirm is disabled

### Requirement: Step 2 places the towers

After the base station is confirmed, step 2 SHALL let the player place towers one by one up the line. The first tower sets the line's direction from the base station; every later tower MUST be placed further along that straight line, with its position projected onto it. For each tower preview, the game MUST choose its height (8–40 m) and head type so the cabins clear the ground, and show the span from the previous support, the gradient and the height.

#### Scenario: Tower placed
- **WHEN** the player places a tower preview 250 m from the base station on open ground and confirms it
- **THEN** the tower stays on the line with its chosen height, and the next preview continues along the same line

#### Scenario: Span too long
- **WHEN** the player places a tower preview 460 m from the previous support
- **THEN** the preview is marked invalid with "Gap 460 m, max 400 m.", and Confirm tower is disabled

### Requirement: Tower step controls

The step bar in step 2 SHALL show "Place the towers", a **Confirm tower** button, an **Undo tower** button, a **Mid-station here** button, a **Next: end station** button, a **Back** button and a **Cancel** button. The player MUST be able to move the camera freely between placements.

#### Scenario: Undo
- **WHEN** the player chooses Undo tower after placing three towers
- **THEN** the third tower is removed and the preview continues from the second

### Requirement: Optional mid-station

In step 2, **Mid-station here** SHALL place a mid-station preview at the current point on the line instead of a tower, with the same checks as a station spot plus the section limits: each section between two stations 300 to 3,500 m. A line MUST have at most one mid-station; once it is placed the button MUST be disabled until it is undone. Towers then continue on the same straight line beyond it.

#### Scenario: Mid-station
- **WHEN** the player chooses Mid-station here 1,800 m from the base station on suitable ground
- **THEN** a mid-station preview stands on the line there and the Mid-station here button is disabled

#### Scenario: Section too short
- **WHEN** the player chooses Mid-station here 200 m from the base station
- **THEN** the mid-station preview is marked invalid with "Too close to the base station: 200 m, min 300 m."

### Requirement: Step 3 places the end station

Step 3 SHALL show the end station preview on the same straight line beyond the last support, and check the whole line live: spans, gradient, cabin clearance, section and total lengths, obstacles, trees and crossings. Every problem MUST be shown with its reason and its place marked on the line. The step bar MUST show "Place the end station", **Confirm**, which is disabled while the line is invalid, **Back** to step 2 and **Cancel**.

#### Scenario: Problem shown with reason
- **WHEN** the line between the last tower and the end station preview would cross a hotel
- **THEN** the line is invalid with "A building is in the way.", the hotel is marked, and Confirm is disabled

### Requirement: Fill in towers

When spans are too long or cabins come too close to the ground in step 3, a **Fill in towers** button SHALL add the fewest towers that fix it, if any placement can.

#### Scenario: Fill in towers
- **WHEN** the end station preview leaves a 620 m last span and the player chooses Fill in towers
- **THEN** the game adds one or more towers in that span so no span is longer than 400 m and the cabins clear the ground

### Requirement: Live figures and price

From step 2 on, the step bar SHALL show the line's total length, the length of each section, vertical rise, steepest gradient, number of towers, whether it has a mid-station, capacity and the total price with its parts (stations, line, clearing, and Terrain work when any station is levelled), updated whenever the preview changes and readable without hovering. The mid-station and end station MUST be levelled by the same rules as the base station, and the line checks MUST read the levelled ground.

#### Scenario: Price grows with a mid-station
- **WHEN** the player adds a mid-station to a previewed line on ground that needs no levelling
- **THEN** the shown price rises by the type's price per station

#### Scenario: Levelled end station
- **WHEN** the end station preview stands on ground steeper than its station allows, and levelling it stays within the limits
- **THEN** its levelled area is shown and the step bar shows a Terrain work part included in the total

### Requirement: Confirm builds the gondola

Confirming a valid line in step 3 SHALL build the gondola at once: the price is taken from the balance, every planned station levelling is applied, the stations, towers, cable and cabins appear, the trees in the corridor and the levelled areas are removed, the gondola is registered with its stations connected to the slope start and end zones they lie in, it starts running, and the tool ends. Confirm MUST be disabled when the balance does not cover the price, with the reason shown.

#### Scenario: Build
- **WHEN** the player confirms a valid Gondola 8 line with a mid-station
- **THEN** the gondola appears with the previewed stations and towers, cabins run through all three stations, and the Build button is shown again

#### Scenario: Build with levelled stations
- **WHEN** the player confirms a valid line whose base and end stations show a levelling
- **THEN** the ground under both stations and their aprons is levelled as previewed and the balance drops by the shown total

### Requirement: Back and Cancel

**Back** in step 2 SHALL return to step 1 with the base station preview where it was and all towers removed; **Back** in step 3 SHALL return to step 2 with the placed towers and mid-station kept. **Cancel** in any step MUST end the tool with nothing built, the balance unchanged and the world exactly as before.

#### Scenario: Back from the end station
- **WHEN** the player chooses Back in step 3 after placing five towers
- **THEN** the tool is in step 2 with the five towers still placed

### Requirement: Previews are not part of the world

While the tool is active, previews SHALL NOT change the world: no trees are removed, no lift is registered, and other lifts' checks do not see the preview.

#### Scenario: Cancel leaves no trace
- **WHEN** the player places a base station, three towers and an end station preview through a forest and then cancels
- **THEN** every tree is still there and no gondola exists

### Requirement: Feedback never by colour alone

Every valid or invalid state in the tool SHALL be shown with a colour, an icon and a text. Invalid parts of the preview MUST be tinted with the invalid colour and marked with the warning icon, and the reason MUST be readable in the step bar without hovering.

#### Scenario: Colour-blind reading
- **WHEN** a tower preview is invalid
- **THEN** the step bar shows the warning icon and the reason text next to the disabled Confirm tower button

### Requirement: Mouse, touch and keyboard

Every action in the tool SHALL be reachable by click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed. Buttons MUST be at least 44×44 reference pixels. Station and tower previews MUST be placed by tapping or dragging on the terrain and confirmed with a button, not by cursor position alone. On a keyboard, the submit action MUST press the step's Confirm button when it is enabled, and the cancel action MUST go Back in steps 2 and 3 and Cancel in step 1.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a gondola with a mid-station
- **THEN** they can choose the type, place the base station, towers, mid-station and end station, move the camera, fill in towers, confirm and cancel with taps and drags alone

### Requirement: Built gondolas are saved

Every built gondola SHALL be saved with the inputs it was built from (type, stations, mid-station, towers), its running state, set line speed, cabin colour, condition, and the riders in its cabins, and restored on load in the same state.

#### Scenario: Round trip
- **WHEN** a game with a running Gondola 10 with a mid-station, set to 4.5 m/s and the third cabin colour, is saved and loaded
- **THEN** the gondola has the same stations, towers, speed, colour and cabin positions
