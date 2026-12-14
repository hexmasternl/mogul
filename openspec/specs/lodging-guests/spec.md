# lodging-guests Specification

## Purpose

TBD - created by archiving change game-play-chalets-guesthouses-hostels. Update Purpose after archive.

## Requirements

### Requirement: Star range by type

Each lodging type SHALL have a lowest and a top star: chalet 2 and 5, guesthouse 1 and 4, hostel 1 and 3. A hostel MUST never show more than 3 stars.

#### Scenario: Hostel cap
- **WHEN** a hostel has all its options enabled
- **THEN** it has 3 stars

#### Scenario: Bare chalet
- **WHEN** a chalet has no options enabled
- **THEN** it has 2 stars

### Requirement: Nightly value per type

A lodging building's nightly value per guest SHALL follow its type, its stars and, for chalets, its size, from the nightly value tables in the balance file. The shipped values are:

| Stars | Small chalet | Medium chalet | Large chalet | Guesthouse | Hostel |
| --- | --- | --- | --- | --- | --- |
| ★ | — | — | — | Tl 35 | Tl 35 |
| ★★ | Tl 40 | Tl 55 | Tl 75 | Tl 45 | Tl 45 |
| ★★★ | Tl 50 | Tl 75 | Tl 110 | Tl 70 | Tl 60 |
| ★★★★ | Tl 65 | Tl 100 | Tl 150 | Tl 110 | — |
| ★★★★★ | Tl 80 | Tl 130 | Tl 200 | — | — |

#### Scenario: Three-star hostel
- **WHEN** a hostel has 3 stars
- **THEN** its nightly value is Tl 60 per guest

#### Scenario: Bare small chalet
- **WHEN** a Small chalet has no options enabled
- **THEN** its nightly value is Tl 40 per guest

#### Scenario: Built-out small chalet
- **WHEN** a Small chalet has every option enabled
- **THEN** its nightly value is Tl 80 per guest

#### Scenario: Five-star chalet
- **WHEN** a Large chalet has 5 stars
- **THEN** its nightly value is Tl 200 per guest

### Requirement: Stay guests in lodging

Chalets, guesthouses and hostels SHALL take stay guests like apartments and hotels: their capacity counts as beds, arriving groups check the nightly price against the nightly value, accepted stays pay the nightly price × guests × nights as accommodation income, and refusals count towards the price warning.

#### Scenario: A week in a hostel
- **WHEN** a group of 3 accepts a 7-night stay in a hostel at Tl 40 per guest
- **THEN** the balance rises by Tl 840, booked as accommodation income, and the hostel has 3 fewer free beds for those nights

### Requirement: Each type attracts its own budgets

A stay group that books a lodging building SHALL get a budget drawn from that type's budget mix in `lodging-catalogue`, using the game's seeded random source. Over many bookings the budget shares MUST approach the mix.

#### Scenario: Only economy in hostels
- **WHEN** 1,000 groups book hostels
- **THEN** every one of them has the economy budget

#### Scenario: Chalet guests
- **WHEN** 1,000 groups book chalets
- **THEN** each has the premium or luxury budget, and each budget has between 40 % and 60 % of them

### Requirement: Beds count in their budget class

The resort value's accommodation factor SHALL count hostel and guesthouse beds as beds for economy and standard visitors (regular beds), and chalet beds as beds for premium and luxury visitors (luxurious beds), next to the apartment and hotel beds.

#### Scenario: Building a chalet
- **WHEN** a Large chalet is built and the resort value is recalculated
- **THEN** the luxurious beds rise by 12 and the regular beds are unchanged

#### Scenario: Building a hostel
- **WHEN** a Medium hostel is built and the resort value is recalculated
- **THEN** the regular beds rise by 48

### Requirement: Lodging is saved

A save SHALL contain every built lodging building with its design, position, rotation and floor height, plus its options, nightly price, refusals and guests. Loading MUST restore them, with the same stars, nightly value and running cost. A save from before this change MUST load with no lodging buildings.

#### Scenario: Round trip
- **WHEN** a game with a Small guesthouse with sauna enabled, a price of Tl 42 and 4 guests is saved and loaded
- **THEN** the guesthouse stands in the same place with sauna enabled, a price of Tl 42 and the same 4 guests
