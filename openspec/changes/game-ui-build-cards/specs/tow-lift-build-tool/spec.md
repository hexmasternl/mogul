## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150, each as a build card (`build-cards`) with its picture, its name, its riders per carrier, its capacity at full speed, its length range and its minimum price, and a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a gondola type starts the gondola build tool; choosing a cable car type starts the cable car build tool; Cancel ends the tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift, T-bar, Gondola 8, Gondola 10, Cable car 80, Cable car 100 and Cable car 150 with their pictures, riders, capacity, length range and "from" price, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: Choose a cable car
- **WHEN** the cable car is unlocked and the player chooses Cable car 100
- **THEN** the type choice closes and step 1 of the cable car build tool starts
