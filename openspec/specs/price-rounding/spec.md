# price-rounding Specification

## Purpose

TBD - created by archiving change game-economy-balance-parameters. Update Purpose after archive.

## Requirements

### Requirement: Round prices by size

Every one-off price the player sees and pays SHALL be a round number. The price is rounded once, from its unrounded amount, half away from zero, to the step for its size. The steps come from the balance file and ship as:

| Amount | Rounded to |
|---|---|
| Tl 100,000 and up | nearest Tl 1,000 |
| Tl 1,000 to 99,999 | nearest Tl 100 |
| under Tl 1,000 | nearest Tl 10 |

The step is chosen by the unrounded amount. A price above zero MUST NOT round to Tl 0: it becomes one step of its size (Tl 10). A price of zero stays Tl 0.

#### Scenario: Large price
- **WHEN** a price comes to Tl 681,651 before rounding
- **THEN** the player sees and pays Tl 682,000

#### Scenario: Middle price
- **WHEN** a price comes to Tl 52,449 before rounding
- **THEN** the player sees and pays Tl 52,400

#### Scenario: Small price
- **WHEN** a price comes to Tl 455 before rounding
- **THEN** the player sees and pays Tl 460

#### Scenario: Tiny price is not free
- **WHEN** a price comes to Tl 4 before rounding
- **THEN** the player sees and pays Tl 10

#### Scenario: Steps from the file
- **GIVEN** a balance file whose largest step is Tl 5,000 from Tl 100,000
- **WHEN** a price comes to Tl 681,651 before rounding
- **THEN** the player sees and pays Tl 680,000

### Requirement: Round the final price, not its parts

A computed price SHALL be rounded once, on its final amount. Its parts are lift stations, line, clearing, earthworks and slope, and any multiplier applies before rounding. The rounding covers:

- build quotes for lifts, slopes, flattens and buildings
- accommodation option purchases
- build card prices
- area land prices

It does not cover:

- running costs per game hour
- research instalments
- income amounts
- prices the player types in (lift passes, nightly prices, rental)

#### Scenario: Lift with many parts
- **GIVEN** the T-bar costs Tl 100,000 per station and Tl 250 per metre, and Tl 150 per tree
- **WHEN** a 655 m T-bar line that clears 3 trees is priced
- **THEN** the price is Tl 364,000 (Tl 364,200 before rounding)

#### Scenario: Build card shows a round price
- **WHEN** the build menu shows a lift card with its "from" price
- **THEN** the price is round by the steps

#### Scenario: Running costs are not rounded
- **GIVEN** a Small Regular apartment with a running cost of Tl 15 per game hour
- **WHEN** it stands for one game hour
- **THEN** Tl 15 is booked

### Requirement: Shown parts add up to the rounded price

Where a price is shown with its parts, every part SHALL be shown rounded to the step of the rounded total. The difference between the rounded total and the sum of the rounded parts MUST be added to the largest part, so the shown parts add up exactly to the total. A part with an unrounded amount above zero that rounds to Tl 0 MUST still be listed, as `included`.

#### Scenario: Parts add up
- **WHEN** any build preview's step bar shows a total and its parts
- **THEN** the parts add up exactly to the total

#### Scenario: Small clearing on a large lift
- **GIVEN** the T-bar costs Tl 100,000 per station and Tl 250 per metre, and Tl 150 per tree
- **WHEN** a 655 m T-bar line that clears 3 trees is previewed
- **THEN** the step bar shows stations Tl 200,000, line Tl 164,000, clearing `included` and the total Tl 364,000
