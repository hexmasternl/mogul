# daylight-cycle Specification

## Purpose

The sun's position for the game date and time at the reference latitude, the sunrise, sunset and twilight times derived from it, and how they light the scene.

## Requirements

### Requirement: Sun position from date and time

The sun's elevation and azimuth SHALL be calculated for the current game date and time at 46° north. The calculation MUST use the game clock convention of local solar time plus 30 minutes, or plus 90 minutes in summer time. Sunrise and sunset MUST be when the sun's centre is 0.833° below the horizon, and civil dawn and dusk when it is 6° below.

#### Scenario: Start of the season
- **WHEN** the date is 1 November 2026
- **THEN** sunrise is 07:09 and sunset 17:18, each within 3 minutes

#### Scenario: Shortest day
- **WHEN** the date is 21 December 2026
- **THEN** sunrise is 08:09 and sunset 16:47, each within 3 minutes, and the sun's noon elevation is 21° within 1°

#### Scenario: Summer time
- **WHEN** the date is 28 March 2027
- **THEN** sunrise is 07:20 and sunset 19:52, each within 3 minutes

### Requirement: Sun light follows the sun

The scene's sun light SHALL shine from the calculated sun direction. Its intensity MUST rise with the sun's elevation, and it MUST give no direct light while the sun is below the horizon. Its colour MUST warm towards the golden-hour tint while the sun is below about 10° elevation.

#### Scenario: Morning sun from the south-east
- **WHEN** the game time is 10:00 on 1 December 2026
- **THEN** the sun light comes from the south-east, from below 20° elevation, and casts shadows

#### Scenario: After sunset
- **WHEN** the game time is 20:00 on 1 November 2026
- **THEN** the sun light gives no direct light

### Requirement: Ambient light and sky follow daylight

The ambient light and the sky SHALL brighten and darken with the sun's elevation. The scene is at its night level while the sun is more than 6° below the horizon, blends through twilight between −6° and 0°, and is at full day level once the sun is clearly up. The scene MUST stay readable at night: terrain, lifts and buildings are dim but visible.

#### Scenario: Dark evening
- **WHEN** the game time is 20:30 on 1 November 2026
- **THEN** the ambient light and sky are at their night level and the terrain is still visible

#### Scenario: Twilight
- **WHEN** the sun is 3° below the horizon
- **THEN** the ambient light lies between its night and day levels

### Requirement: Lighting changes smoothly

The lighting SHALL change smoothly as time passes, including during the night fast-forward. It MUST be interpolated between simulation steps, so the light never visibly jumps from one step to the next.

#### Scenario: Night fast-forward
- **WHEN** the clock fast-forwards from 21:00 to 08:00
- **THEN** the scene goes from dark through dawn twilight to morning light without a cut

### Requirement: Later sunrise in midwinter

Because the sun times depend on the date, the light SHALL come later in the morning and fade earlier in the afternoon towards 21 December, and the days SHALL lengthen again afterwards.

#### Scenario: December evening
- **WHEN** the game time is 17:00 on 21 December 2026
- **THEN** the sun is below the horizon and the sun light gives no direct light

#### Scenario: November evening
- **WHEN** the game time is 17:00 on 1 November 2026
- **THEN** the sun is above the horizon and the sun light gives direct light
