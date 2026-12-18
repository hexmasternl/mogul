# game-hud Specification

## Purpose

The always-visible status read-outs over the game world: the player's money, the weather and snow, and how many visitors are in the resort and on the slopes, readable at a glance with mouse or touch.

## Requirements

### Requirement: HUD shown during play

The Game scene SHALL show the HUD over the 3D world whenever a game is running. The HUD MUST NOT appear on the main menu.

#### Scenario: HUD on entering the game
- **WHEN** the player starts a new game from the main menu
- **THEN** the money pill, weather pill, visitors pill and Build button are visible in the Game scene

#### Scenario: No HUD on the main menu
- **WHEN** the player returns from the game to the main menu
- **THEN** none of the HUD elements are shown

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

HUD elements SHALL stay fully visible and MUST NOT overlap each other at any window size from 1280×720 to 3840×2160 and any aspect ratio from 4:3 to 21:9, at every UI scale the settings allow. The Home button and the camera controls' compass button count as HUD elements. The notification pill counts as a HUD element once it has appeared. It MUST shrink to fit the space between the money pill and the Resort pill rather than overlap them. When the top bar still overflows after its other short-row steps (compact weather and Goals pills, the notification pill on the second row, tight gaps), the visitors pill SHALL move to the right end of the second row, and it MUST move back once the top bar has room for it again.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the Home button, money pill, notification pill, Resort, Time, weather and visitors pills, the Build button and the compass button are all fully visible and none of their bounds intersect

#### Scenario: Visitors pill on the second row
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale and the top bar still overflows in the tight state
- **THEN** the visitors pill sits at the right end of the second row, the notification pill ends before it, and no element overlaps another

#### Scenario: Wide window
- **WHEN** the window is 2560×1080 (21:9) at a UI scale up to 115 % and the notification pill is shown
- **THEN** the notification pill stretches across the space between the money pill and the Resort pill, keeping a `space-4` gap to each

#### Scenario: Wide window at the largest scale
- **WHEN** the window is 2560×1080 (21:9) at the largest UI scale and the notification pill is shown
- **THEN** the notification pill moves to the second row because the reserved pill widths leave the centre slot too narrow, and no element overlaps another

### Requirement: Money pill shows the balance

The money pill SHALL show the player's current balance in Taler as `Tl` followed by a whole number with comma thousands separators, in the `figure` style with tabular digits. Balances of 100,000,000 or more MUST be shortened to one decimal and `M`.

#### Scenario: Starting balance
- **WHEN** a new game starts with a balance of 2,000,000 Taler
- **THEN** the money pill shows `Tl 2,000,000`

#### Scenario: Very large balance
- **WHEN** the balance is 123,456,789 Taler
- **THEN** the money pill shows `Tl 123.5 M`

### Requirement: Negative balance is marked

A negative balance SHALL be shown with a leading minus sign and a warning icon, so it is recognisable without relying on colour.

#### Scenario: Overdraft
- **WHEN** the balance is −3,200 Taler
- **THEN** the money pill shows `−Tl 3,200` with a warning icon

### Requirement: Income flash

When the balance increases, the money pill SHALL flash its background in the `ember` colour for at most one second. A decrease MUST NOT flash. Increases closer together than one second produce at most one flash per second.

#### Scenario: Sale
- **WHEN** a lift pass is sold and the balance rises
- **THEN** the money pill flashes `ember` once and returns to its normal colour within one second

#### Scenario: Spending
- **WHEN** the balance falls because something is built
- **THEN** the money pill updates its figure without a flash

### Requirement: Weather pill shows temperature and snow depths

The weather pill SHALL show, from the weather service, a sky condition icon, the current air temperature in the village in whole degrees Celsius, the mean wind at mid-mountain in whole km/h, and the snow depth at the top of the ski area and in the valley in whole centimetres, top first. Each snow figure MUST carry a visible label (Top, Valley) or icon pair that tells them apart without hover. The sky icon is one of sun, partly cloudy, cloudy, snow, rain or fog.

#### Scenario: Winter day
- **WHEN** the village temperature is −4.3 °C, the snow at the top is 114.4 cm and in the valley 63.6 cm
- **THEN** the weather pill shows `−4 °C` and the snow depths `114 cm` (Top) and `64 cm` (Valley), in that order

#### Scenario: Bare valley
- **WHEN** there is no snow in the valley
- **THEN** the valley figure shows `0 cm`

#### Scenario: Windy snow
- **WHEN** it snows in the village and the mean wind at mid-mountain is 32.6 km/h
- **THEN** the weather pill shows the snow icon and `33 km/h`

#### Scenario: Values from the weather service
- **WHEN** the weather service's village temperature changes from −4 °C to −7 °C
- **THEN** the weather pill shows `−7 °C` within half a second of real time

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

### Requirement: HUD follows the theme

HUD elements SHALL take their colours from the design tokens and MUST switch with the Day and Night themes in the same frame as the rest of the UI.

#### Scenario: Night skiing
- **WHEN** the theme changes to Night while the HUD is shown
- **THEN** the pills, notification bar and Build button switch to their Night token colours in the same frame

### Requirement: Weather pill opens the weather panel

The weather pill SHALL be one button with a hit target of at least 44×44 reference pixels. Tapping or clicking it opens the weather panel, and tapping or clicking it again closes the panel. Hovering MUST NOT open anything.

#### Scenario: Tap the pill
- **WHEN** the player taps the weather pill
- **THEN** the weather panel opens

#### Scenario: Hover
- **WHEN** the mouse rests over the weather pill without clicking
- **THEN** nothing opens

### Requirement: HUD still fits with the wider weather pill

With the sky icon and wind added to the weather pill, every HUD element SHALL stay fully visible and MUST NOT overlap any other element, at every window size from 1280×720 to 3840×2160, at every aspect ratio from 4:3 to 21:9 and at every UI scale the settings allow.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale and the pill shows `−12 °C`, `65 km/h`, `999 cm` and `999 cm`
- **THEN** the Resort, Time, Weather and Visitors pills, the money pill, the notification bar and the Build button are all fully visible and none of their bounds intersect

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

### Requirement: HUD figures keep their width

Each changing figure on the money, weather and visitors pills SHALL reserve the width of its template, its widest expected text with `0` for every digit, measured with the widest digit of the figure's font. A pill's width MUST NOT change because a figure's value changed. Templates: money `−Tl 00,000,000`, temperature `−00 °C`, wind `000 km/h`, each snow depth `000 cm`, each visitor count `00,000`.

#### Scenario: Visitor count gains a digit
- **WHEN** the Resort figure goes from `9` to `10` to `1,000`
- **THEN** the visitors pill's width stays the same

#### Scenario: Temperature drops
- **WHEN** the village temperature goes from `−1 °C` to `−12 °C`
- **THEN** the weather pill's width stays the same

#### Scenario: Snow and wind change
- **WHEN** the wind goes from `9 km/h` to `12 km/h` and the Top snow depth from `98 cm` to `102 cm`
- **THEN** the weather pill's width stays the same

#### Scenario: Balance changes digits
- **WHEN** the balance goes from `Tl 9,980` to `Tl 10,020` to `Tl 2,000,000`
- **THEN** the money pill's width stays the same

### Requirement: Money pill reserves its warning icon

The money pill SHALL keep the room for its negative-balance warning icon while the balance is positive, leaving it empty, so the pill's width MUST NOT change when the balance crosses zero.

#### Scenario: Balance goes negative
- **WHEN** the balance falls from `Tl 1,200` to `−Tl 3,200`
- **THEN** the warning icon appears and the money pill's width stays the same

#### Scenario: Balance recovers
- **WHEN** the balance rises from `−Tl 3,200` to `Tl 800`
- **THEN** the warning icon disappears and the money pill's width stays the same

### Requirement: HUD figures align right

Every reserved numeric HUD figure SHALL be right-aligned inside its reserved width, so its last digit and the caption next to it stay in place while the value changes. Text read-outs such as the time MUST stay left-aligned.

#### Scenario: Short value in a wide slot
- **WHEN** the Slopes figure shows `7` in a slot reserved for `00,000`
- **THEN** the `7` sits at the right end of the slot

### Requirement: Reserved widths follow the UI scale

Reserved widths SHALL be measured again whenever the figure's font size changes, including a change of the UI scale or the window resolution, so a figure's reservation always matches its template at the current size.

#### Scenario: UI scale changes
- **WHEN** the player changes the UI scale from 100% to 130% during play
- **THEN** each reserved figure's width matches its template measured at the new size, and every HUD element stays fully visible without overlapping another

### Requirement: Outgrown slots grow once

When a figure's value is wider than its template, its slot SHALL grow to fit the value and MUST keep that width for the rest of the session. A slot MUST NOT shrink back when the value becomes narrower again.

#### Scenario: Visitors beyond the template
- **WHEN** the Resort figure rises from `99,999` to `100,000` and later falls back to `900`
- **THEN** the visitors pill grows once when `100,000` is shown and keeps that width when `900` is shown

### Requirement: Only events change a pill's width

A HUD pill's width MUST change only on an event: a window resize, a UI scale change, the notification pill switching between its count and takeover states, the Goals badge being shown or hidden, a slot growing once for an outgrown value, or the short top bar steps (compact pills, second row, tight gaps). Updates of a figure's value MUST NOT change any pill's width.

#### Scenario: A minute of play
- **WHEN** the game runs at Fastest for one minute of real time without a window or UI scale change and every figure stays within its template
- **THEN** the money, weather, visitors and time pills keep the width they had at the start
