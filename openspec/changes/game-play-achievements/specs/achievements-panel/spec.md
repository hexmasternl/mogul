## ADDED Requirements

### Requirement: Achievements button in the main menu

The main menu SHALL show an Achievements button between Continue and Settings, styled and sized like the other menu actions. Choosing it by click or tap MUST open the Achievements panel.

#### Scenario: Open by tap
- **WHEN** a touch player taps Achievements in the main menu
- **THEN** the Achievements panel opens

### Requirement: Unlocked count

The panel's title bar SHALL show the title "Achievements", the count of unlocked achievements out of the catalogue size (for example "7 / 24 unlocked") and a Back button.

#### Scenario: Count
- **GIVEN** a profile with 7 of 24 achievements unlocked
- **WHEN** the panel opens
- **THEN** the title bar reads "7 / 24 unlocked"

### Requirement: Achievement rows

The panel SHALL list every achievement in catalogue order, one row each, with its badge icon, name and description always visible. An unlocked row MUST show its unlock date. A locked row MUST be dimmed and show a lock icon and the text "Locked". A locked counted row MUST also show a progress bar and the text "<best> / <target>" in the HUD number format. State MUST be shown by icon and text, not by colour alone.

#### Scenario: Unlocked row
- **GIVEN** `first-lift` was unlocked on 3 March 2027
- **WHEN** the panel opens
- **THEN** the `first-lift` row shows its badge, "Grand opening", its description and the date 3 March 2027

#### Scenario: Progress row
- **GIVEN** the best progress for `season-10000` is 4,120
- **WHEN** the panel opens
- **THEN** the row is dimmed with a lock icon, its bar is 41 % full and it reads "4,120 / 10,000"

### Requirement: Hidden achievements are masked

A hidden achievement that is locked SHALL show a "?" badge, the name "Hidden achievement" and the description "Keep playing to discover it." and no progress. Once unlocked it MUST show like any other unlocked row.

#### Scenario: Locked hidden row
- **GIVEN** `comeback` is locked
- **WHEN** the panel opens
- **THEN** its row reads "Hidden achievement" and does not show the name "Comeback"

### Requirement: Panel layout and input

The panel SHALL use design-system tokens, scale with resolution and stay inside the safe area. Rows MUST be at least 64 reference pixels high and the Back button at least 44×44 px. The list MUST scroll by mouse wheel, scroll bar and touch drag. Back MUST close the panel and return to the menu; Escape MAY do the same as an optional shortcut. The panel MUST NOT depend on hover or right-click for any information or action.

#### Scenario: Close by Back
- **WHEN** the player taps Back
- **THEN** the panel closes and the main menu actions are shown

#### Scenario: Scroll by touch
- **GIVEN** more rows than fit on screen
- **WHEN** a touch player drags the list upward
- **THEN** the list scrolls and shows the later rows

#### Scenario: Smallest window
- **WHEN** the panel is open in a 1280×720 window
- **THEN** the title bar, the Back button and at least three full rows are visible without overlap
