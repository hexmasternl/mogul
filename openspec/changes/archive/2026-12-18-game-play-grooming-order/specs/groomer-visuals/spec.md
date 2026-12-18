## MODIFIED Requirements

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
