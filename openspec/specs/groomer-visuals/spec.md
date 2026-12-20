# groomer-visuals Specification

## Purpose

TBD - created by archiving change game-play-piste-grooming. Update Purpose after archive.

## Requirements

### Requirement: Groomers drive their night run

From 19:00 until 08:00, each groomer SHALL be drawn following its planned run: from its parking spot on the garage forecourt to the slope's start zone, along the slope's centre line to its end zone, on to the next slope, and back to its parking spot. When several groomers share a slope, each MUST drive its own lane: the slope's width split into equal strips, the groomer following the centre of its strip, parallel to the centre line. It MUST sit on the terrain surface, face its direction of travel, and its position MUST be interpolated between simulation steps so it moves smoothly at any frame rate. By 08:00 every groomer MUST stand on its parking spot.

#### Scenario: Back by morning
- **WHEN** the clock reaches 08:00 after a night run
- **THEN** every groomer stands on its garage's forecourt spot

#### Scenario: Idle groomer
- **GIVEN** a groomer with no slope in tonight's run
- **THEN** it stays parked all night

#### Scenario: Shared slope
- **GIVEN** a 60 m wide slope shared by 2 groomers
- **WHEN** both groom it
- **THEN** one drives 15 m to the left of the centre line and the other 15 m to the right, side by side

### Requirement: Groomer lights

A groomer away from its parking spot SHALL show two headlights lighting the snow ahead and an amber beacon on its cab, and the lenses of its own model MUST glow: the headlights and the work lights on the roof bar white, the tail lights red and the beacon lens amber. Parked groomers MUST show no lights and no glowing lens.

#### Scenario: Lights on the slope
- **WHEN** a groomer is grooming a slope at night
- **THEN** its headlights light the snow ahead, its beacon flashes, and its head, work, tail and beacon lenses glow

#### Scenario: Parked groomer
- **WHEN** a groomer stands on its parking spot at 22:00
- **THEN** it shows no light and none of its lenses glows

### Requirement: Corduroy after grooming

A slope SHALL show a corduroy surface, fine stripes along its centre line, from the moment its grooming ends until 19:00 the next day. Afterwards it MUST look packed, as before.

#### Scenario: Morning corduroy
- **WHEN** the morning comes after a slope was groomed
- **THEN** the slope shows corduroy stripes, and slopes not groomed that night don't

### Requirement: Moguls are visible

A slope at mogul level 1, 2 or 3 SHALL show a bump pattern on its surface that is clearly larger and denser at each higher level, without changing the slope's geometry. A slope at level 0 MUST show no bumps.

#### Scenario: Levels look different
- **WHEN** slopes at mogul levels 1 and 3 are seen side by side from the default camera distance
- **THEN** the level 3 slope shows clearly larger bumps

### Requirement: Groomers are seen setting out

Because the run starts at 19:00, before the night is fast-forwarded at 21:00, the groomers SHALL be seen leaving their garages and grooming at the normal game speed during those two game hours.

#### Scenario: Evening at normal speed
- **WHEN** the clock reaches 19:00 with slopes to groom and the game at normal speed
- **THEN** the groomers leave their forecourts at once and can be followed driving and grooming until 21:00

### Requirement: Groomers and visitors pass each other

Groomers and visitors still on a slope SHALL pass through each other: a groomer MUST NOT stop, slow down or change its route for a visitor, and a visitor MUST NOT steer around, stop for or bounce off a groomer.

#### Scenario: Visitor on a slope being groomed
- **GIVEN** a visitor skiing down a slope at 19:20
- **WHEN** a groomer grooms that slope at the same time
- **THEN** both keep their own route and speed and neither is blocked
