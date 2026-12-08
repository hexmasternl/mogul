# Spec Delta

## MODIFIED Requirements

### Requirement: One price list for everything buildable

The game SHALL keep one price list that gives every buildable type, found by its stable catalogue id, a build cost and a running cost per game hour in whole Taler. It MUST cover every tow lift, fixed-grip chairlift and detachable type, the 6 hotel designs, the 8 apartment designs and the 2 leisure designs. It MUST also hold a price per tree, per boulder or rock outcrop, per m³ of earth moved and per m² of ground reshaped.

#### Scenario: Every type is priced
- **WHEN** every lift type, hotel design, apartment design and leisure design in the catalogues is looked up in the price list
- **THEN** each has a build cost above zero and a running cost per game hour above zero

#### Scenario: Missing entry is caught
- **WHEN** a new buildable type is added to a catalogue without a price list entry
- **THEN** an automated check fails and names the type

#### Scenario: Ice rink is cheaper than the spa
- **WHEN** the Ice rink and the Spa & wellness are compared
- **THEN** the Ice rink has the lower build cost and the lower running cost
