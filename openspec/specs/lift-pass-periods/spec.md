# lift-pass-periods Specification

## Purpose

Defines the peak, standard and low price periods of the ski season, the percentage the player sets for each, and the effective lift-pass price on a date, so pass prices follow the busy and quiet weeks of the calendar.

## Requirements

### Requirement: Every season date has a price period

Every date from 1 November to 30 April SHALL fall in exactly one price period. **Peak:** 20 Dec–6 Jan, 1 Feb–10 Mar, and Easter Sunday −9 to +8 days. **Low:** 1 Nov–19 Dec, 7–31 Jan and 17–30 Apr. **Standard:** every other date. The Easter weeks MUST win over the low dates of April.

#### Scenario: Christmas
- **WHEN** the date is 28 December 2026
- **THEN** the price period is peak

#### Scenario: January
- **WHEN** the date is 12 January 2027
- **THEN** the price period is low

#### Scenario: Spring
- **WHEN** the date is 15 March 2027
- **THEN** the price period is standard

#### Scenario: Easter in late April
- **GIVEN** Easter Sunday 2028 is 16 April
- **WHEN** the date is 20 April 2028
- **THEN** the price period is peak, not low

### Requirement: A percentage per period

Each price period SHALL have a percentage that the player sets, a whole multiple of 5 from 50 % to 200 %. A new game MUST start with 100 % for every period. A value outside the range or not a multiple of 5 MUST be limited to the range and rounded to the nearest multiple of 5.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** peak, standard and low are each 100 %

#### Scenario: Out of range
- **WHEN** the player types 250 into the peak percentage
- **THEN** the peak percentage is 200 %

### Requirement: Effective price of a day pass

On a date, the effective price of the 1-, 3-, 5- and 7-day passes SHALL be the pass's base price × the percentage of that date's period / 100, rounded half up to whole Taler and limited to 0–999. The season pass price MUST NOT depend on the period.

#### Scenario: Peak price
- **GIVEN** the 1-day pass costs Tl 45 and peak is 120 %
- **WHEN** a 1-day pass is priced on 28 December 2026
- **THEN** its effective price is Tl 54

#### Scenario: Low price rounds
- **GIVEN** the 3-day pass costs Tl 125 and low is 85 %
- **WHEN** a 3-day pass is priced on 12 January 2027
- **THEN** its effective price is Tl 106

#### Scenario: Limited to 999
- **GIVEN** the 7-day pass costs Tl 900 and peak is 150 %
- **WHEN** a 7-day pass is priced on 28 December 2026
- **THEN** its effective price is Tl 999

#### Scenario: Season pass unaffected
- **GIVEN** the season pass costs Tl 450 and low is 80 %
- **WHEN** the season pass is priced on 12 January 2027
- **THEN** its price is Tl 450

### Requirement: Periods switch with the calendar

The period, and with it the effective prices, SHALL change automatically when the game date moves into another period, without any action by the player.

#### Scenario: Into the Christmas peak
- **GIVEN** peak is 120 %, low is 100 % and the 1-day pass costs Tl 45
- **WHEN** the date changes from 19 to 20 December 2026
- **THEN** the effective 1-day price changes from Tl 45 to Tl 54

### Requirement: Period percentages are saved

The period percentages SHALL be saved with the game and restored on load. A save from before price periods existed MUST load with 100 % for every period.

#### Scenario: Round trip
- **WHEN** the player sets peak to 115 %, saves and loads the game
- **THEN** peak is 115 %

#### Scenario: Older save
- **WHEN** a save from before this change is loaded
- **THEN** peak, standard and low are 100 %
