## MODIFIED Requirements

### Requirement: Items can require an invention

Any buildable catalogue item SHALL be able to name a research project it requires. An item that names no project MUST always be available. An item whose project is not invented MUST NOT be buildable, by any tool or command.

#### Scenario: Start lift
- **WHEN** a new game starts
- **THEN** the Button lift, the T-bar and the Double chairlift can be built and require no research

#### Scenario: Command refused
- **WHEN** a build command for a Cable car 80 arrives while the Cable car project is not invented
- **THEN** nothing is built and nothing is charged

### Requirement: Locked items are shown, not hidden

A build picker SHALL show a locked item in its normal place, with a lock icon and the text "Requires research: <project name>", in text and not by colour alone. The locked card MUST NOT start the build when chosen, and MUST offer an **Open Research** button of at least 44×44 reference pixels that opens the Research panel.

#### Scenario: Locked card
- **WHEN** the Cable car 80 is locked and the player opens a build picker that lists it
- **THEN** its card shows a lock icon, "Requires research: Cable car" and an Open Research button

#### Scenario: Choosing a locked card
- **WHEN** the player taps the body of the locked Cable car 80 card
- **THEN** no build starts and the picker stays open

#### Scenario: Open Research
- **WHEN** the player taps Open Research on the locked Cable car 80 card
- **THEN** the picker closes and the Research panel opens

### Requirement: Pickers update on invention

An open build picker SHALL update when an invention unlocks one of its items, without being closed and reopened.

#### Scenario: Invented while open
- **WHEN** the tow lift type choice is open and the Cable car project is invented
- **THEN** the Cable car 80, 100 and 150 cards lose their lock and can be chosen

## ADDED Requirements

### Requirement: T-bar is a start lift

In a new game the T-bar SHALL be buildable without research, like the Button lift and the Double chairlift. No research project MUST unlock the T-bar.

#### Scenario: T-bar in a new game
- **WHEN** a new game starts and the player chooses the T-bar in the tow lift type choice
- **THEN** the card shows no lock and step 1 of the tow lift build tool starts

## REMOVED Requirements

### Requirement: T-bar starts locked
**Reason**: The T-bar is now in the start set (issue #98), and the T-bar lift research project is removed.
**Migration**: Replaced by "T-bar is a start lift". The Triple chairlift project is the first lift research (`research-tree` "Shipped tree content").
