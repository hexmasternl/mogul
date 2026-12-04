# build-menu Specification

## Purpose

The player's single entry point to building in the game: a Build button at the bottom of the screen that folds up a row of build categories (Slopes, Lifts, Accommodation) and starts the chosen build tool.

## Requirements

### Requirement: Build button

The Game scene SHALL show a Build button at the bottom centre of the screen, inset from the bottom of the safe area by the `space-6` token, at least 44×44 reference pixels and labelled "Build".

#### Scenario: Build button on entering the game
- **WHEN** the Game scene is shown with no build tool active
- **THEN** a button labelled "Build" is shown centred at the bottom of the safe area

### Requirement: Build row folds up and away

Clicking or tapping the Build button SHALL fold up a row of build options directly above it, and SHALL fold the row away again when it is already open. While the row is open the Build button MUST show a selected state.

#### Scenario: Open the build row
- **WHEN** the player clicks or taps Build while the row is closed
- **THEN** a row of build options unfolds above the Build button and the Build button shows as selected

#### Scenario: Close the build row
- **WHEN** the player clicks or taps Build while the row is open
- **THEN** the row folds away and the Build button returns to its normal state

### Requirement: Build categories

The build row SHALL show three options, in this order: Slopes, Lifts, Accommodation. Each option MUST show an icon and a text label and be at least 72×72 reference pixels, with at least 8 reference pixels between options.

#### Scenario: Options in order
- **WHEN** the build row is open
- **THEN** it shows Slopes, Lifts and Accommodation from left to right, each with an icon and its label, each at least 72×72 reference pixels

### Requirement: Choosing a category starts its tool

Choosing an available option SHALL fold the build row away and start the build tool for that category.

#### Scenario: Start the lift tool
- **WHEN** a lift build tool is available and the player chooses Lifts
- **THEN** the build row folds away and the lift build tool starts

### Requirement: Unavailable categories

An option whose build tool does not exist yet SHALL be shown disabled with the caption "Coming soon". Choosing a disabled option MUST do nothing and leave the row open.

#### Scenario: No accommodation tool yet
- **WHEN** no accommodation build tool is available and the build row is open
- **THEN** Accommodation is shown disabled with the caption "Coming soon"

#### Scenario: Disabled option is inert
- **WHEN** the player clicks or taps a disabled option
- **THEN** no tool starts and the build row stays open

### Requirement: Build menu gives way to an active tool

While a build tool is active, the Build button and build row SHALL be hidden so the tool's own controls can use the bottom of the screen. When the tool ends, by Confirm or Cancel, the Build button MUST return with the row closed.

#### Scenario: Tool running
- **WHEN** the player has started a build tool
- **THEN** neither the Build button nor the build row is shown

#### Scenario: Tool finished
- **WHEN** the active build tool ends because the player confirmed or cancelled
- **THEN** the Build button is shown again with the build row closed

### Requirement: Keyboard and controller reach the build menu

The Build button and every build option SHALL be reachable by focus navigation and activated with the submit action, and the cancel action MUST fold an open build row away.

#### Scenario: Escape closes the row
- **WHEN** the build row is open and the player presses Escape
- **THEN** the build row folds away and focus returns to the Build button
