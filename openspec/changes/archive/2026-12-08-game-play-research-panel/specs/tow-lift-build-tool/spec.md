## MODIFIED Requirements

### Requirement: Start from the build menu

The tow lift build tool SHALL be the lift build tool that starts when the player chooses Lifts in the build menu. It MUST first show a choice between Button lift and T-bar, each with an icon, its name, its riders per carrier, its capacity at full speed and its length range, and a Cancel button. Choosing a type starts step 1; Cancel ends the tool. A type that requires research not yet invented MUST be shown locked, as `research-locks` describes, and choosing it MUST NOT start step 1.

#### Scenario: Pick a type
- **WHEN** the player chooses Lifts in the build menu
- **THEN** the tool shows Button lift and T-bar with their riders, capacity and length range, and a Cancel button

#### Scenario: Cancel the choice
- **WHEN** the player chooses Cancel in the type choice
- **THEN** the tool ends and the Build button is shown again

#### Scenario: T-bar not invented
- **WHEN** the player chooses Lifts in a new game
- **THEN** the T-bar card shows a lock, "Requires research: T-bar lift" and an Open Research button, and tapping the card does not start step 1
