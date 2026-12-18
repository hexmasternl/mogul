# venue-visits Specification

## Purpose

TBD - created by archiving change game-play-food-drink-catalogue-expansion. Update Purpose after archive.

## Requirements

### Requirement: A visit is paid

When a visitor enters an open venue with a free seat, the visitor SHALL pay the design's spend per visit from the balance file, if their group's budget allows it. The amount MUST be added to the balance as Food & drink income and to the venue's revenue today and this season. A visitor whose budget does not cover the spend MUST NOT enter, and pays nothing.

#### Scenario: Pizza
- **GIVEN** the balance file gives the Pizzeria a spend per visit of Tl 18
- **WHEN** a visitor with enough budget enters the Pizzeria
- **THEN** the balance and the Pizzeria's revenue today both rise by Tl 18

#### Scenario: Empty wallet
- **WHEN** a visitor whose group budget is below the Gourmet's spend reaches the Gourmet
- **THEN** they do not enter, pay nothing and choose another venue or go home

### Requirement: Seats are the capacity

A venue SHALL hold at most its seat count (indoor plus terrace places) at a time. A visitor who reaches a full venue MUST choose another open venue with a free seat within reach, or go on with their routine if there is none.

#### Scenario: Full pub
- **GIVEN** a Village Pub with 40 seats and 40 guests
- **WHEN** a 41st visitor arrives
- **THEN** they do not enter and walk to another open venue, or home when there is none

### Requirement: Venues within reach

A visitor SHALL choose venues only among open venues with a free seat within walking reach (600 m, tunable), preferring nearer ones. In the evening, the first stop SHOULD be a restaurant when one is within reach. Choices MUST be deterministic for the same save and inputs.

#### Scenario: Far venue ignored
- **GIVEN** a guest whose accommodation is 1.2 km from the only bar
- **WHEN** the evening plan is made
- **THEN** the guest does not walk to that bar

### Requirement: More bars, longer evenings

A stay group's chance to go out in the evening and its number of planned venue stops SHALL grow with the number of valley bars and clubs within reach of its accommodation, up to a cap (chance at most 0.85, at most 4 stops). No new visit starts after 20:30, and every visit ends by 20:45, so guests are home at about 21:00.

#### Scenario: Bar street
- **GIVEN** two otherwise equal resorts, one with 1 bar and one with 6 bars and clubs near the guests' hotel
- **WHEN** the same evening runs in both
- **THEN** the resort with 6 bars has more venue visits per guest on average, and more Food & drink income

#### Scenario: Home by night
- **WHEN** an evening with many bars passes
- **THEN** no visit starts after 20:30, and every stay guest has left their venue by 21:00

### Requirement: Day visitors may stop before leaving

When a day visitor group's leaving time comes at 16:30 or later, the group SHALL have a chance (growing with the number of open valley venues within reach of its parking lot, up to 0.6) to visit one open valley venue together for 45 to 90 minutes before walking to its car. The visit MUST end by 20:45.

#### Scenario: Pizza before the drive
- **GIVEN** a parking lot with a Pizzeria 150 m away
- **WHEN** many day groups leave on one day
- **THEN** some groups visit the Pizzeria first, pay, and drive off later than they would have otherwise

### Requirement: Lunch on the mountain

Between 11:30 and 14:00, a skier who passes a mountain or slopeside venue whose full footprint lies within 30 m of the slope they are on SHALL have a chance (tunable) to stop there for 30 to 60 minutes, once per day. The skier pays the spend per visit and then skis on from the same slope.

#### Scenario: Hut lunch
- **GIVEN** an Alpine hut beside a busy slope
- **WHEN** the hours from 11:30 to 14:00 pass
- **THEN** some skiers stop at the hut, pay, and ski on, and none of them stops twice that day

### Requirement: Food & drink income is shown and saved

The income categories SHALL include Food & drink, today and this season. Venue revenue, Food & drink income and venue occupancy MUST be saved and loaded. Two runs of the same day from one save MUST give the same Food & drink income.

#### Scenario: Finance panel
- **WHEN** visitors have paid Tl 300 at venues today
- **THEN** the Food & drink category shows Tl 300 today

#### Scenario: Save round trip
- **WHEN** a game is saved during the evening and loaded
- **THEN** each venue's revenue today and this season, and the guests inside, are the same as before
