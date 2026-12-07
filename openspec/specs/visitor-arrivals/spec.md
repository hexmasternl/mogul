# visitor-arrivals Specification

## Purpose

Decides how many visitors come to the resort, of which kind, when and where they appear, how long stay guests stay, and keeps every visitor in the save game.

## Requirements

### Requirement: Two kinds of visitor

Every visitor SHALL be either a **stay guest**, who sleeps in one of the resort's apartments or hotels, or a **day visitor**, who comes by car to a parking lot and leaves the same day. Each visitor MUST belong to a group of 1 to 4 visitors that arrives, stays and leaves together, and MUST have a sex, a sport (ski or snowboard), a skill level and an appearance from the visitor character catalogue.

#### Scenario: A new stay guest group
- **WHEN** a group of stay guests is created
- **THEN** it has 1 to 4 members, each with a sex, sport, skill level and appearance, and all members share the same accommodation and stay

### Requirement: Stay guests appear inside their accommodation

Stay guests SHALL only arrive at an apartment or hotel with enough free beds for the whole group on every night of the stay. They MUST appear inside that building at their arrival time, which falls between 10:00 and 20:00 game time.

#### Scenario: Arrival in a hotel
- **GIVEN** a hotel with 10 free beds for the next 7 nights
- **WHEN** a group of 4 arrives for a 7-day stay
- **THEN** the 4 guests appear inside that hotel between 10:00 and 20:00, and the hotel has 6 free beds for those nights

#### Scenario: Full accommodation
- **GIVEN** every apartment and hotel is full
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

The generator SHALL create no visitors while the season phase demand is 0 (the preparation phase before the opening day, and after the season has ended).

#### Scenario: November
- **WHEN** the date is 15 November 2026 in a new game
- **THEN** no stay guests and no day visitors arrive

### Requirement: Day visitors arrive at parking lots

Day visitors SHALL only come when the resort has at least one parking lot. They MUST appear on foot at a parking lot between 08:00 and 10:00 game time. Their number on a day is capped by the total parking capacity, and a lot that is full takes no more day visitors.

#### Scenario: No parking
- **GIVEN** a resort without a parking lot
- **WHEN** a day's visitors are generated
- **THEN** no day visitor arrives

#### Scenario: Morning wave
- **GIVEN** a resort with one parking lot
- **WHEN** a season day's day visitors arrive
- **THEN** each of them appears at the parking lot between 08:00 and 10:00, and their number is no more than the lot's visitor capacity

### Requirement: Day visitors leave in the late afternoon

Every day visitor SHALL leave the resort between 16:00 and 18:00 game time, by walking back to their parking lot and disappearing there.

#### Scenario: End of a day visit
- **WHEN** a day visitor's leaving time between 16:00 and 18:00 comes
- **THEN** they head back to their parking lot and are removed when they reach it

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
