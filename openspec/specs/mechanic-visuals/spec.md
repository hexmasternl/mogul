# mechanic-visuals Specification

## Purpose

Defines how mechanics and their snowmobiles look and move in the world, so the player can see maintenance happening: parked at the garage, riding to a lift, getting off and on, and working at the top station.

## Requirements

### Requirement: Parked snowmobiles

Each employed mechanic's snowmobile SHALL be shown parked on their garage's forecourt while the mechanic is idle there, using the snowmobile model, with each snowmobile in its own parking spot.

#### Scenario: Two mechanics at home
- **WHEN** a garage has 2 idle mechanics
- **THEN** 2 snowmobiles stand side by side on its forecourt without overlapping the groomers

### Requirement: Riding

While a mechanic travels, a mechanic figure seated on their snowmobile SHALL move along the simulated route, on the terrain surface, facing the direction of travel. The figure MUST sit at the snowmobile model's seat point without passing through the cowling. The snowmobile's lamps MUST be lit while it moves and unlit while parked. Positions MUST be interpolated between simulation steps so it moves smoothly at any frame rate.

#### Scenario: On the way
- **WHEN** a mechanic rides from the garage to a top station
- **THEN** the figure and snowmobile move smoothly over the ground towards the station, nose first, with the figure on the seat and the headlight lit

#### Scenario: Parked at the station
- **WHEN** the mechanic has stopped at the top station and is working
- **THEN** the parked snowmobile's headlight and tail light are unlit

### Requirement: Getting off, working and getting on

At the top station the figure SHALL get off and stand beside the station, play a working pose while the work lasts, and get back on before riding off. The snowmobile MUST stay parked beside the station meanwhile, without overlapping the station.

#### Scenario: Servicing
- **WHEN** a mechanic is servicing a lift
- **THEN** the figure stands at the top station in a working pose next to the parked snowmobile

### Requirement: Recognisable as a mechanic

The mechanic figure SHALL be the worker of the `staff-figures` capability, in the bright red work suit with silver reflective bands, so it is told apart from visitors and from ski instructors at the default camera distance. The figure MUST sit on the snowmobile while riding and stand while working, and MUST NOT be hidden when the camera is near enough to see the lift stations.

#### Scenario: Seen at the station
- **WHEN** the camera shows a top station at the default distance while a mechanic works there
- **THEN** the red mechanic figure and the snowmobile are visible

#### Scenario: Not mistaken for an instructor
- **GIVEN** a mechanic riding past a ski garden with instructors
- **WHEN** the camera is at its default distance
- **THEN** the mechanic is red and the instructors are orange
