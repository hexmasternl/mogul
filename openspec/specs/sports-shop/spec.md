# sports-shop Specification

## Purpose

TBD - created by archiving change game-play-ski-rental-and-shop. Update Purpose after archive.

## Requirements

### Requirement: Opening hours

Every sports shop (Sports shop and Slope-side shop) SHALL be open from the time lifts open until 19:00. Visitors MUST NOT start a shop visit outside those hours, and every shopper still inside at 19:00 MUST leave.

#### Scenario: Closing time
- **GIVEN** 5 shoppers inside a Sports shop at 18:59
- **WHEN** the clock passes 19:00
- **THEN** all 5 leave the shop and walk on

### Requirement: Visitors shop after skiing

After skiing, each stay guest SHALL have a 30% chance per day, and each day visitor a 15% chance, to make one shop visit: stay guests on their way back to their accommodation or before their evening venues, day visitors before walking to their parking lot. While no sports shop is built or open, no visitor shops.

#### Scenario: Day visitor shops on the way out
- **GIVEN** a resort with a Slope-side shop near the end zone of a slope, and 100 day visitors skiing
- **WHEN** the day ends at 16:00
- **THEN** about 15 of them walk to the shop, are hidden for 15 to 30 game minutes, and then walk to their parking lot

#### Scenario: No shop
- **GIVEN** a resort without a sports shop
- **WHEN** visitors finish skiing
- **THEN** none of them makes a shop visit

### Requirement: The shop visit

A visitor making a shop visit SHALL walk to the nearest open sports shop by walking distance from where they are, stay inside for 15 to 30 game minutes, hidden while inside, and then carry on with their day.

#### Scenario: Hidden while shopping
- **WHEN** a stay guest enters a Sports shop at 16:20
- **THEN** they are not drawn until they leave between 16:35 and 16:50, and then walk on to their accommodation

### Requirement: A full shop turns visitors away

A sports shop SHALL hold at most its design's number of shoppers at once. A visitor who reaches a full shop MUST not enter, is counted as a refusal for reason "full", and carries on without shopping.

#### Scenario: Full slope-side shop
- **GIVEN** a Slope-side shop with 8 shoppers inside
- **WHEN** another visitor reaches it
- **THEN** they do not enter and carry on with their day

### Requirement: Sales and margin

Each shop visit SHALL end in a sale with a 60% chance. A sale's value MUST be drawn between Tl 10 and Tl 80, and the resort MUST earn 25% of it, rounded to whole Taler, booked to the balance as shop income when the visitor leaves the shop. The visit, the sale chance and the value MUST come from the simulation's seeded random numbers so the same game gives the same sales.

#### Scenario: A pair of gloves
- **WHEN** a visitor leaves a Sports shop after a sale of Tl 40
- **THEN** the balance rises by Tl 10 and shop income today shows Tl 10

#### Scenario: Browsing only
- **WHEN** a visitor leaves a shop without a sale
- **THEN** no income is booked

### Requirement: Shop income is its own category

Shop income SHALL be kept as its own income category, today and this season, per sports shop and in total, next to accommodation, lift-pass and rental income. Today's figures MUST reset at the start of each game day and the season figures at the start of each season.

#### Scenario: Category kept apart
- **WHEN** a day brings Tl 900 in lift passes, Tl 200 in rental and Tl 60 in shop sales
- **THEN** the income categories today show Tl 900 lift passes, Tl 200 rental and Tl 60 shops

### Requirement: Shop state is saved

A save SHALL contain every sports shop's shoppers with the time each leaves and whether they will buy, the visitors' shop visits already decided for today, and today's and this season's shop income. Loading and running on MUST give the same sales as running on without saving. A save from before this change MUST load with no shoppers and no shop income.

#### Scenario: Save with shoppers inside
- **WHEN** the player saves with 4 shoppers in a Sports shop, loads the save and lets an hour pass
- **THEN** the same 4 visitors leave at the same times and the same shop income is booked as without the save and load
