## MODIFIED Requirements

### Requirement: Snow depths at Top and Valley

The weather service SHALL keep the snow depth at the top of the ski area and in the valley. A new game starts at 114 cm at the Top and 64 cm in the Valley. Each game hour crossed, fresh snow at each height adds to its depth, and the depth then settles or melts (see "Snow depths settle and melt"). Rain does not add to or remove from the depths in this version.

#### Scenario: Snowfall raises both depths
- **WHEN** 20 cm of fresh snow fall at the top and 8 cm in the valley over cold hours
- **THEN** the Top depth rises by 20 cm and the Valley depth by 8 cm

#### Scenario: Rain in the valley
- **WHEN** it rains in the valley at +2 °C and snows at the top
- **THEN** the Top depth rises and the Valley depth falls only by the melt of a +2 °C hour

## ADDED Requirements

### Requirement: Snow depths settle and melt

For each game hour crossed and each height, when the air at that height is above 0 °C, the depth SHALL fall by the melt rate times the air temperature. When the air is at or below 0 °C and no snow fell that hour, the depth SHALL fall by the settling fraction of the current depth. A depth MUST NOT go below 0 cm. Both rates come from the balance parameters: melt 0.15 cm per °C per hour, settling 0.05 % per hour.

#### Scenario: Warm afternoon melts the valley
- **WHEN** the valley air is +4 °C for one game hour and the Valley depth is 64 cm
- **THEN** the Valley depth falls to 63.4 cm

#### Scenario: Dry cold day settles the snow
- **WHEN** the Top air stays below 0 °C and no snow falls for 24 game hours, starting at 114 cm
- **THEN** the Top depth is lower than 114 cm and higher than 112 cm

#### Scenario: Depth never negative
- **WHEN** the Valley depth is 0.2 cm and the valley air is +6 °C for one hour
- **THEN** the Valley depth is 0 cm

#### Scenario: Paused game
- **WHEN** the game is paused for a minute of real time on a warm afternoon
- **THEN** the snow depths do not change
