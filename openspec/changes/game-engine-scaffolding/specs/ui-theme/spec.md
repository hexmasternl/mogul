## Purpose

The shared visual foundation for all game UI: design-system tokens with Day and Night themes, bundled fonts, resolution scaling, safe areas and touch-sized targets, so every screen looks consistent and works by mouse and touch.

## ADDED Requirements

### Requirement: Tokens generated from the design system

UI colours, spacing, radii, shadows and touch sizes SHALL come from a generated token stylesheet whose values match `design-system/mogul-design.md`. The generated file MUST be reproducible: regenerating from unchanged tokens produces an identical file.

#### Scenario: Token values match the design system
- **WHEN** the token stylesheet is generated
- **THEN** it defines a variable for every colour, spacing, radius, shadow and size token in the design system, with the Day and Night values from its tables

#### Scenario: Regeneration is stable
- **WHEN** the generator is run twice without token changes
- **THEN** the second run leaves the file byte-for-byte unchanged

### Requirement: No hard-coded colours in UI styles

Game UI styles SHALL reference token variables for colour and MUST NOT contain literal colour values outside the generated token file.

#### Scenario: Literal colour is caught
- **WHEN** an edit-mode test scans the game's UI stylesheets
- **THEN** it fails if any stylesheet other than the token file contains a hex, `rgb()` or named colour literal

### Requirement: Day and Night themes

The UI SHALL support a Day theme (default) and a Night theme. Switching theme MUST update all visible UI immediately, without reloading the scene.

#### Scenario: Default theme
- **WHEN** the game starts for the first time
- **THEN** the UI uses the Day theme, with `surface-100` as the menu background and `ink` text

#### Scenario: Switch to Night
- **WHEN** the active theme changes to Night
- **THEN** all visible panels, text and buttons switch to the Night token values in the same frame

### Requirement: Bundled fonts

Headings SHALL use Barlow Condensed and body text, labels and numbers SHALL use Barlow. Both font families are shipped with the game; nothing is loaded from the network.

#### Scenario: Offline start
- **WHEN** the game starts on a machine with no network connection
- **THEN** the title and menu render in Barlow Condensed and Barlow

### Requirement: Resolution scaling

UI SHALL scale with screen size so that layouts keep their proportions from 1280×720 up to 3840×2160 and at any window aspect ratio from 4:3 to 21:9, without clipped or overlapping controls.

#### Scenario: Window resize
- **WHEN** the player resizes the window from 1920×1080 to 1280×720
- **THEN** all main-menu controls remain fully visible, readable and non-overlapping

### Requirement: Safe area

UI SHALL keep interactive elements and text inside the platform's reported safe area.

#### Scenario: Notched screen
- **WHEN** the reported safe area is smaller than the screen
- **THEN** no button or text is placed outside the safe area

### Requirement: Touch-sized targets

Every interactive UI element SHALL be at least 44×44 reference pixels, with at least 8 reference pixels between neighbouring targets. No information or action is reachable only by hover or right-click.

#### Scenario: Target size check
- **WHEN** an automated UI test inspects every button and toggle on a screen
- **THEN** each has a laid-out size of at least 44×44 reference pixels

#### Scenario: Visible focus
- **WHEN** a control receives keyboard or controller focus
- **THEN** it shows a 3px `brand` focus ring
