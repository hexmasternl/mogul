# visitor-ratings Specification

## Purpose

TBD - created by archiving change game-play-guest-reviews. Update Purpose after archive.

## Requirements

### Requirement: Day rating

At the end of each of a visitor's days in the resort, the visitor's mood at that moment (0–100) SHALL become a day rating for that day. A day ends for a visitor when they go to their accommodation for the night, go home, or leave early. A visitor MUST get at most one day rating per game day.

#### Scenario: Day visitor goes home
- **GIVEN** a day visitor with mood 72
- **WHEN** they go home in the evening
- **THEN** they get a day rating of 72 for that day

#### Scenario: Stay guest goes to their accommodation
- **GIVEN** a stay guest on the second day of a four-day stay, with mood 41 in the evening
- **WHEN** they go to their accommodation for the night
- **THEN** they get a day rating of 41 for that day, and the stay continues

#### Scenario: Early leave
- **GIVEN** a visitor whose mood falls to 18 at 11:00
- **WHEN** they leave early for the day
- **THEN** they get a day rating of 18 for that day and no second rating that evening

### Requirement: Visit rating

When a visitor's visit ends (a day visitor's day, or a stay guest's last day, including a stay ended early), the visitor's visit rating SHALL be the mean of their day ratings of that visit.

#### Scenario: Three-day stay
- **GIVEN** a stay guest with day ratings 80, 60 and 40
- **WHEN** the stay ends
- **THEN** the visit rating is 60

### Requirement: Visit tally

During a visit each visitor SHALL keep, per topic (Lifts & queues, Pistes, Snow, Food & drink, Lodging, Prices, Services), the summed positive mood change, the summed negative mood change, the number of moments, and the place (lift, slope or building) with the largest absolute change for that topic. Every mood change that writes a thought MUST be added to the topic of that thought's kind.

#### Scenario: Long waits
- **GIVEN** a visitor who waited too long twice at the Dorfbahn (−8 and −6) and once at the Bergbahn (−3)
- **WHEN** the tally is read
- **THEN** Lifts & queues has a negative sum of −17, 3 moments, and the Dorfbahn as its place

#### Scenario: Removed place
- **WHEN** the place a tally names is demolished during the visit
- **THEN** the tally keeps its sums and no longer names a place

### Requirement: Ratings are deterministic and saved

Day ratings, visit ratings and tallies SHALL depend only on the simulation, so the same save and commands give the same ratings at any game speed. The day ratings and tallies of visitors in the resort MUST be saved and restored. An older save MUST load with no day ratings and empty tallies.

#### Scenario: Save mid-stay
- **GIVEN** a stay guest with day ratings 70 and 55 and a Pistes tally
- **WHEN** the game is saved and loaded
- **THEN** the guest has the same day ratings and tally, and their visit rating at the end of the stay is the same as without saving
