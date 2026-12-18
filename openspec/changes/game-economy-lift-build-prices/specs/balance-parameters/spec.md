## ADDED Requirements

### Requirement: Lift build prices

The shipped balance file SHALL price every lift type at half of its first-pass price per station and price per metre, so new lifts are within reach of a growing resort. Lift running costs MUST NOT change with it, and the lift tier order and the "First balance targets" MUST still hold. An automated test MUST check reference lines priced from the shipped file on open ground with no trees.

#### Scenario: T-bar reference line
- **WHEN** a 640 m T-bar on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 180,000

#### Scenario: Double reference line
- **WHEN** a 1,000 m fixed-grip Double on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 650,000

#### Scenario: Detachable Quad reference line
- **WHEN** a 1,500 m Detachable Quad on open ground with no trees is priced from the shipped file
- **THEN** its price is Tl 3,675,000

#### Scenario: Running costs unchanged
- **WHEN** the shipped file's lift entries are read
- **THEN** the Button lift runs at Tl 25, the T-bar at Tl 40 and the fixed-grip Double at Tl 90 per game hour

#### Scenario: Targets still hold
- **WHEN** the balance check and the first balance targets run on the shipped file
- **THEN** the check reports no problems and every target is met
