# accommodation-options Specification

## Purpose

Defines the optional add-ons an apartment or hotel can have, how the player enables and disables them from the details panel with their price, refund and running cost, and the 1 to 5 star rating that follows from them.

## Requirements

### Requirement: Hotel options

A hotel's options SHALL be the add-ons its variant allows in `hotel-catalogue`: swimming pool, sauna, bar and restaurant for a Regular hotel, and those four plus spa, massage salon, nightclub and sushi restaurant for a Luxurious hotel.

#### Scenario: Luxurious hotel options
- **WHEN** the player opens a Luxurious hotel's panel
- **THEN** it lists 8 options, each with an on/off switch

### Requirement: Apartment options

Every apartment SHALL have five optional add-ons, whatever its size and variant: ski room, playroom, laundry, grocery delivery and ski pass desk. The services its variant always includes MUST be listed as included, without a switch.

#### Scenario: Regular apartment options
- **WHEN** the player opens a Small Regular apartment's panel
- **THEN** it lists sauna, extra bathroom and breakfast as included, and the five add-ons with switches

### Requirement: Option price and running cost

Every option SHALL have a one-off price and a running cost per game hour from the price list, and the panel MUST show both next to its switch. A built accommodation starts with no options enabled.

#### Scenario: Prices shown
- **WHEN** the player opens a Regular hotel's panel
- **THEN** each of its 4 options shows its price and its running cost per hour

### Requirement: Enabling an option

Turning an option on SHALL ask for confirmation with on-screen Confirm and Cancel buttons that show the price. Confirm MUST take the price from the balance, enable the option and add its running cost. Cancel MUST change nothing.

#### Scenario: Enable sauna
- **WHEN** the player turns on the sauna of a Regular hotel and confirms
- **THEN** the sauna's price is taken from the balance, the sauna is on and the hotel's running cost rises by the sauna's running cost

#### Scenario: Cancelled
- **WHEN** the player turns on the sauna and taps Cancel
- **THEN** the sauna stays off and the balance is unchanged

### Requirement: Cannot enable without the money

When an option's price is more than the balance, or the balance is negative, Confirm SHALL be disabled with a text reason, following the rule for builds in `build-costs`.

#### Scenario: Too expensive
- **WHEN** the balance is Tl 50,000 and the player turns on a Tl 900,000 swimming pool
- **THEN** Confirm is disabled and the reason says the resort cannot afford it

### Requirement: Disabling an option

Turning an option off SHALL ask for confirmation with on-screen Confirm and Cancel buttons that show the refund. Confirm MUST add 50 % of the option's price to the balance, disable the option and remove its running cost. Cancel MUST change nothing.

#### Scenario: Disable sauna
- **WHEN** the player turns off a sauna bought for Tl 60,000 and confirms
- **THEN** Tl 30,000 is added to the balance, the sauna is off and the running cost drops by the sauna's running cost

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

### Requirement: Stars update at once

When an option is enabled or disabled, the star rating SHALL be recalculated at once, and the panel MUST show the new stars and how many more options the next star needs.

#### Scenario: Next star hint
- **WHEN** a Regular hotel with 1 option enabled is shown
- **THEN** the panel shows 1 star and that 1 more option reaches 2 stars

### Requirement: Stars set the nightly value

Each accommodation SHALL expose a nightly value per guest that follows its stars, read from the nightly value tables in the balance file: one table per accommodation type, and for chalets one per size. More stars MUST mean guests are willing to pay more. The panel MUST show this value, labelled as per guest.

#### Scenario: More stars, higher value
- **WHEN** an apartment goes from 2 to 3 stars
- **THEN** its shown nightly value rises

#### Scenario: Hostel value
- **WHEN** a hostel goes from 1 to 2 stars
- **THEN** its shown nightly value goes from Tl 35 to Tl 45

#### Scenario: Value from the balance file
- **GIVEN** the balance file gives a 3-star hotel a nightly value of Tl 75 per guest
- **WHEN** the file is changed to Tl 85 and a new game is started
- **THEN** a 3-star hotel shows a nightly value of Tl 85 per guest

### Requirement: Options are saved

Enabled options SHALL be saved with the game and restored on load. A save from before this change MUST load with no options enabled.

#### Scenario: Round trip
- **WHEN** a hotel with sauna and bar enabled is saved and loaded
- **THEN** sauna and bar are enabled, and its stars and running cost are the same as before saving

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
