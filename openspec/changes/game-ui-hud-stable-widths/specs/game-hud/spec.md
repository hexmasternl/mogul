## ADDED Requirements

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

## MODIFIED Requirements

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
