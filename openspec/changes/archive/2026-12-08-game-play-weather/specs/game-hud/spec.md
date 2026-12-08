## MODIFIED Requirements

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

## ADDED Requirements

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
