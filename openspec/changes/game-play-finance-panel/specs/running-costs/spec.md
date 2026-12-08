## MODIFIED Requirements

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

## ADDED Requirements

### Requirement: Recorded per structure

Each hourly booking SHALL be recorded in the **Running costs** finance category (see `finance-records`) as one part per structure that ran, plus one resort-wide part for sources without a structure. Each part MUST accrue and carry its own rounding remainder and be booked in whole Taler.

#### Scenario: One part per lift
- **WHEN** a Button lift and a T-bar both run for one full game hour
- **THEN** a Running costs part is recorded for each lift

#### Scenario: Parts add up
- **WHEN** a booking is made with parts for two lifts and a hotel
- **THEN** the drop in balance equals the sum of the three recorded parts
