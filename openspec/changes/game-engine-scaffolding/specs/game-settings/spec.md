## Purpose

The player's preferences for how the game looks and runs (theme, display mode and UI scale): how they are changed, saved between sessions and applied.

## ADDED Requirements

### Requirement: Available settings

The settings panel SHALL offer: Theme (Day, Night), Display mode (Fullscreen, Windowed) and UI scale (85%, 100%, 115%, 130%). Each option is chosen with tappable controls; no slider-only or hover-only input.

#### Scenario: Panel contents on desktop
- **WHEN** the player opens the settings panel on Windows, macOS or Linux
- **THEN** it shows Theme, Display mode and UI scale, each with its current value selected, and a Close button

#### Scenario: Display mode hidden on mobile
- **WHEN** the settings panel opens on Android or iOS
- **THEN** Display mode is not shown, and Theme and UI scale are

### Requirement: Defaults

On first launch, or when no valid saved settings exist, the game SHALL use Theme Day, Display mode Fullscreen and UI scale 100%.

#### Scenario: First launch defaults
- **WHEN** the game starts with no saved settings
- **THEN** the theme is Day, the game runs fullscreen and UI scale is 100%

### Requirement: Changes apply immediately

Changing a setting SHALL take effect at once, with no separate Apply step.

#### Scenario: Change theme
- **WHEN** the player selects Night
- **THEN** the settings panel and the main menu behind it switch to the Night theme immediately

#### Scenario: Change UI scale
- **WHEN** the player selects 130%
- **THEN** all UI is laid out at 1.3 times the 100% size, and every control remains fully on screen at 1280×720

#### Scenario: Change display mode
- **WHEN** the player selects Windowed while fullscreen
- **THEN** the game switches to a resizable window

### Requirement: Settings persist

Each change SHALL be saved locally right away and restored the next time the game starts, before the main menu is first shown.

#### Scenario: Restore after restart
- **WHEN** the player selects Night and 115%, quits, and starts the game again
- **THEN** the main menu appears directly in the Night theme at 115%, without first showing the Day theme

### Requirement: Invalid saved settings fall back safely

If saved settings are missing, unreadable or contain an unknown value, the game SHALL use the default for each affected setting, keep valid ones, and start normally.

#### Scenario: Unknown value
- **WHEN** the saved UI scale is a value not in the allowed list
- **THEN** the game starts with UI scale 100% and the other saved settings unchanged
