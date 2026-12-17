## ADDED Requirements

### Requirement: Cars drive at real road speed at Play

Visitor cars SHALL move on screen at a real-world speed of about 80 km/h on roads and about 10 km/h inside parking lots by day at Play. Cars MUST keep advancing by game (calendar) time, at a game-time speed equal to the real-world speed divided by the daytime clock rate (`game-clock`). The real-world speeds MUST be tunable values, and the game speed factor MUST scale them like all other movement.

#### Scenario: Car on the road at Play
- **GIVEN** a visitor car on a straight road by day
- **WHEN** 10 real seconds pass at Play
- **THEN** the car has moved about 222 m (80 km/h ± 10%)

#### Scenario: Car in a lot at Play
- **GIVEN** a visitor car driving inside a parking lot by day
- **WHEN** 10 real seconds pass at Play
- **THEN** the car has moved about 28 m (10 km/h ± 10%)

#### Scenario: Faster speeds
- **GIVEN** a visitor car on a straight road by day
- **WHEN** 1 real second passes at Fast, at Faster and at Fastest
- **THEN** the car has moved about 4, 8 and 20 times the distance it moves in 1 real second at Play

#### Scenario: Tuned clock rate
- **WHEN** the daytime clock rate is tuned to 20 game seconds per simulation second
- **THEN** a car on a straight road still moves about 22 m per real second by day at Play

### Requirement: Car drive times follow the car speed

Every drive time derived from the car speed (the planned drive before a group's arrival, the late-arrival correction, the drive-through estimate and leaving the map) SHALL use the same game-time speeds as the cars' movement.

#### Scenario: Arrival on time from the far end
- **GIVEN** a day visitor group arriving at 08:00 whose car enters at the main road end farthest from its lot
- **WHEN** the morning runs
- **THEN** the car leaves the map edge early enough that the group gets out at its lot at its arrival time

#### Scenario: Car during the night fast-forward
- **GIVEN** a visitor car on the road at 06:30
- **WHEN** the night fast-forward runs to 08:00
- **THEN** the car has moved 90 game minutes of driving at its game-time speed
