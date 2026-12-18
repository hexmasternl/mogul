# visitor-arrivals Specification

## Purpose

Decides how many visitors come to the resort, of which kind, when and where they appear, how long stay guests stay, and keeps every visitor in the save game.

## Requirements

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

### Requirement: Stay guests appear inside their accommodation

Stay guests SHALL only arrive at an accommodation building with enough free beds for the whole group on every night of the stay. They MUST appear inside that building at their arrival time, which falls between 10:00 and 20:00 game time.

#### Scenario: Arrival in a hotel
- **GIVEN** a hotel with 10 free beds for the next 7 nights
- **WHEN** a group of 4 arrives for a 7-day stay
- **THEN** the 4 guests appear inside that hotel between 10:00 and 20:00, and the hotel has 6 free beds for those nights

#### Scenario: Arrival in a hostel
- **GIVEN** a hostel with 24 free beds
- **WHEN** a group of 2 arrives for a 5-day stay
- **THEN** the 2 guests appear inside that hostel and it has 22 free beds for those nights

#### Scenario: Full accommodation
- **GIVEN** every accommodation building is full
- **WHEN** the day's stay guests are generated
- **THEN** no stay guest arrives

### Requirement: Stay length

Each stay guest group SHALL stay a whole number of days from 3 to 14. A higher reputation MUST make longer stays more likely, and a lower reputation shorter ones.

#### Scenario: Bounds
- **WHEN** 10,000 stays are drawn at any reputation
- **THEN** every stay is between 3 and 14 days

#### Scenario: Reputation lengthens stays
- **WHEN** 10,000 stays are drawn at reputation 90 and 10,000 at reputation 10
- **THEN** the average stay at reputation 90 is longer than at reputation 10

### Requirement: Reputation scales arrivals

The number of stay guests and day visitors generated on a day SHALL be multiplied by the reputation factor (0.3 at reputation 0 to 1.5 at reputation 100), on top of the season phase demand and the day of the week.

#### Scenario: Famous against unknown
- **GIVEN** the same resort, date and free capacity
- **WHEN** arrivals are generated once at reputation 90 and once at reputation 10
- **THEN** more visitors arrive at reputation 90

### Requirement: No visitors outside the season

The generator SHALL create no visitors while the season phase demand is 0, which is only between seasons (1 May to 31 October). There is no preparation phase or opening day: the season's demand starts on 1 November.

#### Scenario: Between seasons
- **WHEN** the date is 15 May 2027
- **THEN** no stay guests and no day visitors arrive

#### Scenario: November with accommodation
- **GIVEN** a new game with a tow lift, a slope from its top back to its base, and an apartment with free beds
- **WHEN** the day's arrivals of 15 November 2026 are generated
- **THEN** the early-season demand of 0.3 applies and stay guests can arrive

### Requirement: Early season starts on 1 November

The season phase demand SHALL be 0.3 from 1 November to 19 December in every season. The phases from 20 December onwards MUST be unchanged.

#### Scenario: First day of the game
- **WHEN** the season phase demand of 1 November 2026 is read
- **THEN** it is 0.3

#### Scenario: Later season
- **WHEN** the season phase demand of 10 November 2027 is read
- **THEN** it is 0.3

### Requirement: A new resort draws extra visitors

During the first season of the game (1 November 2026 to 30 April 2027), the number of stay-guest candidates and day visitors generated on a day SHALL be multiplied by a new-resort factor, on top of the season phase demand, the reputation factor and the day of the week. The factor MUST be 3.0 on 1 November 2026, fall linearly to 1.0 on 30 April 2027, and be 1.0 from the second season on.

#### Scenario: Start of the game
- **WHEN** the new-resort factor of 1 November 2026 is read
- **THEN** it is 3.0

#### Scenario: Fading out
- **WHEN** the new-resort factors of 1 November 2026, 31 January 2027 and 30 April 2027 are read
- **THEN** they fall from 3.0 to about 2.0 to 1.0

#### Scenario: Second season
- **WHEN** the new-resort factor of 1 November 2027 is read
- **THEN** it is 1.0

#### Scenario: More guests in the first season
- **GIVEN** the same resort, reputation and free beds
- **WHEN** arrivals are generated over 30 days from 1 November 2026, and once more over 30 days from 1 November 2027
- **THEN** more stay-guest groups arrive in the 2026 run

### Requirement: The new-resort boost leaves the price check alone

The new-resort factor SHALL NOT change the price check: guests MUST compare the nightly price using the resort's real reputation factor.

#### Scenario: Price check unchanged
- **GIVEN** an apartment priced at four times its nightly value in November 2026
- **WHEN** arrivals are generated
- **THEN** the guests refuse the price as often per candidate as without the boost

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

Every day visitor SHALL leave the resort between the lifts' closing time (17:30) and 19:00 game time: the group walks back to its parking lot and gets into its car, and the car drives along the roads to one of the two ends of the main road, where it is removed. A group that first visits a valley venue (`venue-visits`) or parties at a slopeside venue (`apres-ski-parties`) leaves when that visit ends instead, and MUST have left its venue by 21:00.

#### Scenario: End of a day visit
- **WHEN** a day visitor group's leaving time between 17:30 and 19:00 comes and the group does not visit a venue
- **THEN** they head back to their parking lot, their car leaves its bay when the whole group is there, and it is removed at an end of the main road

#### Scenario: Skiing until closing
- **WHEN** the clock is at 17:00
- **THEN** no day visitor group has started to leave because of its leaving time

#### Scenario: Dinner before the drive
- **WHEN** a day visitor group's leaving time comes at 18:00 and it visits a Pizzeria until 19:10
- **THEN** the group walks to its car after 19:10, and the car leaves when the whole group is there

### Requirement: Arrivals are deterministic

The generator SHALL draw from its own seeded random stream that is saved with the game. With the same save and the same player actions, the same visitors MUST arrive with the same groups, appearances, arrival times and stay lengths.

#### Scenario: Reload gives the same guests
- **WHEN** a game is saved before the morning, loaded twice, and run to noon each time without player actions
- **THEN** both runs have the same visitors with the same ids, appearances and positions

### Requirement: Visitors are saved

Every visitor in the resort SHALL be saved with the game: kind, group, appearance, skill, accommodation or parking lot, stay dates, passes bought, current state and position. Loading MUST continue with the same visitors where they were. A save made before visitors existed MUST load with no visitors.

#### Scenario: Round trip
- **WHEN** the player saves while a visitor rides a lift and loads the save
- **THEN** the visitor is on the same lift at the same point of the ride, with the same stay and passes

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** the game loads with no visitors and arrivals start on the next generation

### Requirement: Development spawn command

Development builds SHALL offer a debug command that spawns a group of stay guests and a group of day visitors immediately, regardless of date and season phase, so the simulation can be tested in a new game.

#### Scenario: Spawning in November
- **WHEN** a developer uses the spawn command on 2 November in a resort with a hotel and a parking lot
- **THEN** a stay guest group appears inside the hotel and a day visitor group appears at the parking lot

### Requirement: Stay groups have a budget

Every stay group SHALL have one of the budgets economy, standard, premium or luxury, drawn when it books from its accommodation's budget mix: a lodging building's mix from `lodging-catalogue`, a Regular apartment or hotel 50 % economy and 50 % standard, and a Luxurious apartment or hotel 50 % premium and 50 % luxury. Day visitors have no budget yet. The budget MUST be saved with the group; a group loaded from an older save MUST get the budget drawn from its accommodation's mix, deterministically from the group's id.

#### Scenario: Regular apartment guests
- **WHEN** a group books a Regular apartment
- **THEN** its budget is economy or standard

#### Scenario: Older save
- **WHEN** a save from before this change with a stay group in a Luxurious hotel is loaded twice
- **THEN** both times the group has the same budget, premium or luxury

### Requirement: Visitors have a name

Every visitor SHALL have a name made of a first name, from a fixed list for their sex, and a surname initial, such as "Lena K.". The name MUST be derived deterministically from the visitor's seed, so the same visitor has the same name after saving and loading and in a replay of the same save.

#### Scenario: Name after loading
- **WHEN** a game with the visitor "Lena K." is saved and loaded
- **THEN** that visitor is still called "Lena K."

### Requirement: Every group has a budget

Every visitor group SHALL have a budget of economy, standard, premium or luxury, shared by its members. A stay group MUST draw it from its accommodation's budget mix: a Regular apartment or hotel 50 % economy and 50 % standard, a Luxurious apartment or hotel 50 % premium and 50 % luxury, and other accommodation types by their own catalogue mix. A day-visitor group MUST have standard. The budget MUST be saved; a group loaded from an older save without one MUST get it drawn from its accommodation's mix, deterministically from the group's id.

#### Scenario: Regular apartment guests
- **WHEN** a group arrives at a Regular apartment
- **THEN** its budget is economy or standard

#### Scenario: Day visitors
- **WHEN** a day-visitor group arrives at a parking lot
- **THEN** its budget is standard

#### Scenario: Older save
- **WHEN** a save from before budgets with a stay group in a Luxurious hotel is loaded twice
- **THEN** both times the group has the same budget, premium or luxury
