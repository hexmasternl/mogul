# resort-statistics Specification

## Purpose

Defines the resort's statistics history: one entry per game day with visitor, satisfaction, lift and slope figures, a complaint counter per kind and place, the season-year roll-over into weekly entries, the size limits, and saving.

## Requirements

### Requirement: One day entry per game day

The game SHALL record one day entry for every game day, closed at the nightly update after the reputation update. A day entry MUST hold the date, arrivals (stay guests, day visitors, per skill level), the peak visitors present, the satisfaction figures, lift rides and slope runs (in total and per lift or slope), the per-lift wait and uptime figures, and that day's complaints. Days outside the season MUST also get an entry, with zero visitors, rides and runs.

#### Scenario: A busy day
- **GIVEN** on a season day 120 stay guests and 80 day visitors arrive, and visitors ride the Dorfbahn 900 times and ski the Wiese 450 times
- **WHEN** the night passes
- **THEN** a day entry for that date exists with 120 stay arrivals, 80 day arrivals, at least 900 rides with 900 on the Dorfbahn, and 450 runs on the Wiese

#### Scenario: Off-season day
- **GIVEN** a game day in July
- **WHEN** the night passes
- **THEN** a day entry for that date exists with zero arrivals, rides and runs, and the reputation and resort value after that night

#### Scenario: Fast-forward
- **WHEN** the game fast-forwards over 5 nights
- **THEN** 5 day entries are added, one per date, in date order

### Requirement: Satisfaction figures

The day entry SHALL store the reputation and resort value as they are after that night's reputation update. The average day rating of a day MUST be the sum of the day ratings recorded that day divided by their count, and MUST be reported as "no ratings" when the count is 0.

#### Scenario: No ratings yet
- **GIVEN** a day on which no visitor day ratings were recorded
- **WHEN** its average day rating is read
- **THEN** it is reported as "no ratings", not 0

### Requirement: Slope runs

A slope run SHALL be counted for a slope when a visitor reaches the end of that slope while skiing it.

#### Scenario: Run on the Wiese
- **WHEN** a visitor skis the Wiese from its start to its end
- **THEN** today's runs on the Wiese go up by 1

### Requirement: Lift uptime

For each lift the game SHALL count operating minutes (game minutes in which the lifts are open) and carrying minutes (operating minutes in which the lift's wait is not Stopped). Uptime MUST be carrying minutes divided by operating minutes; with no operating minutes it MUST be reported as "no data".

#### Scenario: Breakdown
- **GIVEN** the lifts are open 480 game minutes and the Dorfbahn is broken down for 120 of them
- **WHEN** its uptime for that day is read
- **THEN** it is 75 %

### Requirement: Complaints

The game SHALL count complaints per day by kind and place (a lift or a slope). It MUST count a **long wait** complaint at a lift for every visitor who boards it after more than 15 game minutes in its queue, and a **lift stopped** complaint at a lift for every visitor queueing at it or riding it when it breaks down or closes for safety. Other systems MUST be able to add complaint kinds without changing saved data of existing kinds.

#### Scenario: Long wait
- **GIVEN** a visitor who has queued 22 game minutes at the Dorfbahn
- **WHEN** the visitor boards
- **THEN** today's long wait complaints at the Dorfbahn go up by 1

#### Scenario: Breakdown with a queue
- **GIVEN** 30 visitors in the Dorfbahn queue and 12 riding it
- **WHEN** the Dorfbahn breaks down
- **THEN** today's lift stopped complaints at the Dorfbahn go up by 42

### Requirement: Season-year roll-over

The season year SHALL run from 1 November to 31 October. When the nightly update closes 31 October, the day entries of that season year MUST be summed into weekly entries (Monday to Sunday, with shorter first and last weeks), holding the summed counts, the peak visitors of the week as its maximum, and the reputation and resort value of its last day; the day entries of that season year are then removed.

#### Scenario: New season year
- **GIVEN** day entries for every day from 1 November 2026 to 31 October 2027
- **WHEN** the night after 31 October 2027 passes
- **THEN** the 2026/27 season year is kept as weekly entries whose arrivals add up to the daily arrivals, and the day entries start again from 1 November 2027

### Requirement: Bounded history

The statistics SHALL keep day entries for the current season year only and weekly entries for at most the last 10 earlier season years. When an 11th earlier season year would be kept, the oldest MUST be dropped.

#### Scenario: Eleven seasons
- **GIVEN** weekly entries for 10 earlier season years
- **WHEN** another season year rolls over
- **THEN** 10 earlier season years are kept and the oldest one is gone

### Requirement: Structure totals per season year

For every kept season year the statistics SHALL keep, per lift and per slope, the totals of rides or runs, boardings and wait, operating and carrying minutes, and complaints per kind. A demolished lift or slope MUST still count in the resort totals.

#### Scenario: Demolished lift
- **GIVEN** a lift with 500 rides this season year
- **WHEN** it is demolished
- **THEN** this season year's total rides still include those 500 rides

### Requirement: Statistics are saved

Saving SHALL store today's entry so far, the day entries, the weekly entries and the per-structure season totals, with complaint kinds stored by name. Loading MUST restore them. A save without statistics MUST load with empty history and today's entry starting at the load moment.

#### Scenario: Round trip
- **GIVEN** a game with 40 day entries and 2 earlier season years
- **WHEN** it is saved and loaded
- **THEN** the same 40 day entries, the same weekly entries and today's figures so far are present

#### Scenario: Older save
- **WHEN** a save from before statistics existed is loaded
- **THEN** the game loads with no day or weekly entries, and the next night adds the first day entry

### Requirement: Recording is cheap and deterministic

Recording statistics SHALL NOT allocate memory in a simulation step and MUST NOT change the simulation. The same save advanced the same way MUST give the same statistics.

#### Scenario: Same result after reload
- **WHEN** a game is saved, loaded, and both the original and the loaded game advance one game day
- **THEN** both have identical day entries
