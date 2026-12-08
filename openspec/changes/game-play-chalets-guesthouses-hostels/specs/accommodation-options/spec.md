## ADDED Requirements

### Requirement: Lodging options

Every lodging building SHALL have four optional add-ons by type, each with a one-off price and a running cost per day (charged per game hour as 1/24 of it):

| Type | Option | Price | Running cost / day |
| --- | --- | --- | --- |
| Chalet | Sauna | Tl 60,000 | Tl 120 |
| Chalet | Hot tub | Tl 40,000 | Tl 90 |
| Chalet | Private chef | Tl 30,000 | Tl 450 |
| Chalet | Grocery delivery | Tl 10,000 | Tl 60 |
| Guesthouse | Half board | Tl 50,000 | Tl 200 |
| Guesthouse | Sauna | Tl 60,000 | Tl 120 |
| Guesthouse | Ski room | Tl 40,000 | Tl 30 |
| Guesthouse | Pet-friendly | Tl 5,000 | Tl 20 |
| Hostel | Bar | Tl 80,000 | Tl 250 |
| Hostel | Après-ski bar | Tl 120,000 | Tl 350 |
| Hostel | Ski room | Tl 40,000 | Tl 30 |
| Hostel | Laundry | Tl 20,000 | Tl 30 |

The type's included services MUST be listed as included, without a switch. Enabling and disabling follow the same confirmation, affordability and 50 % refund rules as the other options.

#### Scenario: Chalet panel
- **WHEN** the player opens a Medium chalet's panel
- **THEN** it lists private kitchen and fireplace as included, and sauna, hot tub, private chef and grocery delivery with switches, prices and running costs

#### Scenario: Enable a hostel bar
- **WHEN** the player turns on a hostel's bar and confirms
- **THEN** Tl 80,000 is taken from the balance and the hostel's running cost rises by the bar's running cost

## MODIFIED Requirements

### Requirement: Star rating from options

An accommodation's stars SHALL be its lowest star plus ⌊steps × enabled options ÷ options of the building⌋, where steps is its top star minus its lowest star. A Regular apartment or hotel has lowest star 1 and top star 4, a Luxurious one 2 and 5. A chalet has 2 and 5, a guesthouse 1 and 4, and a hostel 1 and 3.

#### Scenario: Regular hotel stars
- **WHEN** a Regular hotel has 0, 2 or 4 of its 4 options enabled
- **THEN** it has 1, 2 or 4 stars

#### Scenario: Five stars
- **WHEN** a Luxurious hotel has all 8 options enabled
- **THEN** it has 5 stars

#### Scenario: Almost all
- **WHEN** a Luxurious hotel has 7 of its 8 options enabled
- **THEN** it has 4 stars

#### Scenario: Hostel stars
- **WHEN** a hostel has 0, 1, 2, 3 or 4 of its 4 options enabled
- **THEN** it has 1, 1, 2, 2 or 3 stars

#### Scenario: Chalet stars
- **WHEN** a chalet has 0, 2 or 4 of its 4 options enabled
- **THEN** it has 2, 3 or 5 stars

### Requirement: Stars set the nightly value

Each accommodation SHALL expose a nightly value per guest that follows its stars, using the base values of `docs/accomodations.md` §6: the hotel double room ÷ 2 for hotels and guesthouses, the apartment for 4 ÷ 4 for apartments, the chalet for 8 ÷ 8 for chalets and the hostel bed for hostels, so more stars mean guests are willing to pay more. The panel MUST show this value.

#### Scenario: More stars, higher value
- **WHEN** an apartment goes from 2 to 3 stars
- **THEN** its shown nightly value rises

#### Scenario: Hostel value
- **WHEN** a hostel goes from 1 to 2 stars
- **THEN** its shown nightly value goes from Tl 35 to Tl 45
