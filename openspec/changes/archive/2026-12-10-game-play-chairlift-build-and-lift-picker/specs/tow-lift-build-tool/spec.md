## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice of every lift type in the game, in this order from small to large: Button lift, T-bar, Double chairlift, Triple chairlift, Quad chairlift, Detachable Quad, Detachable Six, Detachable Eight, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150. Each type MUST be shown as a build card (`build-cards`) with its picture, its name, its riders per carrier, its capacity at full speed, its length range and its minimum price, and the choice MUST have a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a fixed-grip or detachable chairlift type starts the chairlift build tool; choosing a gondola type starts the gondola build tool; choosing a cable car type starts the cable car build tool; Cancel ends the tool. A type that requires research not yet invented MUST be shown locked, as `research-locks` and "Locked lift types" describe, and choosing it MUST NOT start a tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows 13 cards in this order: Button lift, T-bar, Double chairlift, Triple chairlift, Quad chairlift, Detachable Quad, Detachable Six, Detachable Eight, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150, each with its picture, riders, capacity and length range, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: Choose a cable car
- **WHEN** the cable car is unlocked and the player chooses Cable car 100
- **THEN** the type choice closes and step 1 of the cable car build tool starts

#### Scenario: Choose the Double chairlift
- **WHEN** the player chooses the Double chairlift in a new game
- **THEN** the type choice closes and step 1 of the chairlift build tool starts for a Double chairlift

#### Scenario: Choose a detachable
- **WHEN** the Detachable Six is unlocked and the player chooses it
- **THEN** the type choice closes and step 1 of the chairlift build tool starts for a Detachable Six

#### Scenario: T-bar not invented
- **WHEN** the player chooses Lifts in a new game, where no research is invented, and taps the T-bar card
- **THEN** the T-bar card shows no lock and step 1 of the tow lift build tool starts

### Requirement: Locked lift types

A lift type that is not unlocked by research SHALL be shown in its place in the type choice, dimmed, with a lock icon and the caption "Requires research: <research name>", not by colour alone, and with "Not available" in place of its price, as `build-cards` describes. This MUST hold for every lift type alike, whatever its family. Choosing a locked type MUST NOT start a tool, and its Open Research button MUST open the Research panel.

#### Scenario: Locked cable car
- **WHEN** the Cable car research is not invented and the player chooses Cable car 150
- **THEN** it shows a lock icon, "Requires research: Cable car" and "Not available", no tool starts and the type choice stays open

#### Scenario: Locked gondola
- **WHEN** Gondola 10 is not unlocked and the player chooses it
- **THEN** it shows a lock icon, "Requires research: Gondola" and "Not available", no tool starts and the type choice stays open

#### Scenario: Locked Triple chairlift
- **WHEN** `research.lifts.triple-chair` is not invented and the player taps the Triple chairlift card
- **THEN** it shows a lock icon, "Requires research: Triple chairlift" and "Not available" with no price, no tool starts and the type choice stays open

### Requirement: New game lift line-up

In a new game the type choice SHALL offer the Button lift, the T-bar and the Double chairlift as choosable, each with its price, and MUST show the Triple and Quad chairlift, every detachable chairlift, every gondola and every cable car type locked, as "Locked lift types" describes. Once a node is invented, the cards of the types it unlocks MUST lose their lock and show their price, also while the type choice is open.

#### Scenario: New game line-up
- **WHEN** the player chooses Lifts in the build menu in a new game
- **THEN** the Button lift, T-bar and Double chairlift cards show their "from" price and can be chosen, and the other ten cards show a lock icon, their caption and "Not available"

#### Scenario: Gondola unlocked while the choice is open
- **GIVEN** the type choice is open and `research.lifts.gondola` is the active project
- **WHEN** the gondola node is invented
- **THEN** the Gondola 8 and Gondola 10 cards lose their lock, show their price and can be chosen

#### Scenario: Triple chairlift unlocked while the choice is open
- **GIVEN** the type choice is open and `research.lifts.triple-chair` is the active project
- **WHEN** the node is invented
- **THEN** the Triple chairlift card loses its lock, shows its "from" price and can be chosen, and the Quad chairlift card stays locked
