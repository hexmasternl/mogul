# chair-lift-build-tool Specification

## Purpose

TBD - created by archiving change game-play-chairlift-build-and-lift-picker. Update Purpose after archive.

## Requirements

### Requirement: Start from the lift type choice

Choosing an unlocked Double, Triple or Quad chairlift, or Detachable Quad, Six or Eight, in the lift type choice SHALL start the chairlift build tool at step 1 for that type. The tool has three steps in this order: **base station**, **towers**, **end station**. A build command for a type whose research is not invented MUST be refused.

#### Scenario: Pick a chairlift
- **WHEN** the player chooses Lifts in the build menu and then the Double chairlift
- **THEN** the chairlift build tool starts at step 1 for a Double chairlift

#### Scenario: Locked type refused
- **WHEN** a build command for a Quad chairlift arrives while `research.lifts.quad-chair` is not invented
- **THEN** nothing is built and nothing is charged

### Requirement: Limits of the chosen type

Every check in the chairlift build tool SHALL use the limits of the chosen type from its catalogue: for a fixed-grip chairlift a length of 300 to 2,000 m and a longest span of 250 m, for a detachable chairlift a length of 800 to 3,000 m and a longest span of 300 m, and for both a steepest gradient of 45°.

#### Scenario: Fixed-grip length
- **WHEN** a Quad chairlift line is 2,100 m long
- **THEN** the line is invalid with "Too long: 2,100 m, max 2,000 m."

#### Scenario: Detachable length
- **WHEN** a Detachable Quad line is 2,100 m long and meets every other limit
- **THEN** the line is valid

### Requirement: Step 1 places the base station

In step 1 the tool SHALL show a preview of the base (drive) station on the terrain and whether the spot is valid, with the reason if it is not: ground too steep or uneven for the station, a building or another lift in the way, or outside the play area. The step bar MUST show "Place the base station", a **Confirm** button that is disabled while the spot is invalid, and a **Cancel** button. The station preview MUST turn to face a direction the player chooses with a rotate control.

#### Scenario: Invalid base spot
- **WHEN** the base station preview stands on ground steeper than its station allows
- **THEN** the preview is marked invalid with the reason, and Confirm is disabled

#### Scenario: Valid base spot
- **WHEN** the player taps flat open ground in step 1
- **THEN** the base station preview moves there, is shown as valid, and Confirm is enabled

### Requirement: Step 2 places the towers

After the base station is confirmed, step 2 SHALL let the player place towers one by one up the line. The first tower sets the line's direction from the base station; every later tower MUST be placed further along that straight line, with its position projected onto it. For each tower preview the game MUST choose its height and its head (support or compression) so every chair seat clears the ground outside the stations, and show the span from the previous support, the gradient and the height.

#### Scenario: Tower placed
- **WHEN** the player places a tower preview 150 m from the base station of a Double chairlift on open ground and confirms it
- **THEN** the tower stays on the line with its chosen height and head, and the next preview continues along the same line

### Requirement: Span limit per tower

A tower preview whose span from the previous support exceeds the type's longest span SHALL be marked invalid with the span and its maximum, and **Confirm tower** MUST be disabled while it is.

#### Scenario: Span too long
- **WHEN** the player places a tower preview of a Triple chairlift 280 m from the previous support
- **THEN** the preview is marked invalid with "Gap 280 m, max 250 m.", and Confirm tower is disabled

#### Scenario: Detachable span
- **WHEN** the player places a tower preview of a Detachable Quad 280 m from the previous support on open ground
- **THEN** the preview is valid

### Requirement: Tower step controls

The step bar in step 2 SHALL show "Place the towers", a **Confirm tower** button, an **Undo tower** button, a **Next: end station** button, a **Back** button and a **Cancel** button. The player MUST be able to move the camera freely between placements.

#### Scenario: Undo
- **WHEN** the player chooses Undo tower after placing three towers
- **THEN** the third tower is removed and the preview continues from the second

### Requirement: Step 3 places the end station

Step 3 SHALL show the end (return) station preview on the same straight line beyond the last support, and check the whole line live: length between the bullwheels, spans, steepest gradient, chair clearance, obstacles, trees, other lifts and the play area. Every problem MUST be shown with its reason and its place marked on the line. The step bar MUST show "Place the end station", **Confirm**, which is disabled while the line is invalid, **Back** to step 2 and **Cancel**.

#### Scenario: Line too short
- **WHEN** the end station preview of a Detachable Six stands 600 m from the base station
- **THEN** the line is invalid with "Too short: 600 m, min 800 m.", and Confirm is disabled

#### Scenario: Line too steep
- **WHEN** a part of the line between two supports is steeper than 45°
- **THEN** the line is invalid with the steepest gradient and its maximum, the part is marked, and Confirm is disabled

#### Scenario: Building in the way
- **WHEN** the line between the last tower and the end station preview would cross a hotel
- **THEN** the line is invalid with "A building is in the way.", the hotel is marked, and Confirm is disabled

### Requirement: Fill in towers

When spans are too long or chairs come too close to the ground in step 3, a **Fill in towers** button SHALL add the fewest towers that fix it, if any placement can.

#### Scenario: Fill in towers
- **WHEN** the end station preview of a Double chairlift leaves a 400 m last span and the player chooses Fill in towers
- **THEN** the game adds one or more towers in that span so no span is longer than 250 m and every chair seat clears the ground

### Requirement: Live figures and price

From step 2 on, the step bar SHALL show the line's length, vertical rise, steepest gradient, number of towers, number of chairs, capacity at full speed, ride time and the total price with its parts (stations, line, clearing), updated whenever the preview changes and readable without hovering.

#### Scenario: Price follows the length
- **WHEN** the player moves the end station preview 100 m further up a clear line
- **THEN** the shown length grows by about 100 m and the price by about 100 times the type's price per metre

### Requirement: Confirm builds the chairlift

Confirming a valid line in step 3 SHALL build the chairlift at once: the price is taken from the balance, the stations, towers, cable and chairs appear, the trees in the corridor are removed, the chairlift is registered with its corridor added to the lift occupancy and its stations connected to the slope start and end zones they lie in, it starts running, and the tool ends. Confirm MUST be disabled when the balance does not cover the price, with the reason shown.

#### Scenario: Build a Double chairlift
- **WHEN** the player confirms a valid 900 m Double chairlift line in a new game with enough money
- **THEN** the price is taken from the balance, the chairlift appears with the previewed stations and towers, its chairs run, and the Build button is shown again

#### Scenario: Not enough money
- **WHEN** the balance is below the price of a valid line in step 3
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price

#### Scenario: Other lifts see it
- **WHEN** a chairlift has been built and the player previews a T-bar whose line crosses its corridor
- **THEN** the T-bar line is invalid because another lift is in the way

### Requirement: Back and Cancel

**Back** in step 2 SHALL return to step 1 with the base station preview where it was and all towers removed; **Back** in step 3 SHALL return to step 2 with the placed towers kept. **Cancel** in any step MUST end the tool with nothing built, the balance unchanged and the world exactly as before.

#### Scenario: Back from the end station
- **WHEN** the player chooses Back in step 3 after placing four towers
- **THEN** the tool is in step 2 with the four towers still placed

#### Scenario: Cancel leaves no trace
- **WHEN** the player places a base station, three towers and an end station preview through a forest and then cancels
- **THEN** every tree is still there, no chairlift exists and the balance is unchanged

### Requirement: Feedback never by colour alone

Every valid or invalid state in the tool SHALL be shown with a colour, an icon and a text. Invalid parts of the preview MUST be tinted with the invalid colour and marked with the warning icon, and the reason MUST be readable in the step bar without hovering.

#### Scenario: Colour-blind reading
- **WHEN** a tower preview is invalid
- **THEN** the step bar shows the warning icon and the reason text next to the disabled Confirm tower button

### Requirement: Mouse, touch and keyboard

Every action in the tool SHALL be reachable by click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed. Buttons MUST be at least 44×44 reference pixels. Station and tower previews MUST be placed by tapping or dragging on the terrain and confirmed with a button, not by cursor position alone; a drag that does not start on a preview MUST move the camera. On a keyboard, the submit action MUST press the step's Confirm button when it is enabled, and the cancel action MUST go Back in steps 2 and 3 and Cancel in step 1.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a Double chairlift
- **THEN** they can choose the type, place the base station, towers and end station, move the camera, fill in towers, confirm and cancel with taps and drags alone

### Requirement: Built chairlifts are saved

Every chairlift built with the tool SHALL be saved and restored on load with the stations and towers it was built from, its running state, line speed, condition and the riders on its chairs, and its corridor MUST be in the lift occupancy again after loading.

#### Scenario: Round trip
- **WHEN** a game with a running Triple chairlift built with the tool, set to 2.5 m/s, is saved and loaded
- **THEN** the chairlift has the same stations, towers and speed, runs, and blocks a new line through its corridor
