## MODIFIED Requirements

### Requirement: Recognisable as a mechanic

The mechanic figure SHALL be the worker of the `staff-figures` capability, in the bright red work suit with silver reflective bands, so it is told apart from visitors and from ski instructors at the default camera distance. The figure MUST sit on the snowmobile while riding and stand while working, and MUST NOT be hidden when the camera is near enough to see the lift stations.

#### Scenario: Seen at the station
- **WHEN** the camera shows a top station at the default distance while a mechanic works there
- **THEN** the red mechanic figure and the snowmobile are visible

#### Scenario: Not mistaken for an instructor
- **GIVEN** a mechanic riding past a ski garden with instructors
- **WHEN** the camera is at its default distance
- **THEN** the mechanic is red and the instructors are orange
