# visitor-cars Specification

## Purpose

TBD - created by archiving change game-play-main-road-cars. Update Purpose after archive.

## Requirements

### Requirement: Car types and sizes

Day visitor cars SHALL come in at least two small car types, each carrying up to 4 visitors, and at least one large car type carrying up to 8 visitors. A group of 1 to 4 visitors MUST come in a small car, chosen at random from the small types. A group of 5 to 8 visitors MUST come in a large car, chosen at random from the large types. Each type has its own model, and every car takes one parking bay.

#### Scenario: Small group
- **WHEN** a day visitor group of 3 is given a car
- **THEN** the car is one of the small types

#### Scenario: Large group
- **WHEN** a day visitor group of 7 is given a car
- **THEN** the car is one of the large types

#### Scenario: Variety
- **WHEN** 200 groups of 1 to 4 visitors are given cars
- **THEN** every small car type appears at least once

### Requirement: Random car colours

Every car SHALL get a colour picked at random from a fixed car palette of at least six colours when it spawns, and MUST keep that colour until it leaves the map. The palette is part of the design system. The colours are picked from the game's seeded random stream, so a reloaded game gives the same cars the same colours.

#### Scenario: Colours vary
- **WHEN** 100 cars spawn on a season day
- **THEN** at least four different palette colours are seen

#### Scenario: Same colour all day
- **GIVEN** a red car parked at a lot in the morning
- **WHEN** its group leaves in the afternoon
- **THEN** the same car drives out in red

### Requirement: Cars enter at either end

Each day visitor car SHALL enter the map at one of the two ends of the main road, chosen at random with equal chance. The car leaves the map edge in time for its group to step out at its arrival time, never before 06:00. When the drive needs longer, the group arrives a little late.

#### Scenario: Both ends used
- **WHEN** a season day with 60 day visitor cars has passed
- **THEN** cars have entered at both ends of the main road

### Requirement: Cars pick a lot when they enter

When a car enters the map, it SHALL pick, among the connected parking lots with room, the one nearest by road from its entry end, and reserve a bay there at once. A lot has room when it has a free bay and the group fits under the lot's visitor capacity for the day. A reserved bay MUST NOT be given to another car. When no connected lot has room, the car MUST drive through.

#### Scenario: Nearest lot by road
- **GIVEN** two connected lots with room, one 300 m by road from the west end and one 900 m
- **WHEN** a car enters at the west end
- **THEN** it drives to the lot 300 m away and parks in the bay it reserved

#### Scenario: Reserved bays are not shared
- **GIVEN** a connected lot with one free bay
- **WHEN** two cars enter one after the other
- **THEN** the first reserves the bay and parks there, and the second drives through

### Requirement: Driving through

A car that finds no lot with room SHALL drive along the main road from its entry end to the other end and be removed there. Its group never arrives in the resort, and its members are added to the day's turned-away count. While driving, it MUST be visible on the road like any other car.

#### Scenario: No room
- **GIVEN** every connected lot is full
- **WHEN** a car with 4 visitors enters at the west end
- **THEN** it drives along the main road to the south end and is removed there, and the day's turned-away count rises by 4

### Requirement: Cars leave at either end

When a parked car's whole group has left the resort, the car SHALL leave its bay and drive along the roads to one of the two ends of the main road, chosen at random with equal chance, and be removed there.

#### Scenario: Leaving
- **WHEN** a group's last member gets back into the car in the afternoon
- **THEN** the car leaves its bay and is removed at one of the two ends of the main road

### Requirement: Cars are saved

Every car on the map SHALL be saved with the game: its group, model, colour, entry end, exit end, reserved lot and bay, state (driving in, parked, driving out or driving through) and position along its route. The day's turned-away count MUST be saved too. Loading MUST continue with the same cars where they were. A save from before this change MUST load with its cars given a random model that fits their group size and a random palette colour. Cars that were driving in count as having entered at the main road's west end, and every car leaves at a randomly chosen end.

#### Scenario: Round trip
- **WHEN** the player saves while one car is parked, one drives in and one drives through, and loads the save
- **THEN** each car has the same model, colour, state and position, and the turned-away count is unchanged

#### Scenario: Older save
- **WHEN** a save from before this change with parked cars is loaded
- **THEN** each parked car has a model that fits its group and a colour from the car palette

### Requirement: Car types told apart by shape

The Hatchback and Estate (the small types) and the Van (the large type) SHALL each be recognisable by shape alone at the default game camera distance: a short bonnet and steep tail for the Hatchback, a long roof to an upright tailgate for the Estate, and a tall one-box body for the Van. The models MUST look like everyday cars without any real brand, badge or lettering.

#### Scenario: Told apart by shape
- **WHEN** a Hatchback, an Estate and a Van in the same colour stand side by side and are viewed from the default game camera
- **THEN** each can be named from its silhouette alone

### Requirement: Detailed car models

Every car model SHALL show at its detailed level at least: a bonnet, wheel arches, a windscreen and side windows in dark, slightly reflective glass, head and tail lights, front and rear bumpers, door mirrors and four separate wheels with tyres and rims, with bevelled body edges. Every model MUST keep its type's length, width and roof height and stand on the ground at the centre of its footprint, facing its direction of travel.

#### Scenario: Parts up close
- **WHEN** a parked Estate is viewed from the game camera at 40 m
- **THEN** its bonnet, windscreen, side windows, mirrors, bumpers, lights and four wheels with rims are visible

#### Scenario: Same size as before
- **WHEN** the Van model is measured
- **THEN** it is 5.4 m long, 2.0 m wide and 2.4 m high, with its origin on the ground at the centre of its footprint

### Requirement: Car levels of detail and budgets

Every car model SHALL have a detailed level, a simplified level that keeps the body shape, the window band and the wheels, and a distant level, chosen per car by its distance to the camera. The detailed level MUST stay within 2,500 triangles including a roof load, the simplified level within 750 and the distant level within 120.

#### Scenario: Budget check
- **WHEN** the detailed Van with a roof box is measured
- **THEN** it has no more than 2,500 triangles, and its simplified level no more than 750

#### Scenario: Level by distance
- **WHEN** the camera moves away from a parked car until it is a few pixels long
- **THEN** the car is drawn with its distant level

### Requirement: Paint from the car palette

The body of every car SHALL be painted in the car's palette colour, while its glass, tyres, bumpers, lights and trim keep their own colours. All cars, whatever their colour or model, MUST be drawn with the one shared detail material and by instancing, with no material per colour and no unique texture.

#### Scenario: Paint and trim
- **WHEN** a red Hatchback is viewed up close
- **THEN** its body is `car-red`, its windows are dark and its tyres black

#### Scenario: One material
- **WHEN** cars in all eight palette colours and all three models are on screen
- **THEN** every car body is drawn with the same shared detail material

### Requirement: Roof loads

Some cars SHALL carry a roof box or a ski rack with skis, and none MUST carry both. A Van MAY carry a roof box but MUST NOT carry a ski rack. A car's roof load MUST follow from the car itself, so the same car shows the same roof load from arrival to departure and after a save is loaded, without being saved.

#### Scenario: Some cars loaded
- **WHEN** 100 cars have spawned on a season day
- **THEN** some carry a roof box, some carry a ski rack, and most carry neither

#### Scenario: Same load after loading
- **GIVEN** a parked Estate with a ski rack
- **WHEN** the player saves and loads the game
- **THEN** the same car still shows a ski rack

### Requirement: Car lights at night

A car SHALL show lit head lights in warm white at its front and lit tail lights in red at its back while it drives in, out or through and the night lights are on. A parked car MUST show no lit lights, and no car MUST show lit lights while the night lights are off. Car lights MUST NOT add real-time lights.

#### Scenario: Driving at night
- **WHEN** a car drives out of its lot at 18:30 in December after the night lights have come on
- **THEN** its head and tail lights are lit

#### Scenario: Parked at night
- **WHEN** a car stands in its bay at 21:00
- **THEN** none of its lights are lit

#### Scenario: Day
- **WHEN** a car drives in at 09:00
- **THEN** none of its lights are lit

### Requirement: Car and bus frame budget with full car parks

A scene with about 1,000 parked and driving cars and a shuttle line with 4 buses in view SHALL draw its cars and buses within 1.0 ms CPU and 1.0 ms GPU on the Medium quality tier, by day and at night, from the game camera at 150 m and at 350 m. The measured times, draw calls, batches and triangles MUST be recorded with the test results.

#### Scenario: Full car parks at night
- **GIVEN** four full Large parking lots of 240 bays, 40 cars on the road and a line with 4 buses
- **WHEN** the scene is drawn at 21:00 from the game camera at 150 m on the Medium tier
- **THEN** the cars and buses take no more than 1.0 ms CPU and 1.0 ms GPU, and the numbers are written to the test results
