# Spec Delta

## MODIFIED Requirements

### Requirement: Day visitors leave in the late afternoon

Every day visitor SHALL leave the resort between 16:00 and 18:00 game time. The group walks back to its parking lot and gets into its car, and the car drives along the roads to one of the two ends of the main road, where it is removed. A group that first visits a valley venue (`venue-visits`) or parties at a slopeside venue (`apres-ski-parties`) leaves when that visit ends instead, and MUST have left its venue by 21:00.

#### Scenario: End of a day visit
- **WHEN** a day visitor group's leaving time between 16:00 and 18:00 comes and the group does not visit a venue
- **THEN** they head back to their parking lot, their car leaves its bay when the whole group is there, and it is removed at an end of the main road

#### Scenario: Dinner before the drive
- **WHEN** a day visitor group's leaving time comes at 17:00 and it visits a Pizzeria until 18:10
- **THEN** the group walks to its car after 18:10, and the car leaves when the whole group is there
