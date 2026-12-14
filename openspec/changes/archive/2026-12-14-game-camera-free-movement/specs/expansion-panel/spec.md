## REMOVED Requirements

### Requirement: Outline of the offered area

**Reason**: The camera may now look anywhere on the map (issue #122), so Show on map no longer needs an exception to leave the play area, and there is no play area to move back into when the panel closes. Its scenario "Back inside on close" no longer holds.

**Migration**: See "Offered area outline and Show on map", which keeps the dashed outline and Show on map and leaves the camera where it is on close.

## ADDED Requirements

### Requirement: Offered area outline and Show on map

While the Expansion panel is open, the offered area's outline SHALL be drawn on the terrain as a dashed line. A **Show on map** button MUST move the camera's focus point to the area's centre. Closing the panel MUST leave the camera where it is.

#### Scenario: Show on map
- **WHEN** the panel is open and the player presses Show on map
- **THEN** the camera looks at the offered area and its dashed outline is visible

#### Scenario: Camera stays on close
- **WHEN** the player closes the panel after Show on map
- **THEN** the camera's focus point stays at the offered area and the dashed outline is no longer drawn
