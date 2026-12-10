# cable-car-build-tool Specification

## Purpose

Defines how the player builds a cable car: placing the base station, moving up the mountain and placing the top station while the game suggests the towers and shows the line, capacity and price live, optionally moving, adding or removing towers, seeing what is wrong and why, and confirming or cancelling, all by mouse, touch or keyboard.

## Requirements

### Requirement: Step 1 places the base station

The cable car build tool SHALL start in step 1 with the type chosen in the lift type choice. Step 1 MUST show a preview of the base station on the terrain, whether the spot is valid with the reason if not (cable-car-line "Base station on its own"), and a step bar with "Place the base station", a **Confirm** button disabled while the spot is invalid, and a **Cancel** button.

#### Scenario: Valid base spot
- **WHEN** the player taps flat valley ground in step 1
- **THEN** the base station preview moves there, is shown as valid, and Confirm is enabled

#### Scenario: Cancel in step 1
- **WHEN** the player chooses Cancel in step 1
- **THEN** nothing is built, the preview is removed and the tool ends

### Requirement: Moving a station or tower preview

Clicking or tapping the terrain SHALL move the active station preview there; a drag that starts on the active preview or on a tower MUST move it (a tower only along the line); any other drag MUST move the camera.

#### Scenario: Drag elsewhere moves the camera
- **WHEN** the player drags on the terrain away from the previews
- **THEN** the camera moves and the previews stay where they were

### Requirement: Step 2 places the top station

After the base station is confirmed, the tool SHALL keep it in place and start step 2, in which the player can move the camera freely and place the top station preview. The step bar MUST show "Place the top station", a **Confirm** button disabled while the line is invalid or not affordable, an **Edit towers** button once a top station preview is placed, a **Back** button that returns to step 1 with the base preview where it was, and a **Cancel** button.

#### Scenario: Camera free between stations
- **WHEN** the player has confirmed the base station and moves the camera 2 km up to the summit
- **THEN** the base station stays in place and the player can place the top station there

#### Scenario: Back to the base
- **WHEN** the player chooses Back in step 2
- **THEN** the tool returns to step 1 with the base preview where it was, and the top preview, towers and line are removed

### Requirement: Live line preview

While the top station preview is placed, the tool SHALL show the line live: the suggested or adjusted towers, the track ropes with their sag, the trees and rocks to be cleared, the length, vertical rise, steepest gradient, number of towers, longest span, trip time and capacity at full speed, "Summit station" when the top would be one, and every problem with its reason and its place marked on the line.

#### Scenario: Live capacity
- **WHEN** the player moves the top station of a Cable car 100 from 2,000 m to 2,500 m from the base
- **THEN** the shown trip time rises and the shown capacity falls, without confirming anything

#### Scenario: Summit shown
- **WHEN** the top station preview stands with its exit at 2,700 m
- **THEN** the preview shows "Summit station"

### Requirement: Towers step

Choosing **Edit towers** SHALL open the Towers step, with the step bar "Adjust the towers", the tower count out of 3, an **Add tower** button (disabled at 3 towers), a **Remove tower** button for the selected tower, a **Reset** button that restores the game's suggestion, and a **Done** button that returns to step 2. A tower is selected by tapping it. The line preview and its checks MUST stay live.

#### Scenario: Add a tower
- **WHEN** the line has one tower and the player chooses Add tower
- **THEN** a second tower is placed in the middle of the longest span, its height is chosen, and the checks run again

#### Scenario: Remove a tower
- **WHEN** the player taps tower 2 and chooses Remove tower
- **THEN** tower 2 is removed, the spans join, and the checks run again

#### Scenario: Reset
- **WHEN** the player has moved two towers and chooses Reset
- **THEN** the towers are back where the game suggested them

### Requirement: Confirm builds the cable car

Confirming a valid, affordable line in step 2 SHALL build the cable car at once: the price is taken from the balance, the base station's levelling is applied when one is planned, the stations, towers, ropes and cabins appear in the world, the marked trees and rocks are removed, the cable car starts running with both cabins at the platforms, and the tool ends.

#### Scenario: Build
- **WHEN** the player confirms a valid Cable car 100 line
- **THEN** the cable car appears with the previewed stations and towers, the marked trees and rocks are gone, the cabins start their first trip, and the Build button is shown again

#### Scenario: Build is paid
- **WHEN** the step bar shows the price for a valid line and the player confirms it
- **THEN** the balance drops by exactly that price

#### Scenario: Build with a levelled base
- **WHEN** the player confirms a valid line whose base station shows a levelling
- **THEN** the ground under the base station and its apron is levelled and blended as previewed

### Requirement: Price in step 2

While the line is valid, the step bar SHALL show the cable car's price and its parts (stations, line, trees cleared, and Terrain work when the base station is levelled) as build-costs defines for lifts. Confirm MUST be disabled, with "Not enough money" and the price needed in the step bar, when the price is more than the balance or the balance is negative.

#### Scenario: Not enough money
- **WHEN** the line is valid but its price is more than the balance
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price needed

#### Scenario: Terrain work part
- **WHEN** the line is valid and the base station is levelled
- **THEN** the step bar shows a Terrain work part and the total includes it

### Requirement: Feedback never by colour alone

Every valid or invalid state in the tool SHALL be shown with a colour, an icon and a text. Invalid parts of the preview MUST be tinted with the invalid colour and marked with the warning icon, and the first reason MUST be readable in the step bar without hovering; the other reasons MUST be reachable by tapping the reason.

#### Scenario: Several reasons
- **WHEN** the line has two problems and the player taps the reason in the step bar
- **THEN** both reasons are listed, each with its place on the line

### Requirement: Mouse, touch and keyboard

Every action in the tool SHALL be reachable by click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed. Buttons MUST be at least 44×44 reference pixels and towers MUST have a hit target of at least 44×44 reference pixels at any zoom. On a keyboard, submit MUST confirm when Confirm is enabled, and cancel MUST leave the Towers step, go Back in step 2 and Cancel in step 1.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a cable car with an extra tower
- **THEN** they can place both stations, move the camera, add and move a tower, confirm and cancel with taps and drags alone

### Requirement: Previews are not part of the world

While the tool is active, previews SHALL NOT change the world: no trees or rocks are removed, no lift is registered, and other lifts' checks do not see the preview. Ending the tool by Cancel MUST leave the world exactly as it was before the tool started.

#### Scenario: Cancel leaves no trace
- **WHEN** the player places both stations and three towers and then cancels
- **THEN** every tree and rock is still there and no cable car exists
