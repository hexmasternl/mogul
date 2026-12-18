## MODIFIED Requirements

### Requirement: Start bounds of a new game

A new game SHALL keep the camera focus inside the start bounds from the camera settings, on top of the play area, until progression sets wider bounds. The defaults are focus x 1800–2200 m, z 420–1350 m and heading 340°–20°. The south edge at z 420 m lets the camera reach the main road, which runs along z 465 m through the start area (game-play-main-road-cars). Pushing against an edge stops at it and slides along it; Ignore limits lifts the bounds.

#### Scenario: Pan towards the valley
- **WHEN** the player starts a new game and keeps panning south towards the valley
- **THEN** the focus stops at z = 420 m and does not go further south

#### Scenario: The main road is reachable
- **WHEN** the player starts a new game and taps Show road in the road tool
- **THEN** the focus reaches the main road point at z = 465 m

#### Scenario: Pan up the hill
- **WHEN** the player starts a new game and keeps panning north up the hill
- **THEN** the focus stops at z = 1350 m and does not go further north

#### Scenario: Slide along the valley edge
- **WHEN** the focus is at z = 420 m and the player pans diagonally south-east
- **THEN** the focus keeps moving east along z = 420 m until it reaches x = 2200 m

#### Scenario: Heading arc
- **WHEN** the player starts a new game and keeps rotating clockwise
- **THEN** the heading stops at 20°

#### Scenario: Start view inside the bounds
- **WHEN** the player starts a new game
- **THEN** the start view's focus point lies inside the start bounds

#### Scenario: Progression widens the bounds
- **WHEN** wider bounds are set on the camera during play
- **THEN** the focus can move beyond z = 1350 m up to the new bounds, still within the play area
