# ski-rental Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: Rental visitors collect gear before skiing

A visitor marked as a rental visitor who has no rented gear for today SHALL, when going out to ski or board, first walk to the nearest built ski rental (Ski rental or Slope-side rental) by walking distance from where they set out, and only go to a lift after leaving the rental. While no ski rental is built, rental visitors MUST go straight to the lifts as before. Visitors who are not rental visitors MUST never visit a rental.

#### Scenario: Rental on the way
- **GIVEN** a resort with a lift and slope loop, a Ski rental, and a beginner rental visitor staying in a hotel
- **WHEN** the visitor goes out on their first morning
- **THEN** they walk to the Ski rental, are hidden while inside, come out and then walk to a lift

#### Scenario: No rental built
- **GIVEN** a resort with a lift and slope loop and no ski rental
- **WHEN** a rental visitor goes out
- **THEN** they walk straight to a lift

#### Scenario: Nearest rental
- **GIVEN** a Ski rental 400 m and a Slope-side rental 150 m walking distance from a visitor's parking lot
- **WHEN** the rental day visitor sets out
- **THEN** they walk to the Slope-side rental

### Requirement: Rentals serve at a fixed rate and lines form

Each ski rental SHALL serve visitors in order of arrival at its design's service rate per game hour, only between the lifts' early-queueing time (08:00) and closing time (17:30). Visitors waiting to be served MUST stand one behind the other in a line in front of the entrance and move up as visitors are served. A visitor who has waited 30 game minutes without being served MUST leave the line, go without rental gear and walk to a lift. At closing time everyone still in the line MUST go without.

#### Scenario: Busy morning
- **GIVEN** a Slope-side rental serving 45 visitors per game hour
- **WHEN** 30 rental visitors arrive at it at once
- **THEN** a line forms at its entrance, the first visitors are served within minutes, and the line shortens by about 45 per game hour

#### Scenario: Waited too long
- **GIVEN** a visitor at the back of a line that will take 40 game minutes to clear
- **WHEN** they have waited 30 game minutes
- **THEN** they leave the line without gear, are counted as a refusal for reason "full" and walk to a lift

#### Scenario: Early rental
- **WHEN** a rental visitor reaches a ski rental at 08:05
- **THEN** they are served before the lifts open at 08:30

### Requirement: Resort-wide rental price

The resort SHALL have one rental price per day in whole Taler, from 0 to 999, that applies to every ski rental. A new game MUST start at Tl 25. A price change MUST apply to the next visitor served.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the rental price is Tl 25 per day

#### Scenario: Limits
- **WHEN** the player types 1500 into the rental price field
- **THEN** the price is limited to Tl 999

### Requirement: Visitors accept or refuse the rental price

When served, a rental visitor SHALL compare the price per day with what they are willing to pay: a rental value of Tl 30 × their group's tolerance between 0.85 and 1.25. If the price is higher, they MUST refuse, go without rental gear for the rest of their stay, and the refusal is counted with reason "price". Going without MUST NOT stop them from skiing.

#### Scenario: Fair price
- **GIVEN** the rental price is Tl 25
- **WHEN** 20 rental visitors are served
- **THEN** all of them rent

#### Scenario: Far too expensive
- **GIVEN** the rental price is Tl 60
- **WHEN** 20 rental visitors are served
- **THEN** every one refuses, no rental income is booked, and they still go skiing

### Requirement: Payment for the stay

A rental visitor who accepts SHALL pay the rental price × the number of skiing days left in their stay, today included, and keep the gear until the end of their stay; a day visitor pays for one day. The amount MUST be added to the balance and booked as rental income. A visitor with rented gear MUST NOT visit a rental again during that stay.

#### Scenario: Four days left
- **WHEN** a stay guest with 4 skiing days left, today included, rents at Tl 25
- **THEN** the balance rises by Tl 100, rental income today shows Tl 100, and the guest goes straight to the lifts on the following mornings

#### Scenario: Day visitor
- **WHEN** a rental day visitor rents at Tl 25
- **THEN** the balance rises by Tl 25 and rental income today shows Tl 25

### Requirement: Rental income is its own category

Rental income SHALL be kept as its own income category, today and this season, per ski rental and in total, next to accommodation and lift-pass income. Today's figures MUST reset at the start of each game day and the season figures at the start of each season.

#### Scenario: Two rentals
- **WHEN** a Ski rental earns Tl 300 and a Slope-side rental Tl 100 in one day
- **THEN** rental income today is Tl 400 in total, Tl 300 for the Ski rental and Tl 100 for the Slope-side rental

### Requirement: Repeated rental refusals raise a warning

When 25 or more rental visitors refuse for reason "price" within 5 game days and they are at least 35% of the rental visitors served in that time, the player SHALL get one Warning "Visitors find the ski rental too expensive", with Show me on the ski rental that recorded the most refusals. It is raised again only after the price changes or after 5 more game days.

#### Scenario: Too expensive
- **GIVEN** a rental price of Tl 60 and 30 rental visitors served in 2 days
- **WHEN** the 25th refuses
- **THEN** one Warning "Visitors find the ski rental too expensive" with Show me is raised, and no second Warning follows for further refusals in those 5 days

### Requirement: Rental state is saved

A save SHALL contain the rental price, every visitor's rented gear and the day it lasts until, every rental's line in order with each visitor's waiting time, the refusals counted for the warning, and today's and this season's rental income. Loading and running on MUST give the same rentals, refusals and income as running on without saving. A save from before this change MUST load with the default price, no rented gear and no rental income.

#### Scenario: Save mid-morning
- **WHEN** the player saves with 6 visitors in a rental line, loads the save and lets an hour pass
- **THEN** the same visitors are served in the same order and the same income is booked as without the save and load
