## MODIFIED Requirements

### Requirement: One price list for everything buildable

The game SHALL keep one price list that gives every buildable type, found by its stable catalogue id, a build cost and a running cost per game hour in whole Taler. It MUST cover every tow lift, fixed-grip chairlift, detachable and gondola type, the 6 hotel designs and the 8 apartment designs. It MUST also hold a price per tree, per boulder or rock outcrop, per m³ of earth moved and per m² of ground reshaped.

#### Scenario: Every type is priced
- **WHEN** every lift type, hotel design and apartment design in the catalogues is looked up in the price list
- **THEN** each has a build cost above zero and a running cost per game hour above zero

#### Scenario: Missing entry is caught
- **WHEN** a new buildable type is added to a catalogue without a price list entry
- **THEN** an automated check fails and names the type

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

A lift's build price SHALL be the type's price per station times the number of stations (two, or three for a gondola with a mid-station), plus the type's price per metre times the line length between the end station centres rounded to whole metres, plus the price per tree for every tree removed from the lift corridor.

#### Scenario: Longer line costs more
- **WHEN** two T-bar lines of 400 m and 800 m are priced on open ground with no trees
- **THEN** the 800 m line costs exactly 400 times the T-bar price per metre more than the 400 m line

#### Scenario: Trees in the corridor
- **WHEN** a T-bar line removes 25 trees from its corridor
- **THEN** its price includes 25 times the price per tree

#### Scenario: Mid-station
- **WHEN** two Gondola 8 lines of the same length on open ground are priced, one with a mid-station and one without
- **THEN** the line with the mid-station costs exactly one Gondola 8 station price more
