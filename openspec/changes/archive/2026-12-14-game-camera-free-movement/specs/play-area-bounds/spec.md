## MODIFIED Requirements

### Requirement: Reveal the next area for development

The camera read-out in the editor and development builds SHALL have a Reveal next area button that reveals the next area in the reveal order, and a Reset areas button that goes back to only the start area. Neither button moves the camera. Release builds MUST NOT include them.

#### Scenario: Test expansion
- **WHEN** a developer presses Reveal next area twice and then Reset areas
- **THEN** the play area first grows by two areas and then shrinks back to the start area, and the camera's view does not change

### Requirement: Revealed areas are saved

A save SHALL contain the ids of the revealed areas. Loading MUST restore exactly those areas before the build tools can be used, so they use the saved play area at once. A save from an older format, which has no revealed areas, MUST load with only the start area revealed. An unknown area id in a save MUST be skipped and logged.

#### Scenario: Round trip
- **GIVEN** the start area and Lower slopes are revealed
- **WHEN** the game is saved and continued
- **THEN** the play area is the start area and Lower slopes, and a tow lift's end station in Lower slopes is not refused for leaving the play area

#### Scenario: Older save
- **WHEN** a save from the previous format version is loaded
- **THEN** only the start area is revealed

## REMOVED Requirements

### Requirement: The camera's focus point stays in the play area

**Reason**: The camera may now look anywhere on the map (issue #122). The play area only decides where building is allowed.

**Migration**: See `camera-navigation` "The camera roams the whole map" and "The focus stays on the map". Building stays confined by "Building only inside the play area".

### Requirement: Revealed areas open to the camera at once

**Reason**: The camera can already move into every area, revealed or not, so revealing an area no longer changes what the camera may do (issue #122).

**Migration**: None. Placement in a newly revealed area is still allowed at once ("Building only inside the play area", scenario "After the purchase").
