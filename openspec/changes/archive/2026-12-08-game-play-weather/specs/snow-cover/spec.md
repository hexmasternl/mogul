## MODIFIED Requirements

### Requirement: A single snowfall input

Snow cover SHALL be driven by one snowfall input: the snowfall rate, in centimetres of new snow per game hour, where 0 means it is not snowing. The weather service supplies it with the snowfall rate at village height, so a new game starts with whatever the weather is at its first hour.

#### Scenario: No snowfall at start
- **WHEN** a new game starts and the weather service gives no snowfall in the village at that hour
- **THEN** the snowfall rate is 0, no snow is falling, and only the standing snow cover is shown

#### Scenario: Weather brings snow
- **WHEN** the weather service gives 1.5 cm of snow per hour in the village
- **THEN** the snowfall rate is 1.5 cm per hour, falling snow is shown and snow builds up

### Requirement: Snowfall controls for development

Development builds and the editor SHALL offer Debug controls to start snowfall at a chosen rate, to stop it, to hand control back to the weather, and to reset the built-up snow to the standing cover. While a Debug rate or stop is set, it overrides the weather service's snowfall. The controls work by click and by tap. Release builds MUST NOT include them.

#### Scenario: Try snowfall by hand
- **WHEN** a developer starts snowfall from the Debug controls in a development build, and later chooses reset
- **THEN** snow falls and builds up, and after the reset only the standing snow cover is shown

#### Scenario: Back to the weather
- **WHEN** a developer has stopped snowfall from the Debug controls during a frontal snow day and then hands control back to the weather
- **THEN** the snowfall rate follows the weather service again

#### Scenario: Release build
- **WHEN** the game is built as a release build
- **THEN** the snowfall Debug controls are not present
