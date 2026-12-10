# tow-lift-build-tool Specification

## Purpose

Defines how the player builds a tow lift: starting from Lifts in the build menu, choosing Button lift or T-bar, placing the base station, moving up the hill and placing the top station while the game lays poles and cable, seeing what is wrong and why, and confirming or cancelling, all by mouse, touch or keyboard.

## Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150, each as a build card (`build-cards`) with its picture, its name, its riders per carrier, its capacity at full speed, its length range and its minimum price, and a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a gondola type starts the gondola build tool; choosing a cable car type starts the cable car build tool; Cancel ends the tool. A type that requires research not yet invented MUST be shown locked, as `research-locks` describes, and choosing it MUST NOT start a tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150 with their pictures, riders, capacity, length range and "from" price, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: Choose a cable car
- **WHEN** the cable car is unlocked and the player chooses Cable car 100
- **THEN** the type choice closes and step 1 of the cable car build tool starts

#### Scenario: T-bar not invented
- **WHEN** the player chooses Lifts in a new game, where no research is invented, and taps the T-bar card
- **THEN** the T-bar card shows no lock and step 1 of the tow lift build tool starts

### Requirement: Step 1 places the base station

In step 1 the tool SHALL show a preview of the base station on the terrain, facing uphill along the steepest direction of the ground under it, and whether the spot is valid, with the reason if it is not (tow-lift-line "Base station on its own"). The step bar MUST show "Place the base station", a **Confirm** button that is disabled while the spot is invalid, and a **Cancel** button.

#### Scenario: Valid base spot
- **WHEN** the player taps a gentle snow slope in step 1
- **THEN** the base station preview moves there, faces uphill, is shown as valid, and Confirm is enabled

#### Scenario: Invalid base spot
- **WHEN** the player taps a 20° bank
- **THEN** the preview is shown as invalid with "Ground too steep for the base station." and Confirm is disabled

### Requirement: Moving a station preview

In step 1 and step 2, clicking or tapping the terrain SHALL move the active station preview there, a drag that starts on the preview MUST move it along the terrain, and any other drag MUST move the camera.

#### Scenario: Drag elsewhere moves the camera
- **WHEN** the player drags on the terrain away from the preview
- **THEN** the camera moves and the preview stays where it was

### Requirement: Step 2 places the top station

After the base station is confirmed, the tool SHALL keep it in place and start step 2, in which the player can move the camera freely, for example up the hill, and place the top station preview. The step bar MUST show "Place the top station", a **Confirm** button that is disabled while the line is invalid, a **Back** button that returns to step 1 with the base station preview where it was, and a **Cancel** button.

#### Scenario: Camera free between stations
- **WHEN** the player has confirmed the base station and moves the camera 400 m up the hill
- **THEN** the base station stays in place and the player can place the top station there

### Requirement: Live line preview

While the top station preview is placed, the tool SHALL show the whole line live: the poles the game places, the cable, the trees to be cleared, the length, vertical rise, steepest gradient, number of poles and capacity, and every problem with its reason and its place marked on the line.

#### Scenario: Live preview
- **WHEN** the player moves the top station preview up the slope
- **THEN** the poles, the cable and the figures update as it moves

#### Scenario: Problem shown with reason
- **WHEN** the top station preview makes the line cross a 34° step
- **THEN** the line is shown as invalid with "Too steep: 34°, max 30° for a tow lift.", the step is marked on the line, and Confirm is disabled

#### Scenario: Back to the base
- **WHEN** the player chooses Back in step 2
- **THEN** the tool returns to step 1 with the base station preview where it was, and the top station preview and line are removed

### Requirement: Confirm builds the lift

Confirming a valid line in step 2 SHALL build the tow lift at once: the lift's price is taken from the balance, the stations, poles, cable and carriers appear in the world, the trees in the corridor are removed, the lift starts running, and the tool ends.

#### Scenario: Build
- **WHEN** the player confirms a valid Button lift line
- **THEN** the lift appears with the previewed stations and poles, the marked trees are gone, the cable and carriers are moving, and the Build button is shown again

#### Scenario: Build is paid
- **WHEN** the step bar shows `Tl 684,000` for a valid T-bar line and the player confirms it
- **THEN** the balance drops by exactly Tl 684,000

#### Scenario: Cancel in step 2
- **WHEN** the player chooses Cancel in step 2
- **THEN** nothing is built, all previews are removed, the balance is unchanged, and the tool ends

### Requirement: Feedback never by colour alone

Every valid or invalid state in the tool SHALL be shown with a colour, an icon and a text, never by colour alone. Invalid parts of the preview MUST be tinted with the invalid colour and marked with the warning icon, and the reason MUST be readable in the step bar without hovering.

#### Scenario: Colour-blind reading
- **WHEN** the line is invalid
- **THEN** the step bar shows the warning icon and the reason text next to the disabled Confirm button

### Requirement: Mouse, touch and keyboard

Every action in the tool SHALL be reachable by click or tap on an on-screen control, with no hover, right-click or keyboard shortcut needed. Buttons MUST be at least 44×44 reference pixels. On a keyboard, the submit action MUST confirm when Confirm is enabled, and the cancel action MUST go Back in step 2 and Cancel in step 1 and in the type choice.

#### Scenario: Touch only
- **WHEN** a player with only a touch screen builds a tow lift
- **THEN** they can choose the type, place both stations, move the camera, confirm and cancel with taps and drags alone

#### Scenario: Escape in step 2
- **WHEN** the player presses Escape in step 2
- **THEN** the tool goes back to step 1

### Requirement: Previews are not part of the world

While the tool is active, previews SHALL NOT change the world: no trees are removed, no lift is registered, and other lifts' checks do not see the preview. Ending the tool by Cancel MUST leave the world exactly as it was before the tool started.

#### Scenario: Cancel leaves no trace
- **WHEN** the player places both stations through a forest and then cancels
- **THEN** every tree is still there and no lift exists

### Requirement: Lift price in step 2

While the line is valid in step 2, the step bar SHALL show the lift's price and its parts (stations, line, trees cleared) as build-costs defines. Confirm MUST be disabled, with the reason in the step bar, when the price is more than the balance or the balance is negative.

#### Scenario: Not enough money
- **WHEN** the line is valid but its price is more than the balance
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price needed

### Requirement: Cable car capacity in the type choice

For a cable car type, the capacity the type choice shows SHALL be that of a 2,000 m cabin path at full speed, labelled "at 2 km", because a cable car's capacity depends on its length.

#### Scenario: Cable car 100 card
- **WHEN** the type choice shows Cable car 100
- **THEN** its capacity reads the figure for a 2,000 m line at 12.0 m/s, labelled "at 2 km"

### Requirement: Locked lift types

A lift type that is not unlocked by research SHALL be shown in its place in the type choice with a lock icon and a text caption, not by colour alone, and choosing it MUST NOT start a tool. A locked cable car type MUST read "Requires research: <research name>"; a locked gondola type MUST be shown disabled with the caption "Needs research".

#### Scenario: Locked cable car
- **WHEN** the Cable car research is not invented and the player chooses Cable car 150
- **THEN** it shows a lock icon and "Requires research: Cable car", no tool starts and the type choice stays open

#### Scenario: Locked gondola
- **WHEN** Gondola 10 is not unlocked and the player chooses it
- **THEN** it is shown disabled with "Needs research", no tool starts and the type choice stays open

### Requirement: New game lift line-up

In a new game the type choice SHALL offer the Button lift and the T-bar as choosable, and MUST show every gondola and cable car type locked, as "Locked lift types" describes. Once a node is invented, the cards of the types it unlocks MUST lose their lock, also while the type choice is open.

#### Scenario: New game line-up
- **WHEN** the player chooses Lifts in the build menu in a new game
- **THEN** the Button lift and T-bar cards can be chosen, and Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150 show a lock icon and their caption

#### Scenario: Gondola unlocked while the choice is open
- **GIVEN** the type choice is open and `research.lifts.gondola` is the active project
- **WHEN** the gondola node is invented
- **THEN** the Gondola 8 and Gondola 10 cards lose their lock and can be chosen
