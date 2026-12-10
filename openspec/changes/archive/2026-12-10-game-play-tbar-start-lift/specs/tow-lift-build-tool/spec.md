## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150, each with an icon, its name, its riders per carrier, its capacity at full speed and its length range, and a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a gondola type starts the gondola build tool; choosing a cable car type starts the cable car build tool; Cancel ends the tool. A type that requires research not yet invented MUST be shown locked, as `research-locks` describes, and choosing it MUST NOT start a tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150 with their riders, capacity and length range, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: Choose a cable car
- **WHEN** the cable car is unlocked and the player chooses Cable car 100
- **THEN** the type choice closes and step 1 of the cable car build tool starts

#### Scenario: T-bar not invented
- **WHEN** the player chooses Lifts in a new game, where no research is invented, and taps the T-bar card
- **THEN** the T-bar card shows no lock and step 1 of the tow lift build tool starts

## ADDED Requirements

### Requirement: New game lift line-up

In a new game the type choice SHALL offer the Button lift and the T-bar as choosable, and MUST show every gondola and cable car type locked, as "Locked lift types" describes. Once a node is invented, the cards of the types it unlocks MUST lose their lock, also while the type choice is open.

#### Scenario: New game line-up
- **WHEN** the player chooses Lifts in the build menu in a new game
- **THEN** the Button lift and T-bar cards can be chosen, and Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150 show a lock icon and their caption

#### Scenario: Gondola unlocked while the choice is open
- **GIVEN** the type choice is open and `research.lifts.gondola` is the active project
- **WHEN** the gondola node is invented
- **THEN** the Gondola 8 and Gondola 10 cards lose their lock and can be chosen
