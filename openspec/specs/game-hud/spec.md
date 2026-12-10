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

The money pill SHALL sit in the top-left corner. The weather pill and the visitors pill SHALL sit side by side in the top-right corner, with the visitors pill nearest the right edge. Each is inset from the screen edges by the `space-6` token and lies inside the safe area.

#### Scenario: Corner placement
- **WHEN** the HUD is shown at 1920×1080
- **THEN** the money pill's top-left corner is 24 reference pixels from the top and left of the safe area, and the visitors pill's top-right corner is 24 reference pixels from the top and right of the safe area, with the weather pill directly to its left

#### Scenario: Notched screen
- **WHEN** the reported safe area is smaller than the screen
- **THEN** every pill lies fully inside the safe area

### Requirement: HUD fits every supported window shape

HUD elements SHALL stay fully visible and MUST NOT overlap each other at any window size from 1280×720 to 3840×2160 and any aspect ratio from 4:3 to 21:9, at every UI scale the settings allow. The notification pill counts as a HUD element once it has appeared. It MUST shrink to fit the space between the money pill and the Resort pill rather than overlap them.

#### Scenario: Narrow window
- **WHEN** the window is 1440×1080 (4:3) at the largest UI scale
- **THEN** the money pill, notification pill, Resort, Time, weather and visitors pills and the Build button are all fully visible and none of their bounds intersect

#### Scenario: Wide window
- **WHEN** the window is 2560×1080 (21:9) and the notification pill is shown
- **THEN** the notification pill stretches across the space between the money pill and the Resort pill, keeping a `space-4` gap to each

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

The visitors pill SHALL show two whole numbers with comma thousands separators: the visitors in the resort, counting every visitor present including those in their accommodation, and the visitors on the slopes, counting those skiing, queueing for or riding a lift. Each MUST carry a visible label (Resort, Slopes).

#### Scenario: Busy morning
- **WHEN** 1,240 visitors are in the resort, of whom 380 are skiing, queueing or riding a lift
- **THEN** the visitors pill shows `1,240` labelled Resort and `380` labelled Slopes

#### Scenario: Night
- **WHEN** all visitors are in their accommodation
- **THEN** the Resort figure shows the number of guests and the Slopes figure shows `0`

### Requirement: HUD values stay current

Each HUD figure SHALL reflect a change in the resort state within half a second of real time, at every game speed.

#### Scenario: Visitor count changes
- **WHEN** ten more visitors arrive in the resort
- **THEN** the Resort figure shows the new total within half a second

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
