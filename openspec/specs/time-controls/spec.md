# time-controls Specification

## Purpose

How the player controls the speed of game time: the four game speeds, the paused start of a game, what keeps working while paused, the HUD speed control group and its keyboard shortcuts.

## Requirements

### Requirement: Games start paused

A new game and a game loaded from a save SHALL start at Pause. The speed MUST NOT be saved. The game clock MUST NOT move until the player picks Play, Fast, Faster or Fastest.

#### Scenario: New game waits for the player
- **WHEN** the player starts a new game and waits 30 real seconds without touching the time controls
- **THEN** the game clock still reads Sunday 1 November 2026, 08:00 and Pause is selected

#### Scenario: Continue starts paused
- **WHEN** the player continues a save written at Wednesday 9 December 2026, 14:37 while it ran at Fastest
- **THEN** the game clock reads Wednesday 9 December 2026, 14:37, Pause is selected and the clock does not move until a running speed is picked

### Requirement: Nothing is simulated while paused

While paused, no simulation step SHALL run: the clock, lifts, visitors, weather, snow, maintenance and money MUST all stay as they are. Running costs MUST NOT accrue while paused.

#### Scenario: Balance holds while paused
- **WHEN** a resort with a running lift is paused for 60 real seconds
- **THEN** the money balance, the game clock and every lift carrier position are the same before and after

### Requirement: Playing the game works while paused

While paused, the player SHALL still be able to move the camera, use every build tool to the end (including Confirm and Cancel), open and use menus and panels, and save. Build costs MUST be charged at once as at any other speed.

#### Scenario: Build a lift while paused
- **WHEN** the game is paused and the player builds a tow lift and confirms it
- **THEN** the lift is built, its build cost is deducted, and the game clock has not moved

#### Scenario: Save while paused
- **WHEN** the game is paused and the player saves from the Resort menu
- **THEN** the save completes and the game stays paused

### Requirement: Speed control group on the HUD

The HUD SHALL show a speed control group in the top-left corner, directly below the money pill and left-aligned with it, with five buttons from left to right: Pause, Play, Fast, Faster and Fastest. Each button MUST show an icon, have the accessible label of its speed, and a hit target of at least 44×44 reference pixels, with `space-2` between buttons.

#### Scenario: Group layout
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the speed control group lies directly below the money pill, left-aligned with it, and shows Pause, Play, Fast, Faster and Fastest from left to right, each at least 44×44 reference pixels

### Requirement: Selected speed is always visible

The selected speed SHALL always be shown on the HUD by the speed control group. The selected button MUST be marked by the `brand` fill and the 3px focus ring, so it is recognisable without relying on colour alone, and MUST report itself as selected to assistive technology.

#### Scenario: Selection marked
- **WHEN** the player selects Faster
- **THEN** only the Faster button shows the selected fill and ring, and it reports itself as selected

### Requirement: Keyboard shortcuts for speeds

As optional extras, Space SHALL toggle between Pause and the last running speed (Play when none was picked yet), and 1, 2, 3 and 4 SHALL select Play, Fast, Faster and Fastest. These shortcuts MUST do nothing while a text field has keyboard focus.

#### Scenario: Space resumes the last speed
- **WHEN** the game runs at Faster and the player presses Space twice
- **THEN** the first press selects Pause and the second selects Faster again

#### Scenario: Space on a new game
- **WHEN** a new game has just started and the player presses Space
- **THEN** Play is selected

#### Scenario: Number keys
- **WHEN** the game is paused and the player presses 4
- **THEN** Fastest is selected

#### Scenario: Typing does not change speed
- **WHEN** the resort name field has focus and the player types "1 4"
- **THEN** the field contains "1 4" and the selected speed has not changed

### Requirement: Speed is published to the game

The current speed and whether the game is paused SHALL be readable by other parts of the game, which MUST be told of every change in the same frame it happens.

#### Scenario: Paused state announced
- **WHEN** the player selects Pause
- **THEN** every listener to the speed is told, in the same frame, that the game is paused

### Requirement: HUD still fits with the speed control group

With the five-button speed control group and its factor labels, every HUD element SHALL stay fully visible and MUST NOT overlap any other element, at every window size from 1280×720 to 3840×2160, every aspect ratio from 4:3 to 21:9 and every UI scale the settings allow.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the speed control group, the money pill, the Resort, time, weather and visitors pills, the notification bar and the Build button are all fully visible and none of their bounds intersect

### Requirement: Speed control group follows the theme

The speed control group SHALL take its colours from the design tokens and MUST switch with the Day and Night themes in the same frame as the rest of the HUD.

#### Scenario: Theme change
- **WHEN** the theme changes to Night while the HUD is shown
- **THEN** the speed control group switches to its Night token colours in the same frame as the HUD pills

### Requirement: Five game speeds

The game SHALL offer five speeds: **Pause** (speed factor 0), **Play** (1), **Fast** (4), **Faster** (8) and **Fastest** (20). With the 15× daytime clock rate (`game-clock`) these give 15, 60, 120 and 300 game seconds per real second by day. The speed factor MUST scale the game time that passes per real second for the whole simulation, including movement, the daytime clock rate and the night fast-forward. The factors MUST be tunable values.

#### Scenario: One hour at Play
- **WHEN** the game clock reads 10:00 and 4 real minutes pass at Play
- **THEN** the game clock reads 11:00

#### Scenario: Fast
- **WHEN** the game clock reads 10:00 and 60 real seconds pass at Fast
- **THEN** the game clock reads 11:00

#### Scenario: Faster
- **WHEN** the game clock reads 10:00 and 60 real seconds pass at Faster
- **THEN** the game clock reads 12:00

#### Scenario: Fastest
- **WHEN** the game clock reads 10:00 and 60 real seconds pass at Fastest
- **THEN** the game clock reads 15:00

#### Scenario: Night at Fastest
- **WHEN** the game clock reaches 21:00 at Fastest
- **THEN** within 0.5 ± 0.25 real seconds the clock reads 08:00 the next morning

### Requirement: Fastest keeps the frame rate

At Fastest with 500 visitors in the resort, the simulation SHALL stay within the frame-time budgets of `docs/engine.md` §10 on the reference machine, without skipping steps.

#### Scenario: Busy resort at Fastest
- **WHEN** a resort with 500 visitors runs at Fastest for 60 real seconds on the reference machine
- **THEN** the simulation time per frame stays within the §10 budget and every due step has run

### Requirement: Same outcome at every speed

The simulation SHALL run the same fixed steps in the same order at every speed and MUST never skip a step, so the same actions and the same number of steps give the same game state whatever the speed and frame rate. Lift carriers, riders and skiers MUST NOT pass a station, queue entry or slope end without handling it, at any speed.

#### Scenario: Play and Fastest agree
- **WHEN** the same resort is built in two new games and one runs 10 game hours at Play while the other runs 10 game hours at Fastest
- **THEN** both end with the same game time, balance, visitor count, visitor positions and states, and lift states

#### Scenario: Same runs per visitor
- **WHEN** the same resort with the same visitors runs one game day at Play and one at Fastest
- **THEN** every visitor has made the same number of lift rides and runs in both

### Requirement: Picking a speed

A click or tap on a speed button SHALL select that speed at once. Nothing in the group MUST need hover, right-click or a keyboard.

#### Scenario: Tap Play
- **WHEN** the game is paused and the player taps Play
- **THEN** Play is selected and the game clock starts advancing at the Play rate

#### Scenario: Pause from Fastest
- **WHEN** the game runs at Fastest and the player clicks Pause
- **THEN** Pause is selected and no further simulation step runs

### Requirement: Speed buttons show their factor

Each running speed's button SHALL show its game-time factor as visible text (`15×`, `60×`, `120×`, `300×` with the default values), without hover. The factor MUST be derived from the speed factor and the daytime clock rate, so it stays correct when either is tuned. The Pause button MUST show only its icon.

#### Scenario: Factor labels
- **WHEN** the HUD is shown with the default factors
- **THEN** Play shows `15×`, Fast `60×`, Faster `120×` and Fastest `300×`, and Pause shows only its icon

#### Scenario: Tuned clock rate
- **WHEN** the daytime clock rate is tuned to 20 game seconds per simulation second
- **THEN** Play shows `20×` and Fastest shows `400×`
