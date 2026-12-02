## ADDED Requirements

### Requirement: Centred menu

The MOGUL title and the menu actions SHALL be shown as one group, centred horizontally and vertically within the safe area, over the main menu background. The group MUST stay centred and fully visible at every supported resolution, aspect ratio and UI scale, and when Quit is hidden.

#### Scenario: Centred at 16:9
- **WHEN** the main menu is shown at 1920×1080
- **THEN** the centre of the title-and-actions group is within 1 reference pixel of the centre of the safe area, both horizontally and vertically

#### Scenario: Centred within an inset safe area
- **WHEN** the reported safe area is smaller than the screen on one side
- **THEN** the group is centred on the safe area, not on the full screen

#### Scenario: Centred without Quit
- **WHEN** the main menu is shown on a platform without Quit
- **THEN** the remaining group of title, New game, Continue and Settings is centred

### Requirement: Menu readable over the scene

The centred group SHALL sit on a panel in the design-system style: a `dusk` title bar with the MOGUL title in `gold`, and the actions on a `surface-200` body with `shadow-panel`. All menu text MUST meet at least 4.5:1 contrast against the panel, whatever part of the background is behind it.

#### Scenario: Contrast in both themes
- **WHEN** the main menu is shown in the Day theme and then in the Night theme
- **THEN** the title and every action label meet at least 4.5:1 contrast against the panel colours behind them

### Requirement: Version number shown

The main menu SHALL show the running game version in the bottom-right corner, inside the safe area with a `space-6` inset, in the `caption` style, prefixed with "v" (for example "v0.3.1" or "v0.0.0-dev"). The version MUST be the same one the build was stamped with, and the label MUST NOT be focusable or interactive.

#### Scenario: Tagged build
- **WHEN** a build made from Git tag `0.3.1` shows the main menu
- **THEN** the text "v0.3.1" is shown in the bottom-right corner

#### Scenario: Untagged build
- **WHEN** a build made from a repository without tags shows the main menu
- **THEN** the text "v0.0.0-dev" is shown in the bottom-right corner

#### Scenario: Version stays readable
- **WHEN** the main menu is shown in either theme over any part of the background
- **THEN** the version text has at least 4.5:1 contrast against what is directly behind it

#### Scenario: Version is not a control
- **WHEN** the player moves keyboard focus through the main menu with Tab or arrow keys
- **THEN** focus never lands on the version label

#### Scenario: Notched screen
- **WHEN** the reported safe area excludes the bottom-right corner of the screen
- **THEN** the version label is placed at the bottom-right corner of the safe area
