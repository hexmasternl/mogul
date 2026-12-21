# visitor-injuries Specification

## Purpose

TBD - created by archiving change game-play-ski-patrol-rescue. Update Purpose after archive.

## Requirements

### Requirement: Injury roll per slope run

Each time a visitor starts skiing or boarding down a slope, the game SHALL decide once whether that visitor is injured on this run, with the injury chance for that visitor and slope. When injured, the injury MUST happen at a point along the slope chosen at random between its start and its end. The decision MUST depend only on the game's random state and simulated time, never on the frame rate or game speed.

#### Scenario: One roll per run
- **WHEN** a visitor skis the same slope three times
- **THEN** three injury decisions are made, one at the start of each run

#### Scenario: Same result at every game speed
- **GIVEN** two runs of the same saved game with the same commands, one at normal speed and one at the fastest speed
- **WHEN** both reach the end of the game day
- **THEN** the same visitors were injured at the same places

### Requirement: Injury chance

The injury chance of a run SHALL be a base chance of 0.013% multiplied by a skill factor and by the condition factors. The skill factor MUST be ×2.5 when the slope's colour is the hardest colour the visitor's skill allows, ×1 when it is one colour easier and ×0.6 when it is two or more colours easier, and a further ×1.5 for beginners.

#### Scenario: Expert on a black slope
- **GIVEN** an expert visitor, a black slope, no snowfall and no avalanche danger
- **WHEN** the chance of a run is computed
- **THEN** it is 0.013% × 2.5 = 0.0325%

#### Scenario: Beginner on a green slope in heavy snowfall
- **GIVEN** a beginner visitor, a green slope and a snowfall rate of 3 cm per hour
- **WHEN** the chance of a run is computed
- **THEN** it is 0.013% × 2.5 × 1.5 × 1.3

#### Scenario: Advanced visitor on a green slope
- **GIVEN** an advanced visitor and a green slope, no snowfall
- **WHEN** the chance of a run is computed
- **THEN** it is 0.013% × 0.6

#### Scenario: Typical resort rate
- **GIVEN** a resort with green, blue and red slopes and the usual mix of visitor skills
- **WHEN** 20,000 skier days are simulated without snowfall or avalanche danger
- **THEN** between 1 and 3 injuries per 1,000 skier days occurred

### Requirement: Conditions that raise the injury chance

The condition factors SHALL be: ×1.3 when the snowfall rate is 2 cm per game hour or more as the run starts; ×1.5 when the slope is exposed and its effective avalanche danger is 3 or more, where avalanche danger exists in the game; and the slope's surface factor, which MUST be 1.0 for every slope until a snow-surface model sets it.

#### Scenario: Considerable danger on an exposed slope
- **GIVEN** an intermediate visitor on a red, exposed slope with effective avalanche danger 3 and no snowfall
- **WHEN** the chance of a run is computed
- **THEN** it is 0.013% × 2.5 × 1.5

#### Scenario: No avalanche danger in the game yet
- **GIVEN** avalanche danger does not exist in the game
- **WHEN** the chance of a run on any slope is computed
- **THEN** no avalanche factor is applied

### Requirement: Severity

An injury SHALL be minor with a chance of 60% and moderate with a chance of 40%.

#### Scenario: Severity share
- **WHEN** 10,000 injuries are rolled
- **THEN** between 57% and 63% of them are minor and the rest moderate

### Requirement: Minor injury

A visitor with a minor injury SHALL finish the rest of the slope at half their normal speed and then stop skiing for the day. When a medical centre is built and the visitor can walk to it, they MUST walk there to be treated before going home; otherwise they go home directly. The rest of their group MUST carry on as before.

#### Scenario: Minor injury with a medical centre
- **GIVEN** a built medical centre
- **WHEN** a visitor gets a minor injury halfway down a slope
- **THEN** they ski the rest of the slope at half speed, walk to the medical centre, and go home after treatment without skiing again that day

#### Scenario: Minor injury without a medical centre
- **GIVEN** no medical centre is built
- **WHEN** a visitor gets a minor injury
- **THEN** they finish the slope at half speed and go home without skiing again that day

### Requirement: Moderate injury

A visitor with a moderate injury SHALL stop at the injury point and stay there, injured, until a patroller or the valley rescue reaches them. An alarm MUST be raised at the moment of the injury. The other members of the visitor's group MUST stop joining lift queues and head home as they do at the end of the skiing day.

#### Scenario: Injured visitor waits
- **WHEN** a visitor gets a moderate injury on a slope
- **THEN** they stay at the injury point and an alarm for a rescue is raised

#### Scenario: Group stops for the day
- **GIVEN** a group of three visitors skiing
- **WHEN** one of them gets a moderate injury
- **THEN** the other two stop joining lift queues and head home, finishing any ride or run they are on

### Requirement: Injury notifications

A moderate injury SHALL raise an Info notification titled "Skier injured on <slope name>" that carries the injury point as its world location, so it offers Show me. When no patroller is employed in the resort at that moment, the notification MUST be a Warning instead, and its message MUST say that no ski patrol is available and that patrollers are hired at a rescue station. Minor injuries MUST NOT raise a notification.

#### Scenario: Injury with patrol employed
- **GIVEN** one patroller is employed
- **WHEN** a visitor gets a moderate injury on a slope called "Waldabfahrt"
- **THEN** an Info notification "Skier injured on Waldabfahrt" with Show me is raised

#### Scenario: Injury without patrol
- **GIVEN** no patroller is employed
- **WHEN** a visitor gets a moderate injury
- **THEN** a Warning notification is raised that says no ski patrol is available

#### Scenario: Minor injury is silent
- **WHEN** a visitor gets a minor injury
- **THEN** no notification is raised

### Requirement: Injury statistics

The game SHALL count, per game day, the number of minor and moderate injuries. The counts MUST start at zero when the lifts open each day.

#### Scenario: Counting a day
- **GIVEN** two minor and one moderate injury today
- **WHEN** today's injury counts are read
- **THEN** they are 2 minor and 1 moderate, and they are 0 after the next day's lift opening

### Requirement: Injure a visitor for development

Development builds and the editor SHALL offer a Debug control "Injure a visitor" that gives a moderate injury to a random visitor who is skiing at that moment, at their current position. It MUST work by click and by tap and do nothing when no visitor is skiing. Release builds MUST NOT include it.

#### Scenario: Forcing an injury
- **GIVEN** a development build with visitors skiing
- **WHEN** the player taps "Injure a visitor"
- **THEN** one skiing visitor gets a moderate injury where they are and an alarm is raised

### Requirement: Saving injuries

A save SHALL hold every injured visitor with their severity, injury point and state, and today's injury counts. Loading MUST continue every injured visitor where they were. A save from before this change MUST load with no injured visitors and zero counts.

#### Scenario: Injured visitor survives save and load
- **GIVEN** a visitor lying injured on a slope
- **WHEN** the game is saved and loaded
- **THEN** the visitor still lies injured at the same point and the alarm is still open
