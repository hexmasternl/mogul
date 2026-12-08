## ADDED Requirements

### Requirement: Reservoir water

A built reservoir SHALL hold up to 30,000 m³ of water, start full, and refill at 150 m³ per game hour up to its capacity. Water used by its cannons MUST be taken from it, and its level MUST never go below 0.

#### Scenario: New reservoir
- **WHEN** a reservoir has just been built
- **THEN** it holds 30,000 m³ of water

#### Scenario: Refill
- **WHEN** a reservoir holds 10,000 m³ and no cannon runs for 10 game hours
- **THEN** it holds 11,500 m³

### Requirement: Cannons make snow only when it is cold enough

A cannon SHALL run only while the wet-bulb temperature at its height is −2 °C or colder and its line's plan allows it. Its output share MUST be 25% at −2 °C, rising linearly to 100% at −10 °C or colder. At full output a cannon makes 40 m³ of snow and uses 20 m³ of water per game hour; both scale with the output share.

#### Scenario: Too warm
- **WHEN** the wet-bulb temperature at a cannon's height is −1 °C
- **THEN** the cannon does not run, makes no snow and uses no water

#### Scenario: Colder makes more snow
- **WHEN** one cannon runs for one game hour at a wet-bulb temperature of −2 °C and another at −10 °C
- **THEN** the first makes 10 m³ of snow and the second 40 m³

### Requirement: Made snow goes to its own slope

The snow a line makes SHALL add to the made snow of its own slope only, by the snow volume divided by the slope's area. Other slopes MUST not change.

#### Scenario: One line on one of two slopes
- **WHEN** a line of 12 cannons on a 18,000 m² slope runs at full output for one game hour and a second slope has no line
- **THEN** the first slope's made snow grows by about 2.7 cm and the second slope's made snow stays 0 cm

### Requirement: Cannons stop without water

When a reservoir cannot supply all its running cannons, the available water SHALL be shared evenly and their output reduced to match. At 0 m³ all its cannons MUST stop, and they MUST run again once it has refilled.

#### Scenario: Empty reservoir
- **WHEN** a reservoir is empty and its 12 cannons could run at full output for one game hour
- **THEN** they share the 150 m³ of refill water and make 300 m³ of snow instead of 480 m³, and the reservoir stays at 0 m³
### Requirement: Snowmaking plan per slope

Each line SHALL have a plan: Off, Base layer or Maintain. A new line starts on Base layer. Off never runs. Base layer runs whenever it is cold enough and the slope's snow base is below 60 cm. Maintain runs when it is cold enough, between 18:00 and 08:00, and the slope's snow base is below 80 cm.

#### Scenario: Base layer reaches its target
- **WHEN** a line on Base layer has brought its slope's snow base to 60 cm
- **THEN** its cannons stop

#### Scenario: Maintain waits for night
- **WHEN** a line is on Maintain, it is −8 °C wet-bulb and the time is 14:00
- **THEN** its cannons do not run, and they start at 18:00 if the slope's snow base is below 80 cm

#### Scenario: Off
- **WHEN** a line is set to Off at −15 °C
- **THEN** its cannons do not run

### Requirement: Slope snow base

Every built slope SHALL have a snow base: the natural snow at its lowest point plus its made snow. Natural snow at a height MUST be interpolated linearly between the Valley depth at the village reference height and the Top depth at the highest point of the ski area, clamped to that range, plus the new snow from `snow-cover`.

#### Scenario: Low slope
- **WHEN** the Valley depth is 20 cm, the Top depth 60 cm, no new snow has fallen, and a slope's lowest point is at the village reference height with 15 cm of made snow
- **THEN** the slope's snow base is 35 cm

### Requirement: Thin snow closes a slope

A slope whose snow base is below 30 cm SHALL be closed for thin snow: visitors MUST not choose it for a run, and visitors already on it finish their run. When its snow base reaches 30 cm again it MUST open again. Each closing and reopening MUST raise a player notification naming the slope.

#### Scenario: Closed for thin snow
- **WHEN** a slope's snow base drops to 20 cm
- **THEN** the slope is closed, visitors stop choosing it and a notification says it is closed for too little snow

#### Scenario: Made snow reopens it
- **WHEN** a closed slope's cannons bring its snow base to 30 cm
- **THEN** the slope opens again, visitors can choose it and a notification says it is open again

### Requirement: Placeholder temperature until the weather service

Until the weather service exists, a placeholder SHALL supply the temperature: the village air temperature is −4 °C at the start, it is 0.65 °C colder per 100 m above the village reference height, and the wet-bulb temperature is 1 °C below the air temperature. Development builds and the editor MUST offer Debug controls to set the village temperature from −20 to +10 °C and the natural Valley and Top depths; release builds MUST NOT include them.

#### Scenario: Higher is colder
- **WHEN** the village temperature is −4 °C and a cannon stands 400 m above the village reference height
- **THEN** the wet-bulb temperature at the cannon is −7.6 °C

#### Scenario: Release build
- **WHEN** the game is built as a release build
- **THEN** the temperature and snow depth Debug controls are not present

### Requirement: Snowmaking running cost

Each running cannon SHALL cost Tl 30 per game hour at full output, scaled by its output share, and each reservoir Tl 10 per game hour while it stands. These costs MUST accrue with simulated time and be booked once per game hour as a separate Snowmaking amount, apart from the other running costs, following the `running-costs` rules for part hours, overdraft and game speed. The game MUST keep the Snowmaking total for today and for this season, which starts on 1 November.

#### Scenario: One cold night hour
- **WHEN** one reservoir and 10 cannons at full output run for one game hour
- **THEN** a Snowmaking booking of Tl 310 is taken from the balance, separately from the other running costs

#### Scenario: Same at any speed
- **WHEN** the same snowmaking runs for 10 game hours at normal speed and at a higher game speed
- **THEN** the Snowmaking totals and the made snow are the same in both runs

### Requirement: Reservoir details

Tapping or clicking a built reservoir while no build tool is active SHALL open its details panel with the common facts from `structure-details`, its water level in m³ and percent, its refill rate, how many of its cannons run now out of how many are connected, and the Snowmaking cost today and this season. The values MUST update while the panel is open, and all its pipelines MUST be drawn on the terrain while it is selected.

#### Scenario: Open the reservoir
- **WHEN** the player taps a reservoir with 12 connected cannons, 8 of them running, holding 15,000 m³
- **THEN** the panel shows 15,000 m³ (50%), 150 m³ per hour, 8 of 12 cannons running, and today's and this season's Snowmaking cost

### Requirement: Cannon line details

Tapping or clicking any cannon of a line SHALL select the line and open its details panel with the slope's name, the number of cannons, the pipeline length, its reservoir, the plan, the made snow, natural snow and snow base in whole centimetres, and the slope's state ("Open" or "Closed: too little snow") as text with an icon, never by colour alone.

#### Scenario: Thin snow shown
- **WHEN** the player opens the panel of a line whose slope is closed for thin snow
- **THEN** the panel shows "Closed: too little snow" with an icon

### Requirement: Changing the plan from the panel

The line panel SHALL show the plan as an Off / Base layer / Maintain control whose segments are each at least 44×44 px and work by a single tap or click, with nothing needing hover or right-click. Choosing a segment MUST change the plan at once.

#### Scenario: Switch plan by touch
- **WHEN** a touch player taps a cannon and then taps Maintain in its panel
- **THEN** the line's plan is Maintain and the control shows it selected

### Requirement: Snowmaking is saved

A save SHALL contain every reservoir with its position, rotation, floor height and water level, every line with its slope, reservoir, cannon positions, pipeline, plan and made snow, the snowmaking cost accrued in the current hour, and the Snowmaking totals for today and this season. Continuing the saved game MUST give the same state, and a save made before this change MUST load with no snowmaking.

#### Scenario: Save mid-night
- **WHEN** a game with a reservoir at 12,000 m³ and a line on Maintain with 25 cm of made snow is saved and continued
- **THEN** the reservoir holds 12,000 m³, the line is on Maintain and its slope has 25 cm of made snow

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** it loads with no reservoirs and no lines, and every slope has 0 cm of made snow
