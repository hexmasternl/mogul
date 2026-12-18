# accommodation-pricing Specification

## Purpose

Lets the player set what a night costs in each apartment and hotel, decides whether arriving guests accept that price, books the payment for the stay, and warns the player when a price keeps guests away.

## Requirements

### Requirement: Nightly price per accommodation

Every apartment, hotel, chalet, guesthouse and hostel SHALL have a nightly price per guest in whole Taler, from 0 to 9,999, that the player sets. A newly built accommodation MUST start at its nightly value rounded to whole Taler.

#### Scenario: New hotel
- **WHEN** the player builds a hotel whose nightly value is Tl 75 per guest
- **THEN** its nightly price is Tl 75

#### Scenario: New chalet
- **WHEN** the player builds a Small chalet with no options, whose nightly value is Tl 40 per guest
- **THEN** its nightly price is Tl 40

#### Scenario: Default follows the stars
- **GIVEN** a Small chalet whose price the player never set
- **WHEN** the player enables every option and the chalet reaches 5 stars
- **THEN** its nightly price is Tl 80

### Requirement: Price row in the details panel

The accommodation details panel SHALL show the nightly price per guest with a − and a + button that change it by Tl 1 per tap, a field to type it, the nightly value per guest next to it for comparison, and the income of one full night (price × beds). Every button MUST be at least 44 × 44 reference pixels, and nothing MAY depend on hover, right-click or a keyboard shortcut. While the field has focus, game keyboard shortcuts MUST NOT act.

#### Scenario: Touch only
- **WHEN** the player taps + three times in a hotel's panel at Tl 75
- **THEN** the hotel's nightly price is Tl 78 and the panel shows the nightly value beside it

#### Scenario: Per guest and full house
- **WHEN** the player opens the panel of a Small chalet (6 beds) priced at Tl 40
- **THEN** the price row is labelled as per guest and the panel shows Tl 240 for a full night

### Requirement: Guests accept or refuse the price

Before a stay guest group arrives at an accommodation, it SHALL compare the nightly price with what it is willing to pay: the accommodation's nightly value × the price reputation multiplier × the group's own tolerance between 0.85 and 1.25. The price reputation multiplier is 1 + the price reputation weight from the balance file × (the reputation factor ÷ the reputation factor at reputation 50 − 1). If the price is higher, the group MUST refuse and not arrive, and the refusal is counted for that accommodation.

#### Scenario: Price far above value
- **GIVEN** a hotel with a nightly value of Tl 75 and a price of Tl 300, at reputation 50
- **WHEN** 20 groups consider the hotel
- **THEN** every group refuses and no guest arrives at that hotel

#### Scenario: Fair price
- **GIVEN** a hotel with its price equal to its nightly value, at reputation 50
- **WHEN** 20 groups consider the hotel
- **THEN** most groups accept

#### Scenario: New resort still finds guests
- **GIVEN** a new resort at its start reputation of 20 and a price reputation weight of 0.1
- **AND** a Small chalet with its price equal to its nightly value
- **WHEN** 100 groups consider the chalet
- **THEN** at least 40 of them accept

#### Scenario: A famous resort can ask more
- **GIVEN** a hotel priced 5% above its nightly value
- **WHEN** the same groups consider it at reputation 100 and at reputation 50
- **THEN** more groups accept at reputation 100

### Requirement: Guests pay for their stay on arrival

A group that accepts SHALL pay the nightly price × the number of guests × the number of nights of the stay when it arrives. The amount MUST be added to the balance and booked as accommodation income.

#### Scenario: A week for two
- **WHEN** a group of 2 arrives for a 7-day stay at Tl 80 per guest per night
- **THEN** the balance rises by Tl 1,120 and accommodation income shows Tl 1,120

### Requirement: Repeated refusals raise a warning

When an accommodation counts 3 or more refusals within 7 game days, the player SHALL get one Warning naming the accommodation and saying its price keeps guests away. The Warning MUST carry the accommodation's location so it offers Show me. It is raised again only after the price changes or after 7 more game days.

#### Scenario: Too expensive
- **WHEN** the third group in 7 days refuses the Alpenhof's price
- **THEN** a Warning "Guests find the Alpenhof too expensive" is raised with Show me, and no second Warning follows for the next refusals that week

#### Scenario: Show me on the accommodation
- **WHEN** the player taps Show me on that Warning
- **THEN** the camera moves so the Alpenhof is at the centre of the screen

### Requirement: Prices and refusals are saved

Nightly prices and refusal counts SHALL be saved with the game and restored on load. A save made before this change MUST load with every accommodation at its nightly value and no refusals.

#### Scenario: Round trip
- **WHEN** the player sets a hotel to Tl 120, saves and loads
- **THEN** the hotel's nightly price is Tl 120
