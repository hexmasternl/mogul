## MODIFIED Requirements

### Requirement: Requirement checklist with live progress

The panel SHALL list every requirement of the offered area as a row with its goal sentence, a progress bar, the text "current / target", and a met or unmet icon. Status MUST NOT be shown by colour alone. Rows MUST update while the panel is open, without closing and reopening it.

#### Scenario: Live update
- **GIVEN** the panel is open and shows "1 / 2" for lifts
- **WHEN** the player finishes building a second lift
- **THEN** the row shows "2 / 2" with the met icon

#### Scenario: Goal sentence shown
- **WHEN** the panel is opened at the start of a new game
- **THEN** the lift row reads "Build 2 lifts (tow, chair or detachable)" and the reputation row reads "Reach a reputation of 40 (out of 100)"

### Requirement: Buy land button

The panel SHALL have a **Buy land** button of at least 44×44 reference pixels. It is enabled only when the purchase would be accepted. When it is disabled, the panel MUST show the reason as text: "Still needed:" followed by the missing phrase of every unmet requirement, or, with every requirement met, how much money is missing.

#### Scenario: Missing money
- **GIVEN** every requirement is met and the balance is Tl 700,000 against a price of Tl 750,000
- **WHEN** the panel is shown
- **THEN** Buy land is disabled and the panel says Tl 50,000 is missing

#### Scenario: Missing requirements named
- **GIVEN** Lower slopes is offered with 2 of 2 lifts, 2 of 3 slopes, 40 of 150 best daily skiers and reputation 31 of 40
- **WHEN** the panel is shown
- **THEN** Buy land is disabled and the panel says "Still needed: 1 more slope, 110 more daily skiers, reputation +9"

## ADDED Requirements

### Requirement: Expandable requirement help

Tapping or clicking a requirement row SHALL expand it to show the requirement's hint, and tapping or clicking it again MUST collapse it. At most one row is expanded at a time, and every row starts collapsed when the panel opens. Rows MUST NOT expand on hover, and each row header MUST be a hit target of at least 44×44 reference pixels.

#### Scenario: Expand
- **WHEN** the player taps the reputation row
- **THEN** it shows the reputation hint

#### Scenario: Collapse
- **GIVEN** the reputation row is expanded
- **WHEN** the player taps it again
- **THEN** the hint is hidden

#### Scenario: One at a time
- **GIVEN** the reputation row is expanded
- **WHEN** the player taps the slopes row
- **THEN** the slopes row is expanded and the reputation row is collapsed

#### Scenario: No hover
- **WHEN** the mouse pointer rests on a row without clicking
- **THEN** no row expands

### Requirement: Requirement action button

An expanded row SHALL show one action button of at least 44×44 reference pixels: **Open Build menu** for lift, slope and building requirements, and **Open Statistics** for daily skier and reputation requirements. Pressing it MUST close the Expansion panel and open that panel. Research requirements MUST show no action button.

#### Scenario: Slopes row opens the Build menu
- **GIVEN** the slopes row is expanded
- **WHEN** the player presses Open Build menu
- **THEN** the Expansion panel closes and the Build menu opens

#### Scenario: Reputation row opens Statistics
- **GIVEN** the reputation row is expanded
- **WHEN** the player presses Open Statistics
- **THEN** the Expansion panel closes and the Statistics panel opens

### Requirement: Live context in rows

The daily skiers row SHALL also show today's count of different visitors who rode a lift so far ("Today: 87"). The reputation row SHALL also show the reputation trend in words (rising, steady or falling). Both MUST update while the panel is open.

#### Scenario: Today's skiers
- **GIVEN** the best daily skier count is 120 and 87 different visitors rode a lift today
- **WHEN** the panel is shown
- **THEN** the daily skiers row shows "120 / 150" and "Today: 87"

#### Scenario: Reputation trend
- **GIVEN** the reputation is more than 1 point higher than 7 nights ago
- **WHEN** the panel is shown
- **THEN** the reputation row shows that the trend is rising

### Requirement: Panel fits with expanded rows

With a row expanded, the panel SHALL stay inside the screen and its body MUST scroll so that every row, the price and the buttons can be reached, at every window size from 1280×720 to 3840×2160 and every UI scale the settings allow.

#### Scenario: Small window
- **GIVEN** a 1280×720 window at the largest UI scale
- **WHEN** the player expands the last requirement row
- **THEN** the panel stays on screen and the Buy land button can be reached by scrolling
