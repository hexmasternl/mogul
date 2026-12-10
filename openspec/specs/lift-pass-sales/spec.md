# lift-pass-sales Specification

## Purpose

Decides which lift passes visitors buy and books the payment, so the pass prices the player sets turn into lift-pass income.

## Requirements

### Requirement: Day visitors buy a 1-day pass

Every day visitor SHALL buy one 1-day pass at its current price when they are served at a sales point (see `lift-pass-offices`), not on arrival. The amount MUST be added to the balance and booked as lift-pass income. A day visitor who gives up in a pass line MUST pay nothing.

#### Scenario: Morning sales
- **GIVEN** the 1-day pass costs Tl 45
- **WHEN** 10 day visitors are served at a Lift pass office
- **THEN** the balance rises by Tl 450 and lift-pass income shows Tl 450

#### Scenario: Gave up
- **WHEN** a day visitor gives up in a pass line
- **THEN** nothing is booked for them and they leave the resort

### Requirement: Stay guests buy passes for their whole stay

Each stay guest SHALL buy, when first served at a sales point during their stay, the cheapest combination of 1, 3, 5 and 7-day passes at their current prices whose days add up to exactly the days left in the stay, today included. On a tie in price, the combination with the fewest passes MUST be chosen. A stay with more than 7 days left therefore buys more than one pass. A stay guest who never gets served MUST pay nothing for passes.

#### Scenario: Ten days
- **GIVEN** the default prices Tl 45, Tl 120, Tl 190 and Tl 250
- **WHEN** a guest on a 10-day stay is served on the first day of the stay
- **THEN** the guest buys one 7-day pass and one 3-day pass for Tl 370

#### Scenario: Fourteen days
- **GIVEN** the default prices
- **WHEN** a guest on a 14-day stay is served on the first day
- **THEN** the guest buys two 7-day passes for Tl 500

#### Scenario: Four days
- **GIVEN** the default prices
- **WHEN** a guest on a 4-day stay is served on the first day
- **THEN** the guest buys one 3-day pass and one 1-day pass for Tl 165

#### Scenario: Started a day late
- **GIVEN** the default prices
- **WHEN** a guest on a 5-day stay who stayed in on the first day is served on the second day
- **THEN** the guest buys one 3-day pass and one 1-day pass for Tl 165

### Requirement: Passes are bought at the arrival price

The price paid SHALL be the pass price at the moment the visitor is served at a sales point. Later price changes MUST NOT change what a visitor already paid, and a visitor who arrived before a price change and is served after it MUST pay the new price.

#### Scenario: Price raised during a stay
- **GIVEN** a guest who bought a 7-day pass for Tl 250
- **WHEN** the player raises the 7-day price to Tl 280 the next day
- **THEN** nothing more is charged to that guest

#### Scenario: Price raised while in line
- **GIVEN** a day visitor waiting in a pass line when the 1-day pass costs Tl 45
- **WHEN** the player raises it to Tl 50 before the visitor is served
- **THEN** the visitor pays Tl 50
