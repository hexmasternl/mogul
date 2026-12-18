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
