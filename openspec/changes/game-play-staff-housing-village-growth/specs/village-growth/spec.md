# Spec Delta

## Purpose

Defines how the village grows with the resort: plots the player zones, the daily visitor history and village level, the private houses, cafés and shops that appear on plots, their lease income, the Village panel and details, and how it is saved.

## ADDED Requirements

### Requirement: Zoning a village plot

The Services picker SHALL offer a Village plot card that shows its size (24 × 24 m) and its permit fee (Tl 10,000). Choosing it MUST start the service building placement flow: a preview that follows the mouse or a drag, on-screen rotate buttons, validity reasons, marked trees, and **Place**, **Back** and **Cancel**. A touch tap MUST NOT zone a plot by itself.

#### Scenario: Cancel zoning
- **WHEN** the player moves the plot preview and chooses Cancel
- **THEN** no plot is zoned and no money is taken

### Requirement: Plot placement rules

A plot SHALL follow the service building placement rules and lie fully inside the valley, otherwise it is invalid with the reason "outside the valley". A plot MUST NOT overlap another plot or building, and no building may later be placed over a plot. Placing a plot MUST charge the permit fee and remove the marked trees.

#### Scenario: Zone a plot
- **WHEN** the player places a Village plot on flat valley ground and confirms with Place
- **THEN** the plot is zoned, Tl 10,000 is taken from the balance, and an empty plot is shown with a dashed outline and a small sign

#### Scenario: Building over a plot
- **WHEN** an apartment is checked where its footprint overlaps a zoned plot
- **THEN** the placement is invalid with the reason "space taken"

### Requirement: Un-zoning an empty plot

The details panel of an empty plot SHALL offer **Un-zone**, which asks for Confirm / Cancel and then removes the plot without a refund. A plot with a private building on it MUST NOT offer Un-zone.

#### Scenario: Un-zone
- **WHEN** the player chooses Un-zone on an empty plot and confirms
- **THEN** the plot is removed and no money is returned

### Requirement: Daily visitor history

The game SHALL count, for each game day, the number of distinct visitors who were in the resort that day, and keep the counts of the last 7 game days. The 7-day average MUST be the mean of the kept counts, and 0 when none is kept yet.

#### Scenario: Average over a short history
- **GIVEN** a new game that has completed 2 days with 120 and 180 visitors
- **WHEN** the 7-day average is read
- **THEN** it is 150

### Requirement: Village level

At each day change, after the day's visitor count is recorded, the game SHALL set the village level from the 7-day average: level 0 below 100, level 1 from 100, level 2 from 250, level 3 from 500, level 4 from 1,000, level 5 from 2,000 and level 6 from 4,000. The private buildings a level supports MUST be 0, 2, 4, 7, 10, 14 and 20 for levels 0 to 6. The level MAY go down, but private buildings never disappear when it does.

#### Scenario: Level 2
- **WHEN** a day change finds a 7-day average of 300 visitors
- **THEN** the village level is 2 and it supports 4 private buildings

### Requirement: Private buildings grow on free plots

At each day change, after the level is set, if the village has fewer private buildings than its level supports and at least one zoned plot is empty, the game SHALL put exactly one private building, of the kind chosen under "Private building kind", on the empty plot that was zoned first. The building MUST appear at once, facing the same way as the plot. The game MUST send one Info notification "A new <kind> opened in the village" with a **Show me** action that moves the camera to it.

#### Scenario: First growth
- **GIVEN** level 1 and two empty plots, zoned on day 3 and day 5
- **WHEN** the day changes
- **THEN** one Village house appears on the plot zoned on day 3, and an Info notification announces it

### Requirement: Private building kind

With H houses, C cafés and S shops already built, the kind of the next private building SHALL be the first that applies of:
1. If H ≤ C + S, a Village house.
2. Otherwise, if the level is at least 3 and S < C, a Shop.
3. Otherwise, if the level is at least 2, a Café.
4. Otherwise, a Village house.

#### Scenario: Shop at level 3
- **GIVEN** level 3, 3 houses, 2 cafés and no shops
- **WHEN** the next kind is chosen
- **THEN** it is a Shop

#### Scenario: Café at level 2
- **GIVEN** level 2, 2 houses, no cafés or shops and an empty plot
- **WHEN** the day changes
- **THEN** a Café appears on the plot

#### Scenario: No free plot
- **GIVEN** the level supports more buildings than exist but every plot is taken
- **WHEN** the day changes
- **THEN** nothing appears

#### Scenario: Visitors fall away
- **GIVEN** a village with 4 private buildings at level 2
- **WHEN** the 7-day average drops below 100
- **THEN** the level becomes 0 and all 4 buildings stay

### Requirement: Private building models

Each private building kind SHALL have a simple alpine-style model from the shared palette that fits a 24 × 24 m plot: a Village house (two storeys, garden), a Café (terrace with tables) and a Shop (shop window and sign). The models MUST take the four snow levels like other buildings. Several buildings of the same kind MUST NOT all look identical: each uses one of at least two colour variants, chosen by plot.

#### Scenario: Snow on a café
- **WHEN** snow covers the valley
- **THEN** the Café's roof shows snow like the other village buildings

### Requirement: Lease income

Each private building SHALL pay a daily lease: Village house Tl 60, Café Tl 150 and Shop Tl 200. At each day change, after growth, the game MUST add the sum of the leases of all private buildings to the balance as lease income. A building that appeared at that day change pays from the next day change. Each building MUST keep its lease total for the current season.

#### Scenario: Day's lease
- **GIVEN** 2 village houses, 1 café and 1 shop that already stood the previous day
- **WHEN** the day changes
- **THEN** Tl 470 is added to the balance as lease income

### Requirement: Village houses add staff beds

Each Village house SHALL add 2 staff beds to the bed count of `staff-housing`. Cafés and shops add none.

#### Scenario: Houses house staff
- **WHEN** a Village house appears
- **THEN** the staff bed count rises by 2

### Requirement: Village panel

The Resort menu SHALL have a **Village** entry that opens the Village panel by click, tap or keyboard. The panel MUST be anchored to a screen edge, scroll inside the safe area, have a close button, and use targets of at least 44 × 44 reference pixels. Opening it MUST close any other top popup, following the one-popup rule of the Resort menu.

#### Scenario: One popup
- **GIVEN** the notification drawer is open
- **WHEN** the player opens the Village panel from the Resort menu
- **THEN** the notification drawer is closed

### Requirement: Village panel contents

The Village panel SHALL show:
- the village level and the progress to the next level as a bar with text (for example "Level 2 · 7-day average 300 / 500 visitors")
- plots zoned and plots free
- private buildings by kind
- lease income per day and this season
- staff, beds, unhoused staff and the wage premium

The values MUST update while the panel is open.

#### Scenario: Open by touch
- **WHEN** the player taps the Resort pill and then Village
- **THEN** the Village panel opens and shows the current level and progress

#### Scenario: Highest level
- **WHEN** the village is at level 6
- **THEN** the progress shows "Highest level" instead of a next threshold

### Requirement: Plot and private building details

Selecting a plot or private building by click or tap SHALL open its details panel. An empty plot MUST show "Waiting for village growth", the level at which the next private building will appear if the current level supports no more, and **Un-zone**. A private building MUST show its kind, its lease per day and its lease total this season.

#### Scenario: Café details
- **WHEN** the player taps a Café that has paid 10 leases this season
- **THEN** the details show "Café", "Lease Tl 150 per day" and "This season Tl 1,500"

### Requirement: Saving the village

A save SHALL hold every plot with its position, rotation and zoning order, every private building with its plot, kind, colour variant and season lease total, the daily visitor counts kept for the 7-day average, and the village level. Loading MUST restore them so that growth continues as if the game had not been saved. A save from before this change MUST load with no plots, no private buildings, an empty visitor history and level 0.

#### Scenario: Save and continue
- **WHEN** a game with 3 plots, 2 private buildings and 5 days of visitor history is saved and loaded
- **THEN** the plots, buildings, history and level are the same, and the next day change grows and pays leases as it would have without saving

#### Scenario: Old save
- **WHEN** a save from before this change is loaded
- **THEN** there are no plots or private buildings and the village level is 0
