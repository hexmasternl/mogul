# Spec Delta

## MODIFIED Requirements

### Requirement: Starting availability

A new or loaded game SHALL start with the features of the starting set available and every other feature locked. Until a way to unlock features in play exists, the starting set MUST contain every feature that the player can build. A Sandbox game MUST instead start with every feature available, new or loaded.

#### Scenario: New game
- **WHEN** the player starts a new game
- **THEN** every feature the build menu lets the player build is available

#### Scenario: Restricted starting set
- **GIVEN** a starting set that contains only the Button lift, the T-bar lift, regular apartments and slopes
- **WHEN** a game starts with that set
- **THEN** those four features are available and every other feature is locked

#### Scenario: Sandbox game
- **GIVEN** a starting set that contains only the Button lift, the T-bar lift, regular apartments and slopes
- **WHEN** a Sandbox game starts
- **THEN** every feature in the feature catalogue is available
