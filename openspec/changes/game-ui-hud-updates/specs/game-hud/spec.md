## MODIFIED Requirements

### Requirement: HUD placement

A round Home button SHALL sit in the top-left corner, with the money pill directly to its right, separated by the HUD gap. The weather pill and the visitors pill SHALL sit side by side in the top-right corner, with the visitors pill nearest the right edge. Each is inset from the screen edges by the `space-6` token and lies inside the safe area.

#### Scenario: Corner placement
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the Home button's top-left corner is 24 reference pixels from the top and left of the safe area, the money pill sits directly to its right, and the visitors pill's top-right corner is 24 reference pixels from the top and right of the safe area, with the weather pill directly to its left

#### Scenario: Notched screen
- **WHEN** the reported safe area is smaller than the screen
- **THEN** the Home button and every pill lie fully inside the safe area

#### Scenario: No bottom-left Main menu button
- **WHEN** the HUD is shown during play
- **THEN** there is no Main menu button in the bottom-left corner, and the Home button is the only HUD control that leads to the main menu

### Requirement: HUD fits every supported window shape

HUD elements SHALL stay fully visible and MUST NOT overlap each other at any window size from 1280×720 to 3840×2160 and any aspect ratio from 4:3 to 21:9, at every UI scale the settings allow. The Home button and the camera controls' compass button count as HUD elements. The notification pill counts as a HUD element once it has appeared. It MUST shrink to fit the space between the money pill and the Resort pill rather than overlap them.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the Home button, money pill, notification pill, Resort, Time, weather and visitors pills, the Build button and the compass button are all fully visible and none of their bounds intersect

#### Scenario: Wide window
- **WHEN** the window is 2560×1080 (21:9) and the notification pill is shown
- **THEN** the notification pill stretches across the space between the money pill and the Resort pill, keeping a `space-4` gap to each

### Requirement: Visitors pill shows resort and slope counts

The visitors pill SHALL show two whole numbers with comma thousands separators, taken from the running simulation: the visitors in the resort, counting every visitor present including those in their accommodation, and the visitors on the slopes, counting those skiing, queueing for or riding a lift. Each MUST carry a visible label (Resort, Slopes). The figures MUST NOT come from a fixed placeholder while a game is running.

#### Scenario: Busy morning
- **WHEN** 1,240 visitors are in the resort, of whom 380 are skiing, queueing or riding a lift
- **THEN** the visitors pill shows `1,240` labelled Resort and `380` labelled Slopes

#### Scenario: Night
- **WHEN** all visitors are in their accommodation
- **THEN** the Resort figure shows the number of guests and the Slopes figure shows `0`

#### Scenario: Visitors arrive in a running game
- **WHEN** a game runs at Play with an open lift and slope and the first visitors arrive and start skiing
- **THEN** the Resort and Slopes figures rise above `0` and match the simulation's counts within half a second of real time

#### Scenario: Night fast-forward
- **WHEN** the night is fast-forwarded and visitors leave for their accommodation
- **THEN** the Slopes figure falls to `0` within half a second of the last skier leaving the slopes

### Requirement: HUD values stay current

Each HUD figure SHALL reflect a change in the resort state within half a second of real time, at every game speed, including the night fast-forward.

#### Scenario: Visitor count changes
- **WHEN** ten more visitors arrive in the resort
- **THEN** the Resort figure shows the new total within half a second

#### Scenario: Snow depth changes
- **WHEN** the Top snow depth changes from 114 cm to 112 cm because snow melted
- **THEN** the weather pill shows `112 cm` (Top) within half a second, and the weather panel shows the same value

## ADDED Requirements

### Requirement: Home button asks before leaving

The Home button SHALL be round, show a home icon, and have a hit target of at least 44×44 reference pixels. A click or tap on it MUST open a confirmation dialog titled "Return to the main menu?" with the text "Your resort will be saved." and the buttons **Cancel** and **Main menu**, each at least 44×44 reference pixels. The game MUST be paused while the dialog is open. Hovering MUST NOT open anything.

#### Scenario: Paused while asking
- **WHEN** the player taps the Home button
- **THEN** the dialog opens and the game clock does not advance while it is open

#### Scenario: Hover
- **WHEN** the mouse rests over the Home button without clicking
- **THEN** no dialog opens

### Requirement: Answering the leave dialog

In the Home confirmation dialog, Main menu SHALL save the resort and then show the main menu, as leaving for the main menu does (`save-game`). Cancel, Esc, or a tap on the dimmed area outside the dialog SHALL close it and return the game to the speed it had before the Home button was tapped. When the save fails and the player chooses to stay, the game MUST also return to that speed.

#### Scenario: Confirm leaving
- **WHEN** the player taps the Home button and then Main menu
- **THEN** the resort is saved and the main menu appears

#### Scenario: Cancel
- **WHEN** the game runs at Fast, the player taps the Home button and then Cancel
- **THEN** the dialog closes, nothing is saved by it, and the game runs at Fast again

#### Scenario: Esc or tap outside
- **WHEN** the dialog is open and the player presses Esc, or taps the dimmed area outside the dialog
- **THEN** the dialog closes and the game returns to its previous speed

#### Scenario: Save fails
- **WHEN** the player confirms Main menu, the save fails and the player chooses to stay
- **THEN** the game stays in the Game scene and returns to the speed it had before the Home button was tapped
