## ADDED Requirements

### Requirement: Groomers drive their night run

During the night, each groomer SHALL be drawn following its planned run: from its parking spot on the garage forecourt to the slope's start zone, along the slope's centre line to its end zone, on to the next slope, and back to its parking spot. It MUST sit on the terrain surface, face its direction of travel, and its position MUST be interpolated between simulation steps so it moves smoothly at any frame rate. By 08:00 every groomer MUST stand on its parking spot.

#### Scenario: Back by morning
- **WHEN** the clock reaches 08:00 after a night run
- **THEN** every groomer stands on its garage's forecourt spot

#### Scenario: Idle groomer
- **GIVEN** a groomer with no slope in tonight's run
- **THEN** it stays parked all night

### Requirement: Groomer lights

A groomer away from its parking spot SHALL show two headlights lighting the snow ahead and an amber beacon on its cab. Parked groomers MUST show no lights.

#### Scenario: Lights on the slope
- **WHEN** a groomer is grooming a slope at night
- **THEN** its headlights light the snow ahead and its beacon flashes

### Requirement: Corduroy after grooming

A slope groomed in the last night SHALL show a corduroy surface, fine stripes along its centre line, from 08:00 until 21:00 that day. Afterwards it MUST look packed, as before.

#### Scenario: Morning corduroy
- **WHEN** the morning comes after a slope was groomed
- **THEN** the slope shows corduroy stripes, and slopes not groomed that night don't

### Requirement: Moguls are visible

A slope at mogul level 1, 2 or 3 SHALL show a bump pattern on its surface that is clearly larger and denser at each higher level, without changing the slope's geometry. A slope at level 0 MUST show no bumps.

#### Scenario: Levels look different
- **WHEN** slopes at mogul levels 1 and 3 are seen side by side from the default camera distance
- **THEN** the level 3 slope shows clearly larger bumps
