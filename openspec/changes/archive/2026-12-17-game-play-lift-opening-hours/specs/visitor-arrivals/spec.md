## MODIFIED Requirements

### Requirement: Day visitors leave in the late afternoon

Every day visitor SHALL leave the resort between the lifts' closing time (17:30) and 19:00 game time: the group walks back to its parking lot and gets into its car, and the car drives along the roads to one of the two ends of the main road, where it is removed.

#### Scenario: End of a day visit
- **WHEN** a day visitor group's leaving time between 17:30 and 19:00 comes
- **THEN** they head back to their parking lot, their car leaves its bay when the whole group is there, and it is removed at the map edge

#### Scenario: Skiing until closing
- **WHEN** the clock is at 17:00
- **THEN** no day visitor group has started to leave because of its leaving time
