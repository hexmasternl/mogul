## Purpose

The title screen the player sees when the game launches, its actions (New game, Continue, Settings, Quit), and the navigation between the main menu and the game.

## ADDED Requirements

### Requirement: Main menu on launch

The game SHALL open on the main menu, showing the name "MOGUL" in the title style and the menu actions in this order: New game, Continue, Settings, Quit.

#### Scenario: First launch
- **WHEN** the player starts the game
- **THEN** the main menu is shown with the MOGUL title and the New game, Continue, Settings and Quit actions, in that order

### Requirement: New game

Choosing New game SHALL leave the main menu and load the Game scene.

#### Scenario: Start a new game
- **WHEN** the player clicks or taps New game
- **THEN** the Game scene loads and the main menu is no longer shown

### Requirement: Continue unavailable without saves

Continue SHALL be visible but disabled while no saved game exists, and SHALL state why. Activating a disabled Continue MUST do nothing.

#### Scenario: No saves yet
- **WHEN** the main menu is shown and no saved game exists
- **THEN** Continue is shown disabled with the caption "No saved games yet"

#### Scenario: Disabled Continue is inert
- **WHEN** the player clicks or taps the disabled Continue
- **THEN** no scene loads and the main menu stays as it is

### Requirement: Settings from the menu

Choosing Settings SHALL open the settings panel over the main menu. Closing it SHALL return to the main menu with focus on Settings.

#### Scenario: Open and close settings
- **WHEN** the player opens Settings and then closes the panel with its Close button
- **THEN** the main menu is shown again and Settings has focus

### Requirement: Quit where supported

On desktop platforms, Quit SHALL close the game. On platforms where apps do not quit themselves (mobile), Quit MUST NOT be shown.

#### Scenario: Quit on desktop
- **WHEN** the player chooses Quit on Windows, macOS or Linux
- **THEN** the game closes

#### Scenario: No Quit on mobile
- **WHEN** the main menu is shown on Android or iOS
- **THEN** the Quit action is not present and the remaining actions keep their order

### Requirement: Return to the main menu

The Game scene SHALL show an on-screen Main menu button that returns to the main menu.

#### Scenario: Back to menu
- **WHEN** the player clicks or taps Main menu in the Game scene
- **THEN** the main menu scene loads and shows the MOGUL title and its actions

### Requirement: Operable by mouse, touch and keyboard

Every main-menu action SHALL work by click and by tap. Keyboard and controller navigation (arrow keys or Tab to move, Enter to activate, Escape to close the settings panel) SHALL be available as extras, never as the only route.

#### Scenario: Keyboard navigation
- **WHEN** the player presses the Down arrow on the main menu and then Enter
- **THEN** focus moves to the next enabled action and Enter activates it

#### Scenario: Escape closes settings
- **WHEN** the settings panel is open and the player presses Escape
- **THEN** the panel closes, as if Close was chosen

#### Scenario: Touch only
- **WHEN** a player with only a touch screen taps each enabled action
- **THEN** each action behaves the same as with a mouse click
