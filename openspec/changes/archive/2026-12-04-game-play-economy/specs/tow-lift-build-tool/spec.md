## MODIFIED Requirements

### Requirement: Confirm builds the lift

Confirming a valid line in step 2 SHALL build the tow lift at once: the lift's price is taken from the balance, the stations, poles, cable and carriers appear in the world, the trees in the corridor are removed, the lift starts running, and the tool ends.

#### Scenario: Build
- **WHEN** the player confirms a valid Button lift line
- **THEN** the lift appears with the previewed stations and poles, the marked trees are gone, the cable and carriers are moving, and the Build button is shown again

#### Scenario: Build is paid
- **WHEN** the step bar shows `Tl 684,000` for a valid T-bar line and the player confirms it
- **THEN** the balance drops by exactly Tl 684,000

#### Scenario: Cancel in step 2
- **WHEN** the player chooses Cancel in step 2
- **THEN** nothing is built, all previews are removed, the balance is unchanged, and the tool ends

## ADDED Requirements

### Requirement: Lift price in step 2

While the line is valid in step 2, the step bar SHALL show the lift's price and its parts (stations, line, trees cleared) as build-costs defines. Confirm MUST be disabled, with the reason in the step bar, when the price is more than the balance or the balance is negative.

#### Scenario: Not enough money
- **WHEN** the line is valid but its price is more than the balance
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price needed
