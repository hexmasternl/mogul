# lift-pass-sales Specification

## Purpose

Decides which lift passes visitors buy and books the payment, so the pass prices the player sets turn into lift-pass income.

## Requirements

### Requirement: Day visitors buy a 1-day pass

Every day visitor SHALL buy one 1-day pass at its current price when they arrive. The amount MUST be added to the balance and booked as lift-pass income.

#### Scenario: Morning sales
- **GIVEN** the 1-day pass costs Tl 45
- **WHEN** 10 day visitors arrive
- **THEN** the balance rises by Tl 450 and lift-pass income shows Tl 450

### Requirement: Stay guests buy passes for their whole stay

Each stay guest SHALL buy, on arrival, the cheapest combination of 1, 3, 5 and 7-day passes at their current prices whose days add up to exactly the days of the stay. On a tie in price, the combination with the fewest passes MUST be chosen. A stay longer than 7 days therefore buys more than one pass.

#### Scenario: Ten days
- **GIVEN** the default prices Tl 45, Tl 120, Tl 190 and Tl 250
- **WHEN** a guest arrives for a 10-day stay
- **THEN** the guest buys one 7-day pass and one 3-day pass for Tl 370

#### Scenario: Fourteen days
- **GIVEN** the default prices
- **WHEN** a guest arrives for a 14-day stay
- **THEN** the guest buys two 7-day passes for Tl 500

#### Scenario: Four days
- **GIVEN** the default prices
- **WHEN** a guest arrives for a 4-day stay
- **THEN** the guest buys one 3-day pass and one 1-day pass for Tl 165

### Requirement: Passes are bought at the arrival price

The price paid SHALL be the pass price at the moment of purchase. Later price changes MUST NOT change what a visitor already paid.

#### Scenario: Price raised during a stay
- **GIVEN** a guest who bought a 7-day pass for Tl 250
- **WHEN** the player raises the 7-day price to Tl 280 the next day
- **THEN** nothing more is charged to that guest
