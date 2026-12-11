# lift-pass-pricing Specification

## Purpose

Defines the four lift pass types the player prices, the limits on those prices, the Lift passes panel in the Resort menu, and how prices are saved, so the visitor simulation can sell passes at the player's prices.

## Requirements

### Requirement: Price limits

A pass price SHALL be a whole number of Taler from 0 to 999. A price of 0 means the pass is free. The game MUST NOT require longer passes to cost more, but the Lift passes panel MUST show each day pass's price per day next to it so the player can compare, and next to the season pass how many 1-day passes at the base price it is worth, to one decimal.

#### Scenario: Price per day
- **WHEN** the 5-day pass costs Tl 190
- **THEN** the panel shows `Tl 38 / day` next to it

#### Scenario: Season pass in day passes
- **WHEN** the season pass costs Tl 450 and the 1-day pass Tl 45
- **THEN** the panel shows `= 10.0 day passes` next to the season pass

#### Scenario: Out of range
- **WHEN** the player types 1500 into a price field
- **THEN** the field shows 999 and the price is limited to Tl 999

### Requirement: Lift passes panel from the Resort menu

The Resort menu SHALL have a **Lift passes** entry, below Settings, with an icon and its label, that opens the **Lift passes** panel by click or tap. The panel MUST list the five pass types, each with its name, a price field, a − and a + button that change the price by Tl 1 per tap, and the price per day (or, for the season pass, its worth in day passes). The panel MUST have **Apply** and **Cancel** buttons. Every button MUST be at least 44 × 44 reference pixels. Nothing in the panel MAY depend on hover, right-click or a keyboard shortcut.

#### Scenario: Open the panel
- **WHEN** the player taps the Resort pill and then Lift passes
- **THEN** the Lift passes panel opens with the five passes and their current prices

#### Scenario: Touch only
- **WHEN** the player raises the 1-day price from Tl 45 to Tl 48 with three taps on + and taps Apply
- **THEN** the 1-day pass costs Tl 48

#### Scenario: Cancel
- **WHEN** the player changes prices and taps Cancel
- **THEN** the panel closes and all prices are as they were before it opened

### Requirement: Game shortcuts suspended while typing a price

While a price field has keyboard focus, game keyboard shortcuts (camera keys, build shortcuts) SHALL NOT act on the keys typed.

#### Scenario: Typing digits
- **WHEN** the player types into the 3-day price field
- **THEN** the camera does not move and no tool starts

### Requirement: Prices are saved

The pass prices SHALL be saved with the game and restored on load. A save made before pass prices existed MUST load with the default prices, and a save made before the season pass existed MUST load with its saved day-pass prices and the default season pass price.

#### Scenario: Round trip
- **WHEN** the player sets the 7-day pass to Tl 230, saves and loads the game
- **THEN** the 7-day pass costs Tl 230

#### Scenario: Older save
- **WHEN** a save from before pass prices existed is loaded
- **THEN** the five passes have the default prices

#### Scenario: Save from before the season pass
- **WHEN** a save with the 1-day pass at Tl 50 from before the season pass existed is loaded
- **THEN** the 1-day pass costs Tl 50 and the season pass Tl 450

### Requirement: Five lift pass types

The resort SHALL offer exactly five lift pass types: **1 day**, **3 days**, **5 days**, **7 days** and **Season**. Each has a stable id that never changes between versions, a display name and a price in whole Taler that the player sets. A new game starts with the default prices Tl 45 (1 day), Tl 120 (3 days), Tl 190 (5 days), Tl 250 (7 days) and Tl 450 (Season).

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the five pass types exist with prices Tl 45, Tl 120, Tl 190, Tl 250 and Tl 450

### Requirement: Price periods in the Lift passes panel

The Lift passes panel SHALL have a Price periods section with one row each for peak, standard and low: the name, the date ranges in words, the expected demand as a share of peak demand, a − and a + button that change the percentage by 5 % per tap, and the percentage. It MUST show today's period and the date it next changes. Changes take effect on Apply and are discarded by Cancel. Every button MUST be at least 44 × 44 reference pixels.

#### Scenario: Raise the peak
- **WHEN** the player taps + on peak four times and taps Apply
- **THEN** peak is 120 %

#### Scenario: Today's period
- **GIVEN** the date is 12 January 2027
- **WHEN** the player opens the Lift passes panel
- **THEN** it shows that today is in the low period until 31 January

#### Scenario: Demand preview
- **WHEN** the player opens the Lift passes panel
- **THEN** the peak row shows its expected demand (for example 80–100 % of peak) as text, without hover

### Requirement: Today's price and sales per pass in the panel

For each pass type the Lift passes panel SHALL show today's effective price when it differs from the base price, the number sold today and the number sold this season. For the season pass the number sold this season is the number of holders.

#### Scenario: Peak day
- **GIVEN** the 1-day pass costs Tl 45, peak is 120 % and the date is 28 December 2026
- **WHEN** the player opens the Lift passes panel
- **THEN** the 1-day row shows `Today Tl 54`

#### Scenario: Sales counts
- **GIVEN** 120 1-day passes sold today and 30 season passes sold this season
- **WHEN** the player opens the Lift passes panel
- **THEN** the 1-day row shows 120 sold today and the season row shows 30 sold this season

### Requirement: The panel fits every resolution

When the Lift passes panel does not fit the screen at the current resolution and UI scale, its content SHALL scroll by drag, touch swipe or mouse wheel, while Apply and Cancel stay visible.

#### Scenario: Small screen
- **GIVEN** a 1280 × 720 screen at the largest UI scale
- **WHEN** the player opens the Lift passes panel
- **THEN** Apply and Cancel are visible and the rows scroll
