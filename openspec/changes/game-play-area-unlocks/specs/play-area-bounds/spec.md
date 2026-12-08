## ADDED Requirements

### Requirement: Revealed areas are saved

A save SHALL contain the ids of the revealed areas. Loading MUST restore exactly those areas before the camera is placed, so the camera and the build tools use the saved play area at once. A save from an older format, which has no revealed areas, MUST load with only the start area revealed. An unknown area id in a save MUST be skipped and logged.

#### Scenario: Round trip
- **GIVEN** the start area and Lower slopes are revealed
- **WHEN** the game is saved and continued
- **THEN** the play area is the start area and Lower slopes, and the camera can move into Lower slopes

#### Scenario: Older save
- **WHEN** a save from the previous format version is loaded
- **THEN** only the start area is revealed

### Requirement: Building only inside the play area

Every build tool SHALL refuse to place anything outside the play area: lift stations and poles, buildings, parking lots, slopes and terrain edits. A preview that reaches outside MUST be shown as invalid with the reason "Outside your land". After an area is revealed, placement in it MUST be allowed at once.

#### Scenario: Lift into locked land
- **WHEN** the player places a tow lift's end station in Lower slopes while only the start area is revealed
- **THEN** the preview is invalid with the reason "Outside your land" and Confirm is disabled

#### Scenario: After the purchase
- **WHEN** Lower slopes is bought and the player places the same end station again
- **THEN** the play-area check no longer refuses it
