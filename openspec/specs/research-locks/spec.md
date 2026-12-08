# research-locks Specification

## Purpose

Defines how buildable items depend on research: an item that needs an invention is shown locked in the build pickers, with the reason in text, until its project is invented.

## Requirements

### Requirement: Items can require an invention

Any buildable catalogue item SHALL be able to name a research project it requires. An item that names no project MUST always be available. An item whose project is not invented MUST NOT be buildable, by any tool or command.

#### Scenario: Start lift
- **WHEN** a new game starts
- **THEN** the Button lift can be built and requires no research

#### Scenario: Command refused
- **WHEN** a build command for a T-bar arrives while T-bar lift is not invented
- **THEN** nothing is built and nothing is charged

### Requirement: T-bar starts locked

In a new game the T-bar SHALL require the research project T-bar lift. Once that project is invented, the T-bar MUST be buildable for the rest of the game.

#### Scenario: After invention
- **WHEN** T-bar lift is invented
- **THEN** the T-bar can be chosen and built like the Button lift

### Requirement: Locked items are shown, not hidden

A build picker SHALL show a locked item in its normal place, with a lock icon and the text "Requires research: <project name>", in text and not by colour alone. The locked card MUST NOT start the build when chosen, and MUST offer an **Open Research** button of at least 44×44 reference pixels that opens the Research panel.

#### Scenario: Locked card
- **WHEN** the T-bar is locked and the player opens a build picker that lists it
- **THEN** its card shows a lock icon, "Requires research: T-bar lift" and an Open Research button

#### Scenario: Choosing a locked card
- **WHEN** the player taps the body of the locked T-bar card
- **THEN** no build starts and the picker stays open

#### Scenario: Open Research
- **WHEN** the player taps Open Research on the locked T-bar card
- **THEN** the picker closes and the Research panel opens

### Requirement: Pickers update on invention

An open build picker SHALL update when an invention unlocks one of its items, without being closed and reopened.

#### Scenario: Invented while open
- **WHEN** the tow lift type choice is open and T-bar lift is invented
- **THEN** the T-bar card loses its lock and can be chosen
