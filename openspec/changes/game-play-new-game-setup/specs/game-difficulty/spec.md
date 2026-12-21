# Spec Delta

## Purpose

How hard a game is: the difficulty presets and Custom, the five difficulty values, and the way each value changes money, prices, visitors, weather and lift breakdowns on top of the balance file and the existing rules.

## ADDED Requirements

### Requirement: Five difficulty values

A game's difficulty SHALL consist of five values, each at one of three levels:

| Value | Easy | Normal | Hard |
|---|---|---|---|
| Starting money | × 1.5 | × 1 | × 0.6 |
| Construction prices | × 0.8 | × 1 | × 1.25 |
| Visitor demand | × 1.2 | × 1 | × 0.85 |
| Weather harshness | Mild | Normal | Harsh |
| Breakdown rate | × 0.5 | × 1 | × 1.5 |

The numbers MUST live in one data table, not in code.

#### Scenario: Table drives the values
- **GIVEN** the difficulty table gives Hard starting money × 0.5
- **WHEN** a Hard Career game starts
- **THEN** the starting balance is half the balance file's starting balance

### Requirement: Presets and Custom

The difficulty choice SHALL offer **Easy**, **Normal**, **Hard** and **Custom**, with Normal selected by default. Easy, Normal and Hard set all five values to that level. Custom shows each value with its three levels as tap targets, starting from the last preset shown. The chosen value of each row MUST be visible as text.

#### Scenario: Preset fills every value
- **WHEN** the player picks Hard
- **THEN** all five values show their Hard level

#### Scenario: Custom mix
- **WHEN** the player picks Custom and sets starting money to Easy and breakdown rate to Hard
- **THEN** the game starts with starting money × 1.5, breakdown rate × 1.5 and the other three values at the level they had before

### Requirement: Normal changes nothing

A game on Normal difficulty SHALL behave exactly as a game without difficulty: the same starting balance, prices, arrivals, weather and breakdowns for the same seed and inputs.

#### Scenario: Same as before
- **WHEN** the starter-resort simulation runs once on Normal and once with the pre-change rules
- **THEN** both give the same daily money report

### Requirement: Starting money

A new Career or Scenario game SHALL start with the balance file's starting balance multiplied by its starting money value, rounded to the money rounding step. A scenario with its own start state uses that state's balance instead.

#### Scenario: Easy start
- **GIVEN** a starting balance of Tl 2,000,000 in the balance file
- **WHEN** an Easy Career game starts
- **THEN** the balance is Tl 3,000,000

### Requirement: Construction prices

Every construction price SHALL be multiplied by the construction prices value: lift stations and line metres, buildings, accommodation options, slopes, trees, rocks, earth moved, ground reshaped and land. The preview, the build card and the booked expense MUST show the same multiplied price. Running costs, wages and refunds follow from the multiplied build price where they derive from it, and are otherwise unchanged.

#### Scenario: Hard T-bar
- **GIVEN** the balance file prices a T-bar station at Tl 100,000
- **WHEN** a Hard game previews a T-bar line
- **THEN** each station is priced at Tl 125,000 in the preview and the same amount is booked on Confirm

### Requirement: Visitor demand

The number of stay guests and day visitors generated on a day SHALL be multiplied by the visitor demand value, on top of the season phase demand, the day of the week and the reputation factor.

#### Scenario: Fewer visitors on Hard
- **GIVEN** the same resort, date, reputation and free capacity
- **WHEN** arrivals are generated once on Normal and once on Hard
- **THEN** about 15 % fewer visitors are generated on Hard

### Requirement: Weather harshness

The weather service SHALL apply the weather harshness on top of the climate: **Mild** gives 15 % more precipitation, 0.5 °C colder air and 15 % less wind; **Harsh** gives 15 % less precipitation, 1 °C warmer air and 20 % more wind; **Normal** changes nothing. Weather MUST stay deterministic for the same seed and harshness.

#### Scenario: Harsh season
- **WHEN** the same seed runs one season on Normal and on Harsh
- **THEN** the Harsh season has less fresh snow at Valley and Top and higher wind speeds

### Requirement: Breakdown rate

The random breakdown chance of every lift SHALL be multiplied by the breakdown rate value.

#### Scenario: Easy lifts
- **WHEN** a Worn lift runs for one game hour on Easy
- **THEN** it breaks down with a chance of about 1.5 %

### Requirement: Difficulty is fixed for the game

The difficulty chosen at the start SHALL stay the same for the whole game, including after saving and loading, and MUST NOT be changeable in the game. The Resort settings panel MUST show the game's difficulty as text.

#### Scenario: Shown in settings
- **WHEN** the player opens Resort settings in a Custom game
- **THEN** the panel shows "Custom" and each of the five values with its level, and none of them can be changed
