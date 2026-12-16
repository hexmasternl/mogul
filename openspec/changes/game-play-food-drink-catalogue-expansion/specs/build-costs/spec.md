# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

### Requirement: Venues are cheap to run

Every food and drink design's running cost per game hour SHALL be at most Tl 2 for every Tl 100,000 of its build cost, which keeps it clearly below that of accommodation of a similar build cost. An automated check MUST fail and name the design when this does not hold.

#### Scenario: Pizzeria
- **WHEN** the Pizzeria's prices are read
- **THEN** its running cost per hour is at most 2 × its build cost / 100,000

#### Scenario: Cheaper to run than an apartment
- **WHEN** a valley venue and an apartment with a similar build cost are compared
- **THEN** the venue has the lower running cost per game hour
