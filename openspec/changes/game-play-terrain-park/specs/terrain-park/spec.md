## ADDED Requirements

### Requirement: A park is a lane on a slope

A terrain park SHALL be a lane along one side (left or right, seen downhill) of a stretch of one built slope. The lane MUST be 20 to 40 m wide, at least 100 m long measured along the centre line, and lie inside the slope's outline. The part of the slope beside the lane MUST stay at least 15 m wide. No 30 m stretch inside the lane may be steeper than 25°. A slope MUST hold at most one park. The park MUST NOT change the slope's colour, zones or connections.

#### Scenario: Valid lane
- **GIVEN** a built blue slope 50 m wide and 400 m long whose steepest 30 m stretch is 18°
- **WHEN** a 25 m wide lane is laid on its right side from 50 m to 300 m along the slope
- **THEN** the park is valid and the slope stays blue with the same zones

#### Scenario: Too little room left
- **GIVEN** a built slope 40 m wide
- **WHEN** a 30 m wide lane is laid on it
- **THEN** the park is invalid because only 10 m of the slope stays free

#### Scenario: Too steep
- **GIVEN** a built red slope with a 27° stretch
- **WHEN** a lane is laid over that stretch
- **THEN** the park is invalid as too steep

#### Scenario: One park per slope
- **GIVEN** a slope that already has a park
- **WHEN** a second park is laid on it
- **THEN** the park is invalid

### Requirement: Features and their levels

A park SHALL hold features of these kinds, each with a minimum skill level and a footprint along the lane:

| Feature | Minimum level | Length along the lane | Width |
| --- | --- | --- | --- |
| Box | Novice | 8 m | 3 m |
| Kicker S | Novice | 10 m | 6 m |
| Rail | Intermediate | 10 m | 3 m |
| Kicker M | Intermediate | 16 m | 8 m |
| Kicker L | Advanced | 24 m | 10 m |
| Halfpipe | Advanced | 120 m | 18 m |

A feature MUST lie entirely inside its park's lane, point downhill along the lane, and keep a gap of at least 15 m along the lane to the next feature (30 m after a Kicker L). A Halfpipe MUST only stand in a lane at least 25 m wide where every 30 m stretch under it is between 12° and 20°. A park holds at most one Halfpipe.

#### Scenario: Features too close
- **GIVEN** a park with a Kicker M ending 120 m along the lane
- **WHEN** a Box is placed starting 128 m along the lane
- **THEN** the Box is invalid because the gap is under 15 m

#### Scenario: Halfpipe needs a wide lane
- **GIVEN** a 20 m wide park lane
- **WHEN** a Halfpipe is placed in it
- **THEN** the Halfpipe is invalid

### Requirement: Which visitors ride the park

Each time a visitor starts down a slope that has an open park, the game SHALL decide once whether the visitor rides the park lane. Snowboarders of novice level and above MUST ride it with a chance of 70 %; skiers of intermediate level and above with a chance of 25 %; beginners never. A visitor who rides the park follows the lane over its stretch and uses every feature whose minimum level is at or below their own, in order; they pass features above their level beside them. Visitors who do not ride the park MUST keep to the free part of the slope beside the lane over that stretch. The draw MUST come from the simulation's seeded random source, so the same seed and inputs give the same choices.

#### Scenario: Novice snowboarder
- **GIVEN** a park with a Box, a Kicker S and a Kicker L
- **WHEN** a novice snowboarder rides the park
- **THEN** they use the Box and the Kicker S and pass the Kicker L

#### Scenario: Beginner stays out
- **WHEN** a beginner skis a slope with a park
- **THEN** they keep to the free part of the slope and never enter the lane

#### Scenario: Share over many runs
- **WHEN** 1,000 intermediate snowboarders start down a slope with an open park
- **THEN** between 65 % and 75 % of them ride the park lane

### Requirement: Park shape

Each park SHALL have a shape from 0 to 100. A new park and a park that has just been shaped MUST have shape 100. Shape MUST drop by 8 at the end of every game day and by 1 for every 25 feature uses, and never below 0.

#### Scenario: A day without shaping
- **GIVEN** a park at shape 100 that had 50 feature uses during the day
- **WHEN** the day ends and the park is not shaped that night
- **THEN** its shape is 90

### Requirement: Park shaping plan

Each park SHALL have a shaping plan: Every night, Every other night or Never. A new park starts on Every night. A park due for shaping MUST be shaped at 02:00 game time: its shape becomes 100 and its shaping cost is booked once through running costs. The shaping cost MUST be Tl 2,000 plus Tl 10 per metre of lane length, rounded to whole Taler. Every other night means the park is shaped on the night after a night it was not shaped. A closed park MUST NOT be shaped.

#### Scenario: Nightly shaping
- **GIVEN** a 300 m park at shape 60 on the Every night plan
- **WHEN** 02:00 passes
- **THEN** its shape is 100 and Tl 5,000 is booked as a running cost

#### Scenario: Never
- **GIVEN** a park on the Never plan
- **WHEN** a night passes
- **THEN** no shaping cost is booked and its shape is unchanged by the night

### Requirement: Park rating

Each park SHALL have a rating from 0 to 100, recomputed whenever its features, shape or open state change:

- size = min(1, lane length ÷ 400 m)
- variety = (distinct kinds among Kicker, Box, Rail and Halfpipe + distinct kicker sizes) ÷ 7
- count = min(1, number of features ÷ 8)
- rating = round(100 × (0.3 × size + 0.45 × variety + 0.25 × count) × (0.5 + 0.5 × shape ÷ 100))

A park with no features MUST rate 0. A closed park MUST rate 0.

#### Scenario: A full park
- **GIVEN** an open 400 m park at shape 100 with Kicker S, M and L, a Box, a Rail, a Halfpipe and two more features
- **WHEN** its rating is computed
- **THEN** the rating is 100

#### Scenario: Worn park
- **GIVEN** the same park at shape 0
- **WHEN** its rating is computed
- **THEN** the rating is 50

#### Scenario: Empty park
- **WHEN** an open park has no features
- **THEN** its rating is 0

### Requirement: Opening and closing a park

A park SHALL be open or closed; a new park is open. A closed park MUST NOT be ridden: every visitor skis the full slope as if it had no park. Closing the slope MUST also close its park for visitors.

#### Scenario: Closed park
- **GIVEN** a slope with a closed park
- **WHEN** a snowboarder skis the slope
- **THEN** they do not ride the lane or use any feature

### Requirement: Park details

Tapping or clicking a park lane or one of its features SHALL select the park and open its details panel, showing: the slope's name, lane length and width, each feature with its minimum level, the rating with size, variety, count and shape, the shaping plan, park runs today and feature uses today. The panel MUST offer Add feature, Remove feature (for the chosen feature in the list), Open or Close, the shaping plan choice and Demolish park. Demolish and Remove feature MUST ask for confirmation. Nothing in the panel may depend on hover or right-click.

#### Scenario: Open details by tap
- **WHEN** the player taps a kicker in a park
- **THEN** the park's details panel opens with that kicker highlighted in the feature list

#### Scenario: Demolish
- **WHEN** the player confirms Demolish park
- **THEN** the lane and all its features are removed, no money is refunded, and the slope is skied as before

### Requirement: Parks follow their slope

When a slope with a park is removed, its park and features SHALL be removed with it.

#### Scenario: Slope removed
- **GIVEN** a slope with a park and three features
- **WHEN** the slope is removed
- **THEN** no park or feature of that slope remains

### Requirement: Parks are saved

Parks SHALL be saved and loaded with the game: their slope, side, stretch and width, features with their kind and position, shape, shaping plan, the every-other-night state and open state. A save made before parks existed MUST load with no parks.

#### Scenario: Round trip
- **GIVEN** a park with a Halfpipe and two kickers at shape 72 on Every other night
- **WHEN** the game is saved and loaded
- **THEN** the park, its features, shape 72 and the plan are restored and its rating is the same

#### Scenario: Old save
- **WHEN** a save from the previous format version is loaded
- **THEN** it loads with no parks and no error
