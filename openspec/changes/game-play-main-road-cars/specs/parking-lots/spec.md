## ADDED Requirements

### Requirement: No parking lot warning

When a day visitor car drives through because no parking lot is connected to the road, the game SHALL raise a Warning notification titled "No parking lot", at most once per game day. When the resort has no parking lot, its message MUST say that day visitors are driving past because there is nowhere to park, and suggest building a parking lot by the main road. When the resort has lots but none is connected, the message MUST say that none of its parking lots is connected to a road. The notification MUST carry a world location for Show me: the main road point inside the play area nearest the centre of the start area.

#### Scenario: No lots at all
- **GIVEN** a resort with a lift and slope loop and no parking lot
- **WHEN** the first day visitor car of a season day drives through
- **THEN** one Warning "No parking lot" is raised, and Show me moves the camera to the main road in the start area

#### Scenario: Lots but none connected
- **GIVEN** a resort with one parking lot that is not connected to a road
- **WHEN** the first day visitor car of a season day drives through
- **THEN** one Warning "No parking lot" is raised, saying that no parking lot is connected to a road

#### Scenario: Once a day
- **GIVEN** a "No parking lot" warning was raised this morning
- **WHEN** twenty more cars drive through on the same day
- **THEN** no further "No parking lot" warning is raised that day, and one is raised again the next day when a car drives through

### Requirement: Parking full warning

When a day visitor car drives through because every connected parking lot is full, the game SHALL raise a Warning notification titled "Parking full", at most once per game day. Its message MUST say that every parking lot is full and arriving visitors are driving away, and suggest a bigger or another lot. The notification MUST carry the location of a full connected lot for Show me.

#### Scenario: All lots full
- **GIVEN** a resort with one connected 60-space lot and a busy day
- **WHEN** the lot is full and the next day visitor car enters
- **THEN** the car drives through, and one Warning "Parking full" is raised with Show me at the lot

#### Scenario: Room left
- **GIVEN** two connected lots, one full and one with free bays
- **WHEN** a day visitor car enters
- **THEN** it parks at the lot with free bays and no "Parking full" warning is raised

### Requirement: Warnings are saved per day

Whether the "No parking lot" and "Parking full" warnings were raised on the current game day SHALL be saved with the game, so loading a save mid-day MUST NOT raise them a second time that day.

#### Scenario: Load after a warning
- **GIVEN** a "Parking full" warning was raised at 09:00 and the game was saved at 09:30
- **WHEN** the save is loaded and more cars drive through before midnight
- **THEN** no further "Parking full" warning is raised that day
