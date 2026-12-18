## MODIFIED Requirements

### Requirement: Day visitors arrive at parking lots

Day visitors SHALL only come when the resort has at least one parking lot connected to a road. Each day visitor group MUST arrive as one car that enters at the valley road's map-edge end, drives along the roads to its lot, parks in a free bay and lets the group out at the lot entrance between 08:00 and 10:00 game time. Their number on a day is capped by the visitor capacity of the connected lots, and a lot that is full takes no more day visitors.

#### Scenario: No parking
- **GIVEN** a resort without a parking lot
- **WHEN** a day's visitors are generated
- **THEN** no day visitor arrives

#### Scenario: Lot not connected
- **GIVEN** a resort whose only parking lot is not connected to a road
- **WHEN** a day's visitors are generated
- **THEN** no day visitor arrives

#### Scenario: Morning wave
- **GIVEN** a resort with one connected parking lot
- **WHEN** a season day's day visitors arrive
- **THEN** each group drives in from the map edge, parks at the lot and steps out at its entrance between 08:00 and 10:00, and their number is no more than the lot's visitor capacity

#### Scenario: Two lots
- **GIVEN** a resort with a connected 60-space lot and a connected 120-space lot
- **WHEN** a busy day's day visitors are generated
- **THEN** no more than 450 day visitors arrive

### Requirement: Day visitors leave in the late afternoon

Every day visitor SHALL leave the resort between 16:00 and 18:00 game time: the group walks back to its parking lot, gets into its car, and the car drives along the roads to the valley road's map-edge end, where it is removed.

#### Scenario: End of a day visit
- **WHEN** a day visitor group's leaving time between 16:00 and 18:00 comes
- **THEN** they head back to their parking lot, their car leaves its bay when the whole group is there, and it is removed at the map edge
