## MODIFIED Requirements

### Requirement: Details panel layout

The details panel SHALL be anchored to the right screen edge, scale with the UI scale, and MUST NOT overlap the HUD pills, notification drawer or Build button at 1280×720. Every control in it (buttons, switches, steppers, swatches, fields) MUST be at least 44×44 px; read-only fact rows are not controls and need no 44 px height. It MUST have a close button, and Escape MUST also close it.

#### Scenario: Close
- **WHEN** the player taps the panel's close button
- **THEN** the panel closes and nothing is selected

#### Scenario: Compact facts, full-size controls
- **WHEN** the player opens a lift's details panel at any UI scale
- **THEN** its read-only fact rows are shorter than 44 reference px, and its close button and every action button are at least 44×44 reference px

## ADDED Requirements

### Requirement: Details panel height follows content

The details panel's height SHALL follow its content: a panel with few facts MUST be shorter than one with many, and no panel MUST be taller than the free space between the top HUD row and the bottom bar. When the content is taller than that maximum, only the panel's body MUST scroll; the title bar and any confirmation strip MUST stay visible.

#### Scenario: Short content gives a short panel
- **WHEN** the player opens the panel of a structure with five facts and no blocks at 1280×720
- **THEN** the panel is only as tall as its title bar, facts and actions, and is shorter than the panel of a lift with its upgrades and certificate blocks

#### Scenario: Long content scrolls
- **WHEN** the player opens a panel whose content is taller than the free space between the top HUD row and the bottom bar
- **THEN** the panel's height stops at that maximum, its body scrolls by wheel, scrollbar or touch drag, and the title bar with its close button stays visible

### Requirement: Details panel look

The details panel SHALL follow the design system's details panel component: a `dusk` title bar with the title in `gold` display type, and a `surface-200` body with `ink` text, using the token values of the active theme and no fixed colours. Read-only facts MUST be compact key/value rows: a small muted key, a stronger value aligned right, and a small gap between rows.

#### Scenario: Colours follow the theme
- **WHEN** the player opens a details panel in the Day theme and then switches to the Night theme
- **THEN** the title bar is `dusk` with a `gold` title and the body is `surface-200` with `ink` text in each theme's token values

#### Scenario: Fact row layout
- **WHEN** the player opens a hotel's details panel
- **THEN** each fact shows its key in small muted text on the left and its value in stronger text aligned right
