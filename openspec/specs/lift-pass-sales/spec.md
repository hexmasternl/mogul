# lift-pass-sales Specification

## Purpose

Decides which lift passes visitors buy and books the payment, so the pass prices the player sets turn into lift-pass income.

## Requirements

### Requirement: Day visitors buy a 1-day pass

Every day visitor who is not a season-pass holder SHALL buy one 1-day pass at its effective price (see `lift-pass-periods`) when they are served at a sales point (see `lift-pass-offices`), not on arrival. The amount MUST be added to the balance and booked as lift-pass income. A day visitor who gives up in a pass line MUST pay nothing.

#### Scenario: Morning sales
- **GIVEN** the 1-day pass costs Tl 45 and today's period is at 100 %
- **WHEN** 10 day visitors are served at a Lift pass office
- **THEN** the balance rises by Tl 450 and lift-pass income shows Tl 450

#### Scenario: Peak sales
- **GIVEN** the 1-day pass costs Tl 45 and peak is 120 %
- **WHEN** 10 day visitors are served on 28 December 2026
- **THEN** the balance rises by Tl 540

#### Scenario: Gave up
- **WHEN** a day visitor gives up in a pass line
- **THEN** nothing is booked for them and they leave the resort

### Requirement: Stay guests buy passes for their whole stay

Each stay guest SHALL buy, when first served at a sales point during their stay, the cheapest combination of 1, 3, 5 and 7-day passes at their effective prices of that moment whose days add up to exactly the days left in the stay, today included. On a tie in price, the combination with the fewest passes MUST be chosen. A stay with more than 7 days left therefore buys more than one pass. A stay guest who never gets served MUST pay nothing for passes.

#### Scenario: Ten days
- **GIVEN** the default prices and 100 % in every period
- **WHEN** a guest on a 10-day stay is served on the first day of the stay
- **THEN** the guest buys one 7-day pass and one 3-day pass for Tl 370

#### Scenario: Fourteen days
- **GIVEN** the default prices and 100 % in every period
- **WHEN** a guest on a 14-day stay is served on the first day
- **THEN** the guest buys two 7-day passes for Tl 500

#### Scenario: Four days
- **GIVEN** the default prices and 100 % in every period
- **WHEN** a guest on a 4-day stay is served on the first day
- **THEN** the guest buys one 3-day pass and one 1-day pass for Tl 165

#### Scenario: Started a day late
- **GIVEN** the default prices and 100 % in every period
- **WHEN** a guest on a 5-day stay who stayed in on the first day is served on the second day
- **THEN** the guest buys one 3-day pass and one 1-day pass for Tl 165

#### Scenario: Christmas week
- **GIVEN** the default prices and peak at 120 %
- **WHEN** a guest on a 7-day stay is served on 26 December 2026
- **THEN** the guest buys one 7-day pass for Tl 300

### Requirement: Passes are bought at the arrival price

The price paid SHALL be the effective pass price at the moment the visitor is served at a sales point, for the period of that day. Later price or period changes MUST NOT change what a visitor already paid, and a visitor who arrived before a price change and is served after it MUST pay the new price.

#### Scenario: Price raised during a stay
- **GIVEN** a guest who bought a 7-day pass for Tl 250
- **WHEN** the player raises the 7-day price to Tl 280 the next day
- **THEN** nothing more is charged to that guest

#### Scenario: Stay runs into the peak
- **GIVEN** a guest who bought a 7-day pass for Tl 250 on 17 December 2026 at 100 %
- **WHEN** the peak period at 120 % starts on 20 December
- **THEN** nothing more is charged to that guest

#### Scenario: Price raised while in line
- **GIVEN** a day visitor waiting in a pass line when the 1-day pass costs Tl 45
- **WHEN** the player raises it to Tl 50 before the visitor is served
- **THEN** the visitor pays Tl 50

### Requirement: Sales are counted per pass type

Every pass sold SHALL be counted under its pass type, today and this season, alongside the money. A stay guest who buys a 7-day and a 3-day pass counts one 7-day and one 3-day pass. Today's counts MUST reset at the start of each game day and the season counts at the start of each season, and both MUST be saved.

#### Scenario: Ten days
- **GIVEN** the default prices and 100 % in every period
- **WHEN** a guest on a 10-day stay is served on the first day
- **THEN** the 7-day and 3-day counts each rise by 1 today and this season

#### Scenario: New day
- **WHEN** the game day changes
- **THEN** every count for today is 0 and the season counts are unchanged

### Requirement: Season-pass holders buy nothing

A season-pass holder SHALL NOT be served at a sales point or charged for any 1-, 3-, 5- or 7-day pass.

#### Scenario: Holder at the resort
- **WHEN** a season-pass holder skis a day at the resort
- **THEN** no pass sale is booked for them
