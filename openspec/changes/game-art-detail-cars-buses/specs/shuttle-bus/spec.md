## ADDED Requirements

### Requirement: Shuttle bus model

Every shuttle bus SHALL be drawn as a 12 m by 2.5 m coach-shaped bus in the resort's alpine blue (`brand`) with a white band along its sides and a light-grey roof, showing at its detailed level at least: a large windscreen, a row of side windows, a front and a middle door with visible seams, a destination board, wheel arches and a ski box at the back. Buses MUST stand on the road, face their direction of travel and stay as easy to select as before.

#### Scenario: Recognisable bus
- **WHEN** a bus stands at a stop and is viewed from the game camera at 40 m
- **THEN** its windscreen, side windows, door seams, destination board, ski box and wheel arches are visible, and it reads as a bus, not a car or a groomer

#### Scenario: Select by tap
- **WHEN** the player taps a bus on its line
- **THEN** its line's details panel opens

### Requirement: Bus levels of detail and budget

The shuttle bus SHALL have a detailed level within 4,000 triangles, a simplified level within 1,200 that keeps the body shape, the window band and the wheels, and a distant level within 150, chosen by distance to the camera, and MUST be drawn with the one shared detail material.

#### Scenario: Budget check
- **WHEN** the detailed bus is measured
- **THEN** it has no more than 4,000 triangles, and its simplified level no more than 1,200

#### Scenario: Level by distance
- **WHEN** the camera moves away from a bus until it is a few pixels long
- **THEN** the bus is drawn with its distant level

### Requirement: Bus lights in service

A bus SHALL show lit head lights, tail lights and destination board during service hours while the night lights are on, also while it stands at a stop. A bus waiting at the first stop outside service hours MUST show no lit lights, and no bus MUST show lit lights while the night lights are off. Bus lights MUST NOT add real-time lights.

#### Scenario: Evening service
- **WHEN** a bus runs its line at 17:45 in December after the night lights have come on
- **THEN** its head and tail lights and destination board are lit

#### Scenario: After service
- **WHEN** a bus waits at its first stop at 21:00
- **THEN** none of its lights are lit
