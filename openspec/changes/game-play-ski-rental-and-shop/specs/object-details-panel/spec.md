# Spec Delta

## ADDED Requirements

### Requirement: Ski rental details

Selecting a Ski rental or Slope-side rental SHALL open a details panel with the building's name, the people in its line now, the visitors served today, its rental income today and the rental price row. The panel MUST update while open.

#### Scenario: Line grows while open
- **GIVEN** the open panel of a Slope-side rental with 4 people in its line
- **WHEN** 6 more rental visitors arrive
- **THEN** the panel shows 10 in line without reopening

### Requirement: Rental price row

The ski rental details panel SHALL show the resort-wide rental price per day with a − and a + button that change it by Tl 1 per tap, a field to type it, the rental value of Tl 30 beside it, and a note that the price applies to every rental. Every button MUST be at least 44 × 44 reference pixels and nothing MAY depend on hover, right-click or a keyboard shortcut. While the field has focus, game keyboard shortcuts MUST NOT act.

#### Scenario: Touch only
- **WHEN** the player taps + three times in a Ski rental's panel at Tl 25
- **THEN** the rental price is Tl 28 for every rental and the panel shows the rental value beside it

#### Scenario: Typing a price
- **WHEN** the player types 30 into the price field and presses Q while the field has focus
- **THEN** the field shows 30 and no game shortcut acts

### Requirement: Sports shop details

Selecting a Sports shop or Slope-side shop SHALL open a details panel with the building's name, its shoppers inside now out of its capacity, the visits and sales today, and its shop income today, with no price controls. The panel MUST update while open.

#### Scenario: Shop panel
- **WHEN** the player taps a Slope-side shop with 3 shoppers inside that has made 12 sales today worth Tl 105 to the resort
- **THEN** the panel shows "Slope-side shop", 3 / 8 shoppers, 12 sales and Tl 105 income today
