## ADDED Requirements

### Requirement: Follow a target

The camera SHALL be able to follow a target, such as a selected visitor: while following, the focus point MUST move smoothly and frame-rate independently to the target's ground position every frame, and zoom, rotate and tilt MUST keep working. Any pan input (drag, keyboard or on-screen pan control) MUST end following. When the target is inside a building, the focus MUST hold at that building.

#### Scenario: Skier moves
- **WHEN** the camera follows a skier going down a slope
- **THEN** the skier stays near the centre of the view

#### Scenario: Zoom while following
- **WHEN** the player pinches to zoom while following
- **THEN** the camera zooms and keeps following

#### Scenario: Pan ends following
- **WHEN** the player drags to pan while following
- **THEN** the camera pans and no longer follows the target
