## ADDED Requirements

### Requirement: Visitor day ratings feed reputation

Every visitor day rating SHALL be recorded for the next nightly reputation update, so the mean day rating and the number of rated visitors in the reputation target come from the simulated visitors. Day ratings recorded since the last night MUST be saved, so saving and loading during the day does not change the next update.

#### Scenario: Happy guests raise the target
- **GIVEN** a resort value of 50 and 60 visitors whose day ratings average 80
- **WHEN** the night passes
- **THEN** the reputation target is 0.4 × 50 + 0.6 × 80 = 68

#### Scenario: Save during the day
- **GIVEN** 30 day ratings recorded today
- **WHEN** the game is saved, loaded and the night passes
- **THEN** the reputation is the same as without saving and loading
