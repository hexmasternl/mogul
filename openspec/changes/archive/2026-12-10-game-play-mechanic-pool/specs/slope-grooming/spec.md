## MODIFIED Requirements

### Requirement: Night grooming run

At 19:00, after drivers are assigned (`maintenance-mechanics`), the game SHALL plan one grooming run for the groomers that have a driver, for the night up to 08:00. Groomers without a driver MUST stay parked. The candidates are the slopes with grooming on, ordered by oldest last groomed date first, then higher mogul level, then lower slope id. Each candidate MUST go to the driven groomer that can groom it, finishes it earliest and can still get back to its garage by 08:00. Drives are straight over the map at 15 km/h; a groomer starts at its garage at 19:00, or later when its driver rides in from another garage. A candidate that fits no groomer MUST be skipped for the night, and the next candidates MUST still be tried. The run MUST be the same for the same game state, whatever the game speed or frame rate.

#### Scenario: Oldest first
- **GIVEN** one driven standard groomer with time for one slope, slope A last groomed on 1 December and slope B on 3 December
- **WHEN** the night run is planned
- **THEN** slope A is groomed and slope B is not

#### Scenario: Small slope fills the gap
- **GIVEN** one driven groomer with 1 hour left, a 2 ha slope groomed longest ago and a 1 ha slope next to it
- **WHEN** the night run is planned
- **THEN** the 2 ha slope is skipped and the 1 ha slope is groomed

#### Scenario: Too big for one garage
- **GIVEN** a resort with 1 garage whose 2 groomers can't finish all slopes with grooming on in one night
- **WHEN** several nights pass
- **THEN** each night the slopes groomed longest ago are groomed first, and slopes that miss a night keep ageing

#### Scenario: Not enough drivers
- **GIVEN** 4 groomers and 3 mechanics free at 19:00
- **WHEN** the night run is planned
- **THEN** at most 3 groomers groom slopes and 1 stays parked

#### Scenario: No mechanics
- **GIVEN** a garage with 2 groomers and no mechanics
- **WHEN** the night passes
- **THEN** no slope is groomed

#### Scenario: No garage
- **GIVEN** a resort with slopes and no Maintenance garage
- **WHEN** the night passes
- **THEN** no slope is groomed

### Requirement: Mogul warning

Each morning at 08:00 the game SHALL raise one Warning notification when one or more slopes with grooming on reached mogul level 1 that morning, naming the first slope and how many others there are. A slope with grooming off MUST NOT raise it, and a slope MUST NOT raise it again before it has been groomed. Show me MUST move the camera to the first slope. The message MUST give the first matching reason for the first slope:

1. no Maintenance garage is built: build one;
2. the slope is black and there is no winch groomer: convert a groomer;
3. on a night the slope was skipped, a groomer able to groom it stood parked without a driver: hire more mechanics, saying how many groomers had no driver last night, with an **Open Staff** action;
4. otherwise: build another maintenance garage for more groomers.

#### Scenario: Short of mechanics
- **GIVEN** 4 groomers and 2 mechanics, and a slope with grooming on that the 2 running groomers couldn't reach for 5 nights
- **WHEN** it reaches mogul level 1
- **THEN** the warning says to hire more mechanics, says 2 of 4 groomers had no driver last night, and offers Open Staff

#### Scenario: Short of groomers
- **GIVEN** 2 groomers, 3 mechanics, every groomer driven every night, and a slope with grooming on that wasn't reached for 5 nights
- **WHEN** it reaches mogul level 1
- **THEN** the warning says to build another maintenance garage for more groomers and has no Open Staff action

#### Scenario: Open Staff
- **WHEN** the player taps Open Staff on the warning
- **THEN** the Staff panel opens

#### Scenario: Mogul piste on purpose
- **GIVEN** a slope with grooming switched off
- **WHEN** it reaches mogul level 1
- **THEN** no notification is raised

#### Scenario: Several slopes in one morning
- **WHEN** 3 slopes with grooming on reach mogul level 1 on the same morning
- **THEN** exactly one notification is raised, naming one slope and "2 other slopes"
