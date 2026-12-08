# Spec Delta

## MODIFIED Requirements

### Requirement: Going out in the morning

On each day of their stay, stay guests SHALL leave their accommodation to ski or board at a start time spread between the time lifts open and 11:00, unless the day outlook keeps them in (`leisure-visits`). Day visitors MUST go out directly after they arrive.

#### Scenario: Morning start
- **GIVEN** a resort with a lift and slope loop and 20 stay guests
- **WHEN** the morning passes
- **THEN** guests leave the hotel at different times between lift opening and 11:00, not all at once

#### Scenario: Poor day
- **GIVEN** a resort with a lift and slope loop, 100 stay guests and a Poor day outlook
- **WHEN** the morning passes
- **THEN** about half of the guests go out to ski and the others stay in

### Requirement: Evening at bars, restaurants and dancings

After skiing, stay guests SHALL visit the resort's open bars, restaurants, dancings and open leisure buildings in the evening, each for a while, and then return to their accommodation before the night. A visitor inside a venue or leisure building MUST NOT be drawn.

#### Scenario: Après-ski
- **GIVEN** a resort with a village pub and stay guests back from skiing
- **WHEN** the evening passes
- **THEN** some guests walk to the pub, are hidden while inside, walk back to their accommodation, and every guest is in their accommodation by 21:00

#### Scenario: Evening at the ice rink
- **GIVEN** a resort with an Ice rink and no venues, and stay guests back from skiing
- **WHEN** the evening passes
- **THEN** some guests walk to the rink, pay its fee, are hidden while inside, and every guest is in their accommodation by 21:00

#### Scenario: No venues
- **GIVEN** a resort without bars, restaurants, dancings or leisure buildings
- **WHEN** the evening passes
- **THEN** guests stay in their accommodation after skiing
