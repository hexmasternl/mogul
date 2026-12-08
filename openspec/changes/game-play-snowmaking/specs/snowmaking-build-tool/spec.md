## ADDED Requirements

### Requirement: Snowmaking in the build row

The build row SHALL show a Snowmaking option after the existing options, with an icon and the label "Snowmaking", at the same size and spacing as the other options (at least 72×72 reference pixels, at least 8 reference pixels apart). Choosing it MUST fold the row away, hide the Build button and show the snowmaking picker with a Reservoir card, a Snow cannons card and a Cancel button. Each card MUST show its name, its price and a one-line description.

#### Scenario: Open the picker
- **WHEN** the player chooses Snowmaking in the build row
- **THEN** the row folds away, the Build button is hidden and the picker shows Reservoir (Tl 1,000,000) and Snow cannons (Tl 30,000 per cannon plus pipe)

### Requirement: Reservoir placement preview

Choosing Reservoir SHALL start a placement preview of the 60 × 40 m reservoir that follows the `service-build-tool` rules for moving with mouse and touch, rotating by 15° with Rotate left and Rotate right buttons, and marking the trees it would remove. Place on a valid spot MUST charge its price, build it full of water, remove the trees under it and end the tool.

#### Scenario: Place by touch
- **WHEN** a touch player drags the reservoir preview to a flat valid spot and taps Place
- **THEN** Tl 1,000,000 is taken, the reservoir stands there full of water, the trees under it are gone and the Build button is back

### Requirement: Where a reservoir may stand

A reservoir SHALL be valid anywhere on the map where the ground is no steeper than 10° on average and no more uneven than 3 m, and where no slope, lift, building or other reservoir takes the space. On an invalid spot the step bar MUST show the reason ("outside the map", "too steep", "too uneven", "space taken") by icon and text, the preview MUST be tinted and Place MUST be disabled.

#### Scenario: On a slope
- **WHEN** the preview is moved onto a built slope
- **THEN** the step bar shows "space taken" with the invalid icon, the preview is tinted and Place is disabled

### Requirement: Choosing a slope for cannons

Choosing Snow cannons SHALL ask the player to tap or click a built slope, with a step-bar hint and Back and Cancel buttons. Built slopes MUST be highlighted while the tool waits. Choosing a slope MUST show the line preview for it. Without any reservoir the tool MUST show "Build a reservoir first" instead of asking for a slope, with only Back and Cancel.

#### Scenario: No reservoir yet
- **WHEN** the player chooses Snow cannons in a game without a reservoir
- **THEN** the tool shows "Build a reservoir first" and no slope can be chosen

#### Scenario: Pick a slope by tap
- **WHEN** a reservoir exists and the player taps a built slope
- **THEN** the line preview for that slope is shown

### Requirement: Automatic cannon layout

The line preview SHALL place cannons along the slope's left edge seen downhill, 2 m outside its outline, the first 10 m below the start zone and then every 50 m along the centre line until the end zone, with at least one cannon.

#### Scenario: 600 m slope
- **WHEN** the player chooses a slope whose centre line is 600 m long
- **THEN** the preview shows 12 cannons along its left edge

### Requirement: Pipeline layout and price

The line preview SHALL draw a pipeline over the terrain from the outlet of the nearest reservoir to the nearest cannon and then along the cannons, ignoring trees and structures because it is buried. The step bar MUST show the number of cannons, the pipeline length in whole metres and the price (Tl 30,000 per cannon plus Tl 150 per metre of pipe) before Confirm.

#### Scenario: Price shown
- **WHEN** the preview shows 12 cannons and 400 m of pipeline
- **THEN** the step bar shows 12 cannons, 400 m and Tl 420,000

#### Scenario: Nearest reservoir
- **WHEN** two reservoirs exist and the player chooses a slope
- **THEN** the pipeline starts at the reservoir nearest to the line

### Requirement: Line validity

A line SHALL be invalid when its slope already has a line or the pipeline would be longer than 3,000 m. The step bar MUST show the reason ("already has snowmaking", "too far from a reservoir") by icon and text, and Confirm MUST be disabled. The `build-costs` rule for not enough money MUST apply as for any build.

#### Scenario: Second line on a slope
- **WHEN** the player chooses a slope that already has a cannon line
- **THEN** the step bar shows "already has snowmaking" and Confirm is disabled

### Requirement: Confirm builds the line, Cancel leaves nothing

Confirm on a valid line SHALL charge its price, build the cannons and pipeline, connect the line to its reservoir with the Base layer plan, and end the tool. Back SHALL return to choosing a slope and Cancel SHALL end the tool; neither MUST build, charge or leave any preview or pipeline in the world.

#### Scenario: Confirm
- **WHEN** the player confirms a valid line of 12 cannons
- **THEN** the price is taken from the balance, 12 cannons stand along the slope, the line is on Base layer and the Build button is back

#### Scenario: Cancel
- **WHEN** the player cancels while a line preview is shown
- **THEN** no cannon or pipeline is left, the balance is unchanged and the Build button is back

### Requirement: Mouse, touch and keyboard

Every action of the snowmaking tool SHALL be reachable by on-screen buttons of at least 44×44 reference pixels and by single taps or clicks, with nothing needing hover or right-click. Keyboard shortcuts are optional extras: Enter places or confirms, Q and E rotate the reservoir, and Escape goes back one step and ends the tool from the picker.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a reservoir and then a cannon line
- **THEN** they can do every step with taps and drags alone

### Requirement: Snowmaking models and plume

A built reservoir SHALL show a pond with a pump house, and each cannon a fan gun on a short tower; the pump house and cannons MUST use the shared snow-collecting look from `snow-cover`. A running cannon MUST show a snow plume pointing downhill whose density follows its output share, fading out within 3 seconds after it stops. The buried pipeline MUST be drawn as a dashed line on the terrain only while the snowmaking tool is open or a reservoir or cannon line is selected.

#### Scenario: Cannon starts and stops
- **WHEN** a cannon starts running and later stops
- **THEN** a plume appears at its nozzle, and after it stops the plume is gone within 3 seconds

#### Scenario: Pipeline hidden
- **WHEN** no snowmaking structure is selected and no build tool is open
- **THEN** no pipeline is drawn
