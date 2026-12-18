# starter-resort-economy Specification

## Purpose

Defines a reference starter resort, a simulated first season for it and the daily money report it produces, so the early-game economy is measured in the real simulation and held to profit targets.

## Requirements

### Requirement: Reference starter resort

The game SHALL define one reference starter resort in a single place: two 400 m Button lifts, one 640 m T-bar, four 600 m slopes served by them, one Parking lot at its default size connected by road to the main road, one Lift pass office, one Small Regular apartment, and one hired mechanic, with default prices and research budget None.

#### Scenario: Contents
- **WHEN** the reference starter resort is read
- **THEN** it lists exactly two Button lifts of 400 m, one T-bar of 640 m, four slopes of 600 m, one default Parking lot, one Lift pass office, one Small Regular apartment and one mechanic

#### Scenario: Affordable
- **WHEN** the reference starter resort is priced from the shipped balance file, as players pay it
- **THEN** its total is at most 80% of the starting balance

### Requirement: Built through the normal rules

The reference starter resort SHALL be placed on the shipped map at fixed positions in the starting area, through the same validation and pricing a player's build uses. A placement that is no longer valid MUST fail the run with a message naming the structure and the reason.

#### Scenario: Valid placements
- **WHEN** the first-season run builds the reference starter resort on the shipped map
- **THEN** every structure is accepted by the normal build validation and its price is charged from the balance

#### Scenario: Map changed
- **GIVEN** the shipped map changed so the T-bar's top station would be too steep
- **WHEN** the first-season run builds the reference starter resort
- **THEN** the run fails and names the T-bar and the reason "too steep"

### Requirement: Simulated first season

The game SHALL run the reference starter resort through the real simulation, with visitors, weather, reputation, running costs, wages and finance records, from 1 November 2026 to 30 April 2027 of a new game, with no player actions after building. Runs with the same balance values MUST give identical results.

#### Scenario: Whole season
- **WHEN** the first-season run finishes
- **THEN** it has simulated every day from 1 November 2026 to 30 April 2027

#### Scenario: Deterministic
- **WHEN** the first-season run is done twice with the same balance file and tuning
- **THEN** both runs report the same amounts, visitor counts and reputation for every day

### Requirement: Daily money report

The first-season run SHALL report, for each day: income and expense per finance category, the day's result, the balance at day end, day visitors, stay guests, turned-away visitors and the reputation; plus the season totals per category. In the editor a developer MUST be able to start the run from a menu and save the report as a CSV file.

#### Scenario: One row per day
- **WHEN** the report of a finished run is read
- **THEN** it has one row per day from 1 November 2026 to 30 April 2027, each with a column per finance category, the result, the balance, the visitor counts and the reputation

#### Scenario: Totals add up
- **WHEN** the season totals are compared with the daily rows
- **THEN** each category's total equals the sum of its daily amounts

#### Scenario: Export from the editor
- **WHEN** a developer starts the starter resort run from the editor menu
- **THEN** a CSV file with the report is written and its path is logged

### Requirement: The starter resort makes money

The shipped balance values SHALL make the reference starter resort profitable in its first season, checked by an automated test from the run: the season's income MUST be at least 1.5 times its running costs and wages together, construction excluded.

#### Scenario: Season income
- **WHEN** the first-season run finishes with the shipped balance values
- **THEN** the season's income is at least 1.5 times its running costs plus wages

### Requirement: Most high-season days are positive

In the first-season run, at least 75% of the days from 15 December 2026 to 15 March 2027 SHALL end with a positive result (income above expenses, construction excluded).

#### Scenario: High-season days
- **WHEN** the days from 15 December 2026 to 15 March 2027 of the run are counted
- **THEN** at least 75% of them have a positive result

### Requirement: Growth stays a challenge

The reference starter resort's first-season result SHALL stay below the price of a 1,500 m Detachable Quad, so the big lifts remain something to save up for over more than one season, while a first chairlift can be within reach after one.

#### Scenario: Not a cash machine
- **WHEN** the first-season result of the run is compared with the price of a 1,500 m Detachable Quad from the shipped balance file
- **THEN** the result is lower

### Requirement: Targets in one place

The profit targets (the income ratio, the share of positive days and its date window, and the upper bound) SHALL be kept as named values in one place that the test and the report both read, and the report MUST show for each target its value, the measured figure and whether it is met.

#### Scenario: Target summary
- **WHEN** a developer exports the report from the editor
- **THEN** it ends with each target's name, required value, measured figure and met or not met
