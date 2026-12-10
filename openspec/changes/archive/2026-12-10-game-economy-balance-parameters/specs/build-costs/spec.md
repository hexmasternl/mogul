## MODIFIED Requirements

### Requirement: One price list for everything buildable

The game SHALL keep one price list that gives every buildable type, found by its stable catalogue id, a build cost and a running cost per game hour in whole Taler. It MUST cover every tow lift, fixed-grip chairlift, detachable and gondola type, the 6 hotel designs and the 8 apartment designs. It MUST also hold a price per tree, per boulder or rock outcrop, per m³ of earth moved and per m² of ground reshaped. The price list MUST be built from the balance file (`balance-parameters`), not from constants in code.

#### Scenario: Every type is priced
- **WHEN** every lift type, hotel design and apartment design in the catalogues is looked up in the price list
- **THEN** each has a build cost above zero and a running cost per game hour above zero

#### Scenario: Missing entry is caught
- **WHEN** a new buildable type is added to a catalogue without a price list entry
- **THEN** an automated check fails and names the type

#### Scenario: Price list follows the balance file
- **WHEN** the balance file gives the Button lift a price per metre of Tl 120
- **THEN** the price list gives the Button lift a price per metre of Tl 120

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

A hotel's or apartment's build price SHALL be the design's build cost plus the price per tree for every tree removed under it, rounded by the price rounding rule.

#### Scenario: Apartment in the forest
- **WHEN** a Medium Regular apartment is placed where 6 trees stand under its footprint
- **THEN** its price is the design's build cost plus 6 times the price per tree, rounded by the price rounding rule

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

### Requirement: Starting balance of a new game

A new game SHALL start with the starting balance from the balance file, which ships as Tl 2,000,000. The amount is the same in every new game. Loading a saved game MUST restore the saved balance instead.

#### Scenario: New game
- **WHEN** the player starts a new game with the shipped balance file
- **THEN** the balance is Tl 2,000,000 before anything is built

#### Scenario: Loaded game keeps its money
- **WHEN** the player loads a game that was saved with a balance of Tl 640,000
- **THEN** the balance is Tl 640,000
