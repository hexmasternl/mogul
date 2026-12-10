# research-budget Specification

## Purpose

Defines how the resort funds research: a monthly budget chosen from presets, paid in daily instalments that never take the balance below zero, and turned into research points.

## Requirements

### Requirement: Monthly budget presets

The player SHALL set the monthly research budget by choosing one of four presets: **None** (Tl 0), **Low** (Tl 20,000), **Medium** (Tl 50,000) and **High** (Tl 120,000). The preset amounts MUST come from one data table. A new game MUST start at None.

#### Scenario: New game
- **WHEN** a new game starts
- **THEN** the research budget is None, Tl 0 per month

#### Scenario: Choose a preset
- **WHEN** the player chooses Medium
- **THEN** the research budget is Tl 50,000 per month

### Requirement: Daily instalment

At each game day change the resort SHALL pay one instalment of the budget ÷ the number of days in the month of the day that ends, rounded down to whole Taler. On the last day of the month the instalment MUST also include the rounding remainder, so that a full month at one budget costs exactly the budget.

#### Scenario: 30-day month
- **WHEN** the budget is Tl 50,000 and a day in November ends
- **THEN** the balance drops by Tl 1,666, except on 30 November, when it drops by Tl 1,686

#### Scenario: Full month
- **WHEN** the budget stays at Tl 20,000 for all of February 2028 (29 days)
- **THEN** the instalments in that month add up to exactly Tl 20,000

### Requirement: Budget changes apply to the next instalment

A budget change SHALL take effect from the next instalment. Instalments already paid MUST NOT be refunded or topped up.

#### Scenario: Mid-month raise
- **WHEN** the budget is Low and the player switches to High at 14:00 on 10 January
- **THEN** the instalment at the end of 10 January is High's daily amount for January, and earlier January instalments stay as they were

### Requirement: Booked as research expense

Each instalment SHALL be booked as one expense in the **Research** category, so that reports can tell research spending apart from other costs.

#### Scenario: Category
- **WHEN** an instalment of Tl 1,612 is paid
- **THEN** one expense of Tl 1,612 in the Research category is booked

### Requirement: Research never overdraws

An instalment SHALL be paid only when the balance is at least the instalment. When it is not, nothing MUST be paid, no research points are earned that day, and research is **paused for lack of money**. Research MUST resume by itself at the first day change where the instalment can be paid.

#### Scenario: Not enough money
- **WHEN** the balance is Tl 900 and the instalment is Tl 1,666
- **THEN** the balance stays Tl 900, no points are earned, and research is paused for lack of money

#### Scenario: Resume
- **WHEN** research is paused for lack of money and the balance is Tl 5,000 at the next day change with an instalment of Tl 1,666
- **THEN** the instalment is paid, points are earned, and research is no longer paused

### Requirement: One warning per shortfall

When research becomes paused for lack of money, the player SHALL get one Warning notification. No further notification MUST be raised until research has resumed and run short again.

#### Scenario: Several short days
- **WHEN** the balance is too low at three day changes in a row
- **THEN** exactly one Warning notification about paused research is raised

### Requirement: Taler become research points

Every instalment paid SHALL add research points at a rate from the data table of 1 point per Tl 1,000. Fractions of a point MUST be kept, so that no money paid is lost to rounding.

#### Scenario: Fractional points
- **WHEN** two instalments of Tl 1,666 are paid
- **THEN** 3.332 research points have been earned

### Requirement: Budget None pauses research

At a budget of None, no instalment SHALL be paid and no points earned. Progress already made MUST be kept, and no lack-of-money warning MUST be raised.

#### Scenario: Pause by choice
- **WHEN** a switched-on project has 30 of 60 points and the player sets the budget to None for 20 days
- **THEN** the project still has 30 points and no warning has been raised

### Requirement: Spending is tracked

The game SHALL track the research money paid in the current calendar month and in the current season year, counted from the most recent 1 November.

#### Scenario: Month total resets
- **WHEN** a new calendar month starts
- **THEN** the money paid this month is Tl 0 and the season total is unchanged
