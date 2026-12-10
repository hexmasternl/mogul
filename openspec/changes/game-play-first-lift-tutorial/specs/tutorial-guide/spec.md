## ADDED Requirements

### Requirement: Tutorial runs

A tutorial SHALL be played as a run: an ordered list of steps, a current step, and the set of tutorial actions the player has done since the run started. At most one run MUST be active at a time. A run MUST NOT pause the game, change the game speed, block input to the game, dim the screen or change the player's money.

#### Scenario: Game keeps running
- **GIVEN** a running game at normal speed
- **WHEN** a tutorial run starts
- **THEN** the game speed stays normal and the camera, HUD and build menu all still respond

#### Scenario: One run at a time
- **GIVEN** an active run at step 4
- **WHEN** a new run of the same tutorial starts
- **THEN** the old run ends and the new run is at step 1

### Requirement: Steps complete from tutorial actions

Each step SHALL name the tutorial action that completes it. A step MUST complete only when its action is in the run's set of done actions; actions done before the run started MUST NOT count. When the current step completes, the run SHALL move to the next step at once, and that step MUST also complete at once if its action is already in the set. A step that waits for nothing (a closing card) completes when the player chooses its button.

#### Scenario: Action completes the current step
- **GIVEN** an active run whose current step waits for "build row opened"
- **WHEN** the player opens the build row
- **THEN** the step completes and the next step becomes current

#### Scenario: Action done out of order
- **GIVEN** an active run at step 6 (draw a slope), and the player built an apartment during this run
- **WHEN** the player builds a slope
- **THEN** step 6 completes, step 7 (build an apartment) completes at once, and step 8 becomes current

#### Scenario: Earlier actions do not count
- **GIVEN** a game that already has a lift built before the run started
- **WHEN** the run reaches the step "place the top station"
- **THEN** the step stays current until the player builds a lift during the run

### Requirement: Guide card

While a run is active, the Game scene SHALL show a guide card anchored to a screen edge inside the safe area, with the step's title, an instruction of one or two sentences, "Step N of M" (as text, not only as dots), a **Skip tutorial** button and a collapse control. Every button on the card MUST be at least 44×44 reference pixels. The card MUST follow the Day and Night themes and the design tokens.

#### Scenario: Card content
- **WHEN** a run is at step 2 of 9
- **THEN** the card shows the step's title and instruction, "Step 2 of 9", Skip tutorial and a collapse control

#### Scenario: Card advances
- **WHEN** the current step completes
- **THEN** the card shows the next step's title, instruction and number

### Requirement: Collapsed chip

The collapse control SHALL fold the guide card into a small chip on the same edge reading "Tutorial N/M", at least 44×44 reference pixels. Tapping or clicking the chip MUST open the card again. Collapsing MUST NOT end the run, and highlights MUST stay shown while collapsed.

#### Scenario: Collapse and reopen
- **WHEN** the player collapses the card at step 3 and later taps the chip
- **THEN** the chip reads "Tutorial 3/9" while collapsed, and the card returns at step 3

### Requirement: The guide never covers the controls a step needs

At every supported window shape (4:3 to 21:9, 1280×720 to 3840×2160) and every UI scale, the guide card and chip MUST NOT overlap the Build button, the build row, the active build tool's step bar or its Confirm, Back and Cancel buttons, or the HUD pills. The card MUST NOT need hover to show any of its content.

#### Scenario: Card beside the tool step bar
- **GIVEN** the window is 1280×720 at UI scale 130%
- **WHEN** the tow lift build tool is in step 1 with its step bar shown
- **THEN** the guide card and the step bar's Confirm and Cancel buttons do not overlap

### Requirement: Highlights

Each step SHALL name the UI control it needs, if any. While that step is current, the control MUST get a highlight: a ring around its bounds and a pointer arrow toward it, visible without relying on colour. The highlight MUST NOT take pointer input, and it MUST follow the control when the layout changes.

#### Scenario: Tap through the highlight
- **WHEN** the player taps the highlighted Build button
- **THEN** the build row opens as if no highlight were there

### Requirement: Highlight falls back to the revealing control

When the control a step needs is not shown, the highlight SHALL move to the control that reveals it, and back to the needed control once it is shown.

#### Scenario: Highlight the hidden option's opener
- **GIVEN** the current step needs the Lifts option and the build row is folded
- **THEN** the Build button is highlighted
- **WHEN** the player opens the build row
- **THEN** the highlight moves to the Lifts option

### Requirement: Show me

A step MAY name a spot on the map. Such a step's card SHALL show a **Show me** button (at least 44×44 reference pixels) that moves the camera to that spot, and while the step is current a marker MUST be shown on the terrain there with a text label. The marker is advice only: it MUST NOT block or change placement, and any valid spot completes the step.

#### Scenario: Move to the suggested spot
- **WHEN** the player chooses Show me on the base station step
- **THEN** the camera moves to the suggested base station spot and a labelled marker is shown there

#### Scenario: Other spots count
- **WHEN** the player confirms a base station 300 m from the marker
- **THEN** the step completes

### Requirement: Skip with confirmation

Choosing **Skip tutorial** SHALL ask "Skip the tutorial?" with **Skip** and **Keep going** buttons. Skip MUST end the run, remove the card, chip, highlights and markers, and set the "Tutorial on new games" preference to Off. Keep going MUST return to the card at the same step. Escape MUST act as Keep going.

#### Scenario: Skip
- **WHEN** the player chooses Skip tutorial and then Skip
- **THEN** the run ends, no guide card, highlight or marker is shown, and the preference is Off

#### Scenario: Keep going
- **WHEN** the player chooses Skip tutorial and then Keep going
- **THEN** the card is shown at the same step

### Requirement: Finishing a run

When the last step completes, the run SHALL end, the card, highlights and markers MUST be removed, and the "Tutorial on new games" preference MUST be set to Off.

#### Scenario: Finish
- **WHEN** the player chooses Finish on the closing card
- **THEN** the run ends and the preference is Off

### Requirement: Tutorial on new games preference

The Settings panel SHALL offer **Tutorial on new games** with On and Off as tappable options. The default MUST be On, and a missing or invalid saved value MUST fall back to On. The value MUST be saved with the player's other preferences, apart from any resort save.

#### Scenario: First launch
- **WHEN** the game starts with no saved settings
- **THEN** Tutorial on new games is On

#### Scenario: Turn it back on
- **GIVEN** the player skipped the tutorial before
- **WHEN** the player sets Tutorial on new games to On and starts a new game
- **THEN** the tutorial starts

### Requirement: Replay from the Resort menu

The Resort menu SHALL have a **Tutorial** entry with an icon and its label, at least 44 reference pixels tall. Choosing it MUST start a new run of the first-lift tutorial at step 1 in the current game, replacing any active run, whatever the preference says.

#### Scenario: Replay in an existing resort
- **GIVEN** a resort with three lifts and no active run
- **WHEN** the player chooses Resort menu, then Tutorial
- **THEN** the guide card is shown at step 1, and the lift steps wait for a lift built during this run

### Requirement: Runs are saved

An active run (tutorial id, current step, done actions, collapsed or not) SHALL be saved with the game and restored on load, with its highlights and card at the same step. A game with no active run MUST save none. A save from before this change MUST load with no active run, and loading a game MUST NOT start a run by itself.

#### Scenario: Resume after Continue
- **GIVEN** a game saved during a run at step 6
- **WHEN** the player continues that game
- **THEN** the guide card is shown at step 6

#### Scenario: Older save
- **WHEN** a save from the previous format version is loaded
- **THEN** it loads with no active run and no guide card
