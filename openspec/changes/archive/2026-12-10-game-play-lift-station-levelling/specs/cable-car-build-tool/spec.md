## MODIFIED Requirements

### Requirement: Confirm builds the cable car

Confirming a valid, affordable line in step 2 SHALL build the cable car at once: the price is taken from the balance, the base station's levelling is applied when one is planned, the stations, towers, ropes and cabins appear in the world, the marked trees and rocks are removed, the cable car starts running with both cabins at the platforms, and the tool ends.

#### Scenario: Build
- **WHEN** the player confirms a valid Cable car 100 line
- **THEN** the cable car appears with the previewed stations and towers, the marked trees and rocks are gone, the cabins start their first trip, and the Build button is shown again

#### Scenario: Build is paid
- **WHEN** the step bar shows the price for a valid line and the player confirms it
- **THEN** the balance drops by exactly that price

#### Scenario: Build with a levelled base
- **WHEN** the player confirms a valid line whose base station shows a levelling
- **THEN** the ground under the base station and its apron is levelled and blended as previewed

### Requirement: Price in step 2

While the line is valid, the step bar SHALL show the cable car's price and its parts (stations, line, trees cleared, and Terrain work when the base station is levelled) as build-costs defines for lifts. Confirm MUST be disabled, with "Not enough money" and the price needed in the step bar, when the price is more than the balance or the balance is negative.

#### Scenario: Not enough money
- **WHEN** the line is valid but its price is more than the balance
- **THEN** Confirm is disabled and the step bar shows "Not enough money" with the price needed

#### Scenario: Terrain work part
- **WHEN** the line is valid and the base station is levelled
- **THEN** the step bar shows a Terrain work part and the total includes it
