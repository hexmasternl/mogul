# running-costs Specification

## Purpose

Defines the hourly running cost every built asset charges, booked once per game hour, which may take the balance below zero and survives saving and loading.

## Requirements

### Requirement: Hourly running cost per built asset

Every built lift and every built hotel and apartment SHALL cost its running cost from the price list for every game hour it runs. A lift runs while its cable is running; a building runs for as long as it stands. Trees, rocks and terrain edits have no running cost.

#### Scenario: Running lift
- **WHEN** a T-bar runs for one full game hour
- **THEN** the T-bar's running cost for one hour is taken from the balance

#### Scenario: Stopped lift
- **WHEN** a lift is stopped for a whole game hour
- **THEN** it costs nothing for that hour

#### Scenario: Building
- **WHEN** a Small Luxurious apartment stands for one game hour
- **THEN** its running cost for one hour is taken from the balance

### Requirement: Booked once per game hour

Running costs SHALL accrue with simulated game time and be booked from the balance each time a full game hour has passed, so the balance changes in one visible step per hour rather than every frame. The balance change for the hour is the sum of the recorded parts (see "Recorded per structure"). An asset built or stopped part-way through an hour MUST pay only for the share of the hour it ran. Booking MUST depend only on simulated time, never on the frame rate or game speed.

#### Scenario: Two lifts, one hour
- **WHEN** a Button lift and a T-bar both run for one full game hour
- **THEN** the balance drops once, by the sum of their hourly running costs

#### Scenario: Built half-way through the hour
- **WHEN** a T-bar is built 30 game minutes before the next booking
- **THEN** that booking includes half of the T-bar's hourly running cost

#### Scenario: Same result at any speed
- **WHEN** the same resort runs for 10 game hours once at normal speed and once at a higher game speed
- **THEN** the balance after 10 game hours is the same in both runs

### Requirement: Running costs may overdraw

Running costs SHALL be booked even when they take the balance below zero. The money pill then shows the negative balance as the HUD defines it.

#### Scenario: Into the red
- **WHEN** the balance is Tl 50 and the next booking is Tl 140
- **THEN** the balance becomes −Tl 90

### Requirement: Running costs survive saving

The part of the current game hour already accrued SHALL be saved with the game, so loading a save and running on books the same amounts as running on without saving.

#### Scenario: Save mid-hour
- **WHEN** the player saves 40 game minutes into an hour, loads the save and lets 20 game minutes pass
- **THEN** the booking at the end of the hour is the same as without the save and load

### Requirement: Recorded per structure

Each hourly booking SHALL be recorded in the **Running costs** finance category (see `finance-records`) as one part per structure that ran, plus one resort-wide part for sources without a structure. Each part MUST accrue and carry its own rounding remainder and be booked in whole Taler.

#### Scenario: One part per lift
- **WHEN** a Button lift and a T-bar both run for one full game hour
- **THEN** a Running costs part is recorded for each lift

#### Scenario: Parts add up
- **WHEN** a booking is made with parts for two lifts and a hotel
- **THEN** the drop in balance equals the sum of the three recorded parts

### Requirement: Amenities pay running costs

Every built Lift pass office, Locker room and Toilet block SHALL cost its running cost from the price list for every game hour it stands, booked with the other hourly running costs. A lift's ticket window MUST have no running cost of its own.

#### Scenario: Toilet block standing
- **WHEN** a Toilet block stands for one game hour
- **THEN** Tl 5 is taken from the balance with that hour's running costs
