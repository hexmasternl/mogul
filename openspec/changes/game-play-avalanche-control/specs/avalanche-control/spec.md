# Spec Delta

## Purpose

Lets the player pay for avalanche control on exposed slopes and lifts, so they can open safely again after heavy snow.

## ADDED Requirements

### Requirement: Ordering avalanche control

The details panel of an exposed slope or lift with effective danger 3 or more, or closed by an avalanche, SHALL offer an Avalanche control button. Tapping it MUST ask for Confirm or Cancel, showing the price (Tl 4,000) and the duration (3 game hours), and saying that the slope or lift will be closed while the work runs. Confirm MUST add a job to the queue; Cancel MUST change nothing. A slope or lift MUST NOT have more than one job.

#### Scenario: Order on a risky slope
- **WHEN** the player taps Avalanche control on an exposed slope at effective danger 4 and confirms
- **THEN** a job for that slope is in the queue and its panel shows "Avalanche control queued"

#### Scenario: Not offered at low danger
- **WHEN** the player opens the panel of an exposed lift at effective danger 2
- **THEN** there is no Avalanche control button

#### Scenario: No second job
- **WHEN** a slope already has a queued job
- **THEN** its panel shows Cancel control instead of Avalanche control

### Requirement: One team works through the queue

Avalanche control SHALL be done by one team that works on one job at a time, in the order the jobs were confirmed, at any time of day, also during the night fast-forward. A job MUST take 3 game hours from its start.

#### Scenario: Two jobs
- **WHEN** the player confirms jobs on slope A and then slope B at 07:00
- **THEN** slope A's job runs from 07:00 to 10:00 and slope B's from 10:00 to 13:00

### Requirement: Work only on closed slopes and lifts

When a job starts, its slope or lift SHALL be closed with the reason "Avalanche control" if it is open. It MUST stay closed until the job is done. While the job runs, Open MUST be disabled with the reason "Avalanche control in progress".

#### Scenario: Open slope closed for work
- **WHEN** a job starts on an open slope
- **THEN** the slope closes with the reason "Avalanche control" and visitors avoid it

### Requirement: Price is charged at the start

The price of Tl 4,000 SHALL be booked as an avalanche control expense when a job starts, even when the balance goes negative. A job cancelled before it starts MUST cost nothing.

#### Scenario: Charge at start
- **GIVEN** a balance of Tl 10,000
- **WHEN** a queued job starts
- **THEN** the balance is Tl 6,000

### Requirement: Cancelling a job

A queued job SHALL be cancellable from the slope's or lift's panel with Cancel control. A running job MUST NOT be cancellable.

#### Scenario: Cancel a queued job
- **WHEN** the player taps Cancel control on a queued job
- **THEN** the job leaves the queue and nothing is charged

#### Scenario: Running job
- **WHEN** a job is running on a lift
- **THEN** its panel shows "Avalanche control: <minutes> min left" and no Cancel control

### Requirement: Effect of control

When a job is done, its slope or lift SHALL become controlled and an info notification "Avalanche control done on <name>" MUST be raised. It MUST stay controlled until a morning rating puts its area at a higher level than the level at the time the job was done. After the job, a slope or lift closed by auto-close, an avalanche or the job MUST reopen, unless the player had closed it; then it stays closed and Open MUST be available.

#### Scenario: Reopen after control
- **GIVEN** an exposed slope open at level 4 when a job starts on it
- **WHEN** the job is done
- **THEN** its effective danger is 2 and it opens again

#### Scenario: After an avalanche at level 5
- **GIVEN** an exposed lift in an area at level 5 that was hit by an avalanche
- **WHEN** control on it is done
- **THEN** its effective danger is 3, it opens again, and the panel no longer says "Avalanche control needed"

#### Scenario: New snow undoes control
- **GIVEN** a controlled slope done while its area was at level 3
- **WHEN** the next morning rating puts the area at level 4
- **THEN** the slope is no longer controlled and its effective danger is 4

#### Scenario: Settling keeps control
- **GIVEN** a controlled slope done while its area was at level 4
- **WHEN** the next morning rating puts the area at level 3
- **THEN** the slope stays controlled with effective danger 1

### Requirement: Avalanche control is saved

The job queue, the running job with its time left, and each controlled slope and lift with the level it was controlled at SHALL be saved and restored. A save from before this change MUST load with no jobs and nothing controlled.

#### Scenario: Save during a job
- **GIVEN** a job with 1 game hour left
- **WHEN** the player saves and continues
- **THEN** the job finishes 1 game hour later and is not charged again
