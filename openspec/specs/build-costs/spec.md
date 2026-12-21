# build-costs Specification

## Purpose

Defines what building costs: one tunable price list for every buildable type, how lift, building and terrain-edit prices are worked out, showing the price before Confirm, charging it on Confirm, and refusing to build without the money.

## Requirements

### Requirement: One price list for everything buildable

The game SHALL keep one price list that gives every buildable type, found by its stable catalogue id, a build cost and a running cost per game hour in whole Taler. It MUST cover every tow lift, fixed-grip chairlift, detachable and gondola type, the 6 hotel designs, the 8 apartment designs and every food and drink design (the legacy design included). It MUST also hold a price per tree, per boulder or rock outcrop, per m³ of earth moved and per m² of ground reshaped. The price list MUST be built from the balance file (`balance-parameters`), not from constants in code.

#### Scenario: Every type is priced
- **WHEN** every lift type, hotel design, apartment design and food and drink design in the catalogues is looked up in the price list
- **THEN** each has a build cost above zero and a running cost per game hour above zero

#### Scenario: Missing entry is caught
- **WHEN** a new buildable type is added to a catalogue without a price list entry
- **THEN** an automated check fails and names the type

#### Scenario: Price list follows the balance file
- **WHEN** the balance file gives the Button lift a price per metre of Tl 120
- **THEN** the price list gives the Button lift a price per metre of Tl 120

### Requirement: Bigger and more luxurious costs more

The price list SHALL order build costs and running costs so that a better type never costs less than a simpler one:

- Lifts: Button lift < T-bar < fixed-grip Double < Triple < Quad < detachable Quad < Six < Eight < Gondola 8 < Gondola 10, for the price per station, the price per metre and the running cost.
- Hotels and apartments: within a variant, a bigger size costs more than a smaller one; within a size, Luxurious costs more than Regular.

#### Scenario: Luxurious hotel costs more
- **WHEN** the Small Regular and the Small Luxurious hotel are compared
- **THEN** the Luxurious one has the higher build cost and the higher running cost

#### Scenario: Lift tiers
- **WHEN** the T-bar and the fixed-grip Double are compared
- **THEN** the Double has the higher station price, price per metre and running cost

#### Scenario: Gondola above the detachables
- **WHEN** the detachable Eight and the Gondola 8 are compared
- **THEN** the Gondola 8 has the higher station price, price per metre and running cost

### Requirement: Lift price follows its length

A lift's build price SHALL be worked out unrounded first:

- the type's price per station times the number of stations (two, or three for a gondola with a mid-station)
- plus the type's price per metre times the line length between the end station centres, rounded to whole metres
- plus the price per tree for every tree removed from the lift corridor

The price shown and charged MUST be that amount rounded by the price rounding rule (`price-rounding`).

#### Scenario: Longer line costs more
- **WHEN** two T-bar lines of 400 m and 800 m are priced on open ground with no trees
- **THEN** before rounding, the 800 m line costs exactly 400 times the T-bar price per metre more than the 400 m line

#### Scenario: Trees in the corridor
- **WHEN** a T-bar line removes 25 trees from its corridor
- **THEN** its price before rounding includes 25 times the price per tree

#### Scenario: Mid-station
- **WHEN** two Gondola 8 lines of the same length on open ground are priced, one with a mid-station and one without
- **THEN** before rounding, the line with the mid-station costs exactly one Gondola 8 station price more

#### Scenario: Rounded price
- **GIVEN** the T-bar costs Tl 100,000 per station and Tl 250 per metre
- **WHEN** a 655 m T-bar line on open ground with no trees is priced
- **THEN** the price shown and charged is Tl 364,000

### Requirement: Building price includes clearing

A hotel's or apartment's build price SHALL be its build cost plus the price per tree for every tree removed under it, rounded by the price rounding rule. An apartment's build cost is the design's build cost. A hotel's build cost MUST be the design's build cost times its rooms divided by the rooms of that design's smallest layout (no sections), so a hotel with no sections costs exactly the design's build cost. A hotel's running cost per game hour MUST scale by the same factor.

#### Scenario: Apartment in the forest
- **WHEN** a Medium Regular apartment is placed where 6 trees stand under its footprint
- **THEN** its price is the design's build cost plus 6 times the price per tree, rounded by the price rounding rule

#### Scenario: Smallest hotel
- **WHEN** a Small Regular hotel with no sections is placed on open ground with no trees
- **THEN** its price is the Small Regular design's build cost, rounded by the price rounding rule

#### Scenario: Wider hotel
- **WHEN** a Small Regular hotel with 2 sections on the left and 1 on the right (54 rooms) is placed where 4 trees stand under its footprint
- **THEN** before rounding its price is 3 times the Small Regular design's build cost plus 4 times the price per tree, and its running cost is 3 times the design's running cost

### Requirement: Terrain edit price follows its size

A flatten's price SHALL be worked out unrounded first:

- the earth moved in m³ times the price per m³
- plus the reshaped ground in m² (the square and its blend band) times the price per m²
- plus the price per tree and per rock for every tree, boulder and rock outcrop it clears

Both quantities are rounded up to whole units. The price shown and charged MUST be that amount rounded by the price rounding rule.

#### Scenario: Larger flatten costs more
- **WHEN** a 20 m and a 40 m flatten are priced on the same evenly sloped ground with no trees or rocks
- **THEN** the 40 m flatten costs more than the 20 m flatten

#### Scenario: Clearing a forest patch
- **WHEN** a flatten removes 12 trees and 2 boulders
- **THEN** its price before rounding includes 12 times the price per tree and 2 times the price per rock

### Requirement: Price shown before confirming

Every build tool SHALL show the total price of the current preview as text in its step bar, formatted like the HUD balance (`Tl 684,000`), together with its parts:

- for a lift: the stations, the line and the clearing
- for a building: the building and the clearing
- for a flatten: the earthworks and the clearing

The total MUST be the rounded price. The parts MUST be shown rounded so that they add up to the total (`price-rounding`). The price MUST update whenever the preview changes, and MUST be readable without hovering.

#### Scenario: Price follows the preview
- **WHEN** the player moves a T-bar top station preview further up the hill
- **THEN** the price in the step bar rises to match the longer line

#### Scenario: Round total and parts
- **WHEN** any build preview shows its price
- **THEN** the total is round by the price rounding steps and the shown parts add up to it

### Requirement: Charged on confirm

Confirming or placing a build SHALL take exactly the price shown for that preview from the balance at the moment the build is made. Cancelling, going back or ending a tool without confirming MUST NOT change the balance.

#### Scenario: Balance drops by the shown price
- **WHEN** the balance is Tl 1,000,000 and the player confirms a lift whose step bar shows `Tl 684,000`
- **THEN** the balance becomes Tl 316,000 and the money pill shows it without a flash

#### Scenario: Cancel is free
- **WHEN** the player cancels a build tool after placing previews
- **THEN** the balance is unchanged

### Requirement: Cannot build without the money

A build SHALL NOT be confirmable when its price is more than the current balance, or when the balance is below zero. The Confirm or Place button MUST be disabled and the step bar MUST say why, with the warning icon and a text such as "Not enough money: Tl 684,000 needed." This MUST apply to every build tool, including tools added after this change.

#### Scenario: Too expensive
- **WHEN** the balance is Tl 200,000 and the previewed lift costs Tl 684,000
- **THEN** Confirm is disabled and the step bar shows "Not enough money: Tl 684,000 needed." with the warning icon

#### Scenario: Negative balance
- **WHEN** the balance is −Tl 1,500 and the player previews a flatten that costs Tl 3,000
- **THEN** Confirm is disabled and the step bar says the balance is negative

#### Scenario: Other problems come first
- **WHEN** the preview is invalid for another reason (for example too steep) and also too expensive
- **THEN** the step bar shows the placement reason first, and the price is still shown

### Requirement: Starting balance of a new game

A new game SHALL start with the starting balance from the balance file, which ships as Tl 2,000,000. The amount is the same in every new game. Loading a saved game MUST restore the saved balance instead.

#### Scenario: New game
- **WHEN** the player starts a new game with the shipped balance file
- **THEN** the balance is Tl 2,000,000 before anything is built

#### Scenario: Loaded game keeps its money
- **WHEN** the player loads a game that was saved with a balance of Tl 640,000
- **THEN** the balance is Tl 640,000

### Requirement: Station levelling is priced like a flatten

A lift's price SHALL include a **Terrain work** part when one or more of its stations is levelled. The part MUST be the sum, over every levelling, of the earth moved in m³ times the flatten price per m³, plus the reshaped ground in m² (levelled area and blend band) times the price per m², plus the price per tree and per rock for every tree, boulder and rock outcrop the levelling clears. Trees counted in the Terrain work part MUST NOT also be counted in the lift's clearing part. A lift without levelling MUST NOT show a Terrain work part. The step bar MUST show the part as text next to stations, line and clearing, included in the total and updated whenever the preview changes.

#### Scenario: Terrain work shown
- **WHEN** a tow lift's base station is levelled and the line is valid
- **THEN** the step bar shows a Terrain work part and the total is stations plus line plus clearing plus terrain work

#### Scenario: Steeper spot costs more
- **WHEN** the same base station is previewed on 15° and then on 25° ground
- **THEN** the Terrain work part is higher on the 25° ground

#### Scenario: Charged on confirm
- **WHEN** the player confirms a lift whose step bar total includes Terrain work
- **THEN** the balance drops by exactly that total

### Requirement: Venues are cheap to run

Every food and drink design's running cost per game hour SHALL be at most Tl 2 for every Tl 100,000 of its build cost, which keeps it clearly below that of accommodation of a similar build cost. An automated check MUST fail and name the design when this does not hold.

#### Scenario: Pizzeria
- **WHEN** the Pizzeria's prices are read
- **THEN** its running cost per hour is at most 2 × its build cost / 100,000

#### Scenario: Cheaper to run than an apartment
- **WHEN** a valley venue and an apartment with a similar build cost are compared
- **THEN** the venue has the lower running cost per game hour
