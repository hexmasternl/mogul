# Spec Delta

## MODIFIED Requirements

### Requirement: Evening at bars, restaurants and dancings

After skiing, stay guests SHALL visit the resort's open bars, restaurants and dancings within reach in the evening, following the venues' opening hours, seats and spend per visit (`venue-opening-hours`, `venue-visits`). Each visit lasts a while, and then the guests return to their accommodation. No new visit starts after 20:30, and every guest MUST have left their venue by 21:00. A visitor inside a venue MUST NOT be drawn, except partygoers on a slopeside terrace (`apres-ski-parties`). Stay guests who partied at a slopeside venue go home after skiing down, and may still visit an open valley venue before 20:30.

#### Scenario: Après-ski
- **GIVEN** a resort with a Village Pub and stay guests back from skiing
- **WHEN** the evening passes
- **THEN** some guests walk to the pub after 16:30, pay, are hidden while inside, walk back to their accommodation, and every guest has left the pub by 21:00

#### Scenario: Venues closed in the afternoon
- **GIVEN** a resort with only a Village Pub and stay guests back from skiing at 16:05
- **WHEN** the clock is between 16:05 and 16:30
- **THEN** no guest is inside the pub

#### Scenario: No venues
- **GIVEN** a resort without bars, restaurants or dancings
- **WHEN** the evening passes
- **THEN** guests stay in their accommodation after skiing

## ADDED Requirements

### Requirement: Lunch stop during the ski day

A skier SHALL be able to stop once per day for lunch, between 11:30 and 14:00, at an open mountain or slopeside venue beside the slope they are on (`venue-visits`). After the stop they ski on from the same slope, and the stop does not change their homeward time.

#### Scenario: Back on the slope
- **GIVEN** a skier who stopped at a Panorama restaurant at 12:10 for 40 minutes
- **WHEN** the stop ends
- **THEN** the skier puts their skis on and continues down the same slope
