## MODIFIED Requirements

### Requirement: Two kinds of visitor

Every visitor SHALL be either a **stay guest**, who sleeps in one of the resort's accommodation buildings (apartment, hotel, chalet, guesthouse or hostel), or a **day visitor**, who comes by car to a parking lot and leaves the same day. Each visitor MUST belong to a group that arrives, stays and leaves together: a stay guest group has 1 to 4 visitors and a day visitor group has 1 to 8 visitors. Each visitor MUST have a sex, a sport (ski or snowboard), a skill level and an appearance from the visitor character catalogue.

#### Scenario: A new stay guest group
- **WHEN** a group of stay guests is created
- **THEN** it has 1 to 4 members, each with a sex, sport, skill level and appearance, and all members share the same accommodation and stay

#### Scenario: A new day visitor group
- **WHEN** a group of day visitors is created
- **THEN** it has 1 to 8 members, each with a sex, sport, skill level and appearance

#### Scenario: Large groups are rare
- **WHEN** 1,000 day visitor groups are generated with the default tuning
- **THEN** most groups have 1 to 4 members and some have 5 to 8

### Requirement: Day visitors arrive at parking lots

Day visitors SHALL come by car whenever the resort has a lift and slope loop during the season, whether or not it has parking. Their number on a day follows demand and is not capped in advance by parking. Each day visitor group MUST arrive as one car at either end of the main road. When the car enters, it picks a connected parking lot with room (see `visitor-cars`). When it finds one, it drives along the roads to that lot, parks in a bay and lets the group out at the lot entrance between 08:00 and 10:00 game time. When it finds none, the car drives through and the group is turned away: its visitors never arrive in the resort and are counted as turned away for that day. The number of day visitors in the resort on a day therefore stays capped by the visitor capacity of the connected lots.

#### Scenario: No parking
- **GIVEN** a resort with a lift and slope loop and no parking lot
- **WHEN** a season day's day visitors come
- **THEN** their cars drive through on the main road, no day visitor arrives in the resort, and every group is counted as turned away

#### Scenario: Lot not connected
- **GIVEN** a resort whose only parking lot is not connected to a road
- **WHEN** a season day's day visitors come
- **THEN** no day visitor arrives in the resort and the cars drive through

#### Scenario: Morning wave
- **GIVEN** a resort with one connected parking lot
- **WHEN** a season day's day visitors arrive
- **THEN** each group that finds room drives in from one end of the main road, parks at the lot and steps out at its entrance between 08:00 and 10:00, and their number is no more than the lot's visitor capacity

#### Scenario: Two lots
- **GIVEN** a resort with a connected 60-space lot and a connected 120-space lot
- **WHEN** a busy day's day visitors come
- **THEN** no more than 450 day visitors arrive in the resort, and the rest are counted as turned away

#### Scenario: Turned-away count
- **GIVEN** a busy day on which demand is 100 visitors more than the connected lots hold
- **WHEN** the morning arrivals are over
- **THEN** the day's turned-away count equals the members of the groups whose cars drove through

### Requirement: Day visitors leave in the late afternoon

Every day visitor SHALL leave the resort between 16:00 and 18:00 game time: the group walks back to its parking lot and gets into its car, and the car drives along the roads to one of the two ends of the main road, where it is removed.

#### Scenario: End of a day visit
- **WHEN** a day visitor group's leaving time between 16:00 and 18:00 comes
- **THEN** they head back to their parking lot, their car leaves its bay when the whole group is there, and it is removed at an end of the main road
