# weather-service Specification

## Purpose

The single source of weather in the game: seeded, believable mountain weather for every hour of the season and every height, the Top and Valley snow depths it builds up, and the snowfall it feeds to snow cover.

## Requirements

### Requirement: One source of weather

The game SHALL take all weather from one weather service. For any game date, hour and altitude it MUST give the air temperature, the feels-like temperature, the mean wind, the gusts, the wind direction, the cloud cover, the cloud base, the precipitation intensity and type, and the visibility. No other system invents weather.

#### Scenario: Asking for the weather
- **WHEN** any system asks for the weather at 1,800 m on 15 January at 11:00
- **THEN** the weather service answers with all of these values, and asking again for the same date, hour and altitude gives the same answer

### Requirement: Seasonal climate curve

Averaged over many seasons, the village (1,200 m on the reference mountain) SHALL follow the climate table of `docs/weather.md` §3: the monthly average high and low within 1.5 °C and the days with precipitation within 2 days per month. Values change smoothly day by day, with no jump on the first of a month. The coldest time of the season is around 30 January.

#### Scenario: Midwinter is coldest
- **WHEN** 200 seasons are generated from different seeds
- **THEN** the January average low in the village is between −10.5 °C and −7.5 °C, and the average daily temperature in late January is lower than in November and in April

#### Scenario: No jump at a month boundary
- **WHEN** the climate values for 31 December and 1 January are compared
- **THEN** their average highs differ by less than 0.5 °C

### Requirement: Temperature falls with height

The temperature SHALL drop by about 0.6 °C per 100 m of height above the village. Precipitation SHALL increase with height, so the upper mountain gets between 1.5 and 2 times the village's precipitation over a season.

#### Scenario: Upper mountain is colder
- **WHEN** the weather at 1,200 m and at 2,400 m is asked for the same hour
- **THEN** the temperature at 2,400 m is 7.2 °C ± 0.5 °C lower

#### Scenario: Upper mountain is snowier
- **WHEN** a whole season is generated
- **THEN** the fresh snow at 2,400 m is at least twice the fresh snow at 1,200 m

### Requirement: Daily temperature cycle

The temperature SHALL be lowest just before sunrise and highest between 14:00 and 15:00 game time. Clear skies make the daily range larger than cloudy skies.

#### Scenario: Afternoon is warmest
- **WHEN** the village temperatures of a clear day are read every hour
- **THEN** the lowest falls within the hour before sunrise and the highest between 14:00 and 15:00

#### Scenario: Cloud narrows the range
- **WHEN** a clear high-pressure day and an overcast frontal day in the same week are compared
- **THEN** the difference between high and low is larger on the clear day

### Requirement: Weather comes in multi-day patterns

Every day SHALL belong to one weather pattern: high pressure, front approaching, frontal snow, or showers after the front. Patterns last for their typical lengths from `docs/weather.md` §4 and follow each other through a transition table whose weights depend on the month. Hourly values within a pattern get small seeded variation.

#### Scenario: Patterns last several days
- **WHEN** a whole season is generated
- **THEN** high pressure spells last between 2 and 7 days, frontal snow between 1 and 2 days, and two consecutive days in the same pattern never have identical hourly values

#### Scenario: Snow follows a front
- **WHEN** a front approaching day ends
- **THEN** the next pattern is frontal snow

### Requirement: Precipitation type follows the freezing level

Precipitation SHALL fall as snow more than 200 m above the snow line, as sleet within 200 m of it, and as rain below it. The snow line is 300 m below the freezing level. Its intensity is light below 1 mm of water per hour, moderate from 1 to 4 mm and heavy above 4 mm.

#### Scenario: Rain in the valley, snow above
- **WHEN** it precipitates with the freezing level at 1,600 m
- **THEN** it rains at 1,200 m and snows at 2,400 m

### Requirement: Snow depth from precipitation

Each millimetre of water falling as snow SHALL add about 1 cm of snow at −2 °C, up to 1.5 cm in very cold air and down to about 0.7 cm near 0 °C. Rain adds no snow.

#### Scenario: Cold powder
- **WHEN** 10 mm of water falls as snow at −12 °C
- **THEN** about 15 cm of fresh snow is added

### Requirement: Wind grows with height and exposure

Mean wind SHALL come from the pattern, increase with height, and gusts SHALL be 1.3 to 1.8 times the mean wind. The wind direction is south-west ahead of a front and west to north-west behind it.

#### Scenario: Windier on top
- **WHEN** the wind at 1,200 m and at 2,800 m is asked for the same hour
- **THEN** the mean wind at 2,800 m is higher

### Requirement: Feels-like temperature

The feels-like temperature SHALL combine air temperature and wind, so wind makes it feel colder. At −10 °C with 40 km/h of wind it is about −20 °C.

#### Scenario: Wind chill
- **WHEN** the air is −10 °C and the mean wind 40 km/h
- **THEN** the feels-like temperature is between −22 °C and −18 °C

### Requirement: Visibility category

The weather service SHALL give the visibility in metres as the worst of clear air, falling snow by intensity, rain, and being inside the cloud, and report it as Good (more than 3 km), Moderate (1 to 3 km), Poor (200 m to 1 km) or Whiteout (below 200 m).

#### Scenario: Inside the cloud
- **WHEN** the cloud base is at 1,900 m and the weather at 2,400 m is asked
- **THEN** the visibility at 2,400 m is Whiteout

#### Scenario: Clear high pressure
- **WHEN** a high pressure day without cloud is asked at noon
- **THEN** the visibility is Good at every height

### Requirement: Weather is deterministic

A new game SHALL pick a random weather seed. The same seed, date, hour and altitude MUST always give the same weather, however and in whatever order the game reaches that hour. Looking at the forecast MUST NOT change the weather.

#### Scenario: Reload gives the same weather
- **WHEN** a game is saved before a snowstorm and loaded again
- **THEN** the same snowstorm arrives at the same hour with the same snowfall

#### Scenario: Forecast does not change the weather
- **WHEN** two games with the same seed run to the same day, and in one of them the forecast is opened every day
- **THEN** the weather of both games is identical

#### Scenario: Different games, different weather
- **WHEN** two new games are started
- **THEN** their weather seeds differ

### Requirement: Snow depths at Top and Valley

The weather service SHALL keep the snow depth at the top of the ski area and in the valley. A new game starts at 114 cm at the Top and 64 cm in the Valley. Each game hour crossed, fresh snow at each height adds to its depth, and the depth then settles or melts (see "Snow depths settle and melt"). Rain does not add to or remove from the depths in this version.

#### Scenario: Snowfall raises both depths
- **WHEN** 20 cm of fresh snow fall at the top and 8 cm in the valley over cold hours
- **THEN** the Top depth rises by 20 cm and the Valley depth by 8 cm

#### Scenario: Rain in the valley
- **WHEN** it rains in the valley at +2 °C and snows at the top
- **THEN** the Top depth rises and the Valley depth falls only by the melt of a +2 °C hour

### Requirement: Weather feeds snow cover

The weather service SHALL supply the snow cover's snowfall input with the snowfall rate at village height, in centimetres of new snow per game hour, 0 while it is not snowing there.

#### Scenario: Snow starts in the village
- **WHEN** a frontal snow day brings 2 cm of snow per hour to the village
- **THEN** the snow cover's snowfall rate is 2 cm per hour and falling snow is shown

### Requirement: Weather runs through the night

The weather SHALL keep advancing hour by hour while the night is fast-forwarded, and snow that falls during the night MUST add to the snow depths and the snow cover. When the game is paused, the weather does not advance.

#### Scenario: Overnight snow
- **WHEN** 12 cm of snow fall at the top between 21:00 and 08:00
- **THEN** the next morning the Top depth is 12 cm higher than at 21:00

#### Scenario: Paused game
- **WHEN** the game is paused for a minute of real time
- **THEN** the weather values and snow depths do not change

### Requirement: Weather is saved

A save SHALL contain the weather seed and the Top and Valley snow depths. Loading continues the same weather from the saved date and hour. Saves made before the weather service existed MUST load with a fixed weather seed and depths of 114 cm at the Top and 64 cm in the Valley.

#### Scenario: Older save
- **WHEN** a save from the version before the weather service is loaded
- **THEN** it loads without errors, the weather runs from the fixed seed, and the pill shows 114 cm Top and 64 cm Valley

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
