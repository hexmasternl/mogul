# visitor-comfort Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Comfort falls while out

Every visitor SHALL have a comfort value from 0 to 100. It MUST be 100 when they go out and fall while they are out (queueing, riding, skiing, walking) at their own rate between 9 and 15 points per game hour, drawn once per visitor from the visitor's seed. It MUST NOT fall while the visitor is at home, in a food and drink venue or at a toilet.

#### Scenario: Two hours out
- **GIVEN** a visitor whose comfort rate is 12 points per game hour
- **WHEN** they have been out skiing for 2 game hours without a break
- **THEN** their comfort is 76

### Requirement: Toilets and venues restore comfort

A built Toilet block SHALL take 6 visitors at once and every built food and drink venue 4 at once. A visitor whose comfort is below 35 MUST, at their next lift top or slope end, walk to the nearest toilet (Toilet block or food and drink venue) within 300 m straight-line, if there is one. Inside they stay 3 to 5 game minutes, hidden, and leave with comfort 100, then go on to the nearest lift base or slope start zone they may use.

#### Scenario: Toilet near the lift top
- **GIVEN** a Toilet block 120 m from a lift's top station
- **WHEN** a visitor with comfort 30 unloads at that top station
- **THEN** they walk to the Toilet block, are hidden for 3 to 5 minutes and come out with comfort 100

#### Scenario: Restaurant counts
- **GIVEN** a mountain restaurant 200 m from a slope end and no Toilet block
- **WHEN** a visitor with comfort 20 reaches that slope end
- **THEN** they use the restaurant's toilet and their comfort is 100 afterwards

#### Scenario: Nothing in reach
- **GIVEN** the nearest toilet is 900 m from a lift top
- **WHEN** a visitor with comfort 30 unloads there
- **THEN** they ski on without a toilet visit

### Requirement: Toilet lines

When all places of a toilet are taken, an arriving visitor SHALL wait in a line in front of its entrance and take the next free place in order of arrival. After 15 game minutes in line they MUST leave it and try again at their next lift top or slope end.

#### Scenario: Full toilet block
- **GIVEN** a Toilet block with all 6 places taken
- **WHEN** a visitor arrives
- **THEN** they wait in line and go in when the first place frees up

### Requirement: The ski day ends at comfort 0

A visitor whose comfort reaches 0 while not heading to, waiting at or using a toilet SHALL end their ski day: they finish any lift ride, ski to the reachable end zone nearest home and walk home, as at 16:00, and do not go out again that day.

#### Scenario: No toilets anywhere
- **GIVEN** a resort with no Toilet block and no food and drink venue
- **WHEN** a visitor with comfort rate 12 has been out for about 8.3 game hours
- **THEN** their comfort reaches 0 and they head home for the day

### Requirement: Toilet use is counted

Each Toilet block SHALL count the visitors inside now and its visits today; today's count MUST reset at the start of each game day.

#### Scenario: Visits today
- **WHEN** 25 visitors use a Toilet block during a day
- **THEN** its visits today is 25 until the next day starts

### Requirement: Comfort state is saved and deterministic

A save SHALL contain every visitor's comfort and rate, the visitors inside each toilet with their leave time, the toilet lines in order with waiting times and today's visit counts. The same game run from the same save MUST give the same toilet visits at any game speed.

#### Scenario: Same visits twice
- **WHEN** one save is loaded twice and run for the same game day at different speeds
- **THEN** the same visitors visit the same toilets at the same game times
