## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift, T-bar, Gondola 8 and Gondola 10, each with an icon, its name, its riders per carrier, its capacity at full speed and its length range, and a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a gondola type starts the gondola build tool; Cancel ends the tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift, T-bar, Gondola 8 and Gondola 10 with their riders, capacity and length range, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

## ADDED Requirements

### Requirement: Locked lift types

A lift type that is not unlocked by research SHALL be shown disabled in the type choice with the caption "Needs research", and choosing it MUST do nothing.

#### Scenario: Locked type
- **WHEN** Gondola 10 is not unlocked and the player chooses it
- **THEN** it is shown disabled with "Needs research", no tool starts and the type choice stays open
