## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift, T-bar, Cable car 80, Cable car 100 and Cable car 150, each with an icon, its name, its riders per carrier, its capacity at full speed and its length range, and a Cancel button. Choosing Button lift or T-bar starts step 1 of this tool; choosing a cable car type starts the cable car build tool; Cancel ends the tool.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift, T-bar, Cable car 80, Cable car 100 and Cable car 150 with their riders, capacity and length range, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: Choose a cable car
- **WHEN** the cable car is unlocked and the player chooses Cable car 100
- **THEN** the type choice closes and step 1 of the cable car build tool starts

## ADDED Requirements

### Requirement: Cable car capacity in the type choice

For a cable car type, the capacity the type choice shows SHALL be that of a 2,000 m cabin path at full speed, labelled "at 2 km", because a cable car's capacity depends on its length.

#### Scenario: Cable car 100 card
- **WHEN** the type choice shows Cable car 100
- **THEN** its capacity reads the figure for a 2,000 m line at 12.0 m/s, labelled "at 2 km"

### Requirement: Locked lift types

A lift type that is not unlocked by research SHALL be shown in its place in the type choice with a lock icon and "Requires research: <research name>" in text, not by colour alone, and choosing it MUST NOT start a tool.

#### Scenario: Locked cable car
- **WHEN** the Cable car research is not invented and the player chooses Cable car 150
- **THEN** it shows a lock icon and "Requires research: Cable car", no tool starts and the type choice stays open
