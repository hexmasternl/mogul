# lift-condition Specification

## Purpose

Defines how built lifts wear while they run, how their condition is banded, how worn lifts break down at random but deterministically, when a lift must close for safety, and how service or repair restores it.

## Requirements

### Requirement: Condition of a new lift

Every built lift (Button lift, T-bar, fixed-grip chairlift, detachable chairlift, gondola) SHALL have a condition between 0% and 100%. A newly built lift MUST start at 100%.

#### Scenario: Built lift
- **WHEN** a T-bar is built
- **THEN** its condition is 100% and its band is Good

#### Scenario: Built gondola
- **WHEN** a Gondola 8 is built
- **THEN** its condition is 100% and its band is Good

### Requirement: Wear while running

A lift's condition SHALL drop for every game hour its cable runs, at its type's wear rate multiplied by the research lift wear multiplier: Button lift 0.4%, T-bar 0.5%, fixed-grip chairlift 0.8%, detachable chairlift 1.2% and gondola 1.4% per running hour, times the multiplier (1.0 until a research effect changes it). A stopped lift MUST NOT lose condition. Condition MUST NOT go below 0%.

#### Scenario: A day of running
- **WHEN** a Button lift at 100% runs for 10 game hours with no wear research invented
- **THEN** its condition is 96%

#### Scenario: Gondola day
- **WHEN** a gondola at 100% runs for 10 game hours at its maximum speed with no wear research invented
- **THEN** its condition is 86%

#### Scenario: Stopped lift
- **WHEN** a broken-down lift stands still for 5 game hours
- **THEN** its condition does not change

#### Scenario: Wear with lift maintenance research
- **GIVEN** `research.operations.lift-maintenance` is invented
- **WHEN** a detachable chairlift at 100% runs for 10 game hours
- **THEN** its condition is 89.2%

### Requirement: Condition bands

A lift's band SHALL follow from its condition: Good from 80% to 100%, Worn from 50% to below 80%, Poor from 25% to below 50%, and Critical below 25%.

#### Scenario: Band edges
- **WHEN** a lift's condition drops from 80.0% to 79.9%
- **THEN** its band changes from Good to Worn

### Requirement: Random breakdowns

A running lift that is not Critical SHALL roll for a breakdown every game minute. The chance per running hour MUST be 0.5% when Good, 3% when Worn and 10% when Poor. The rolls MUST come from a seeded random stream that is saved, so the same save and the same inputs give the same breakdowns.

#### Scenario: Not certain
- **WHEN** a Worn lift runs for one game hour
- **THEN** it breaks down with a chance of about 3%, and otherwise keeps running

#### Scenario: Deterministic
- **WHEN** the same save is loaded twice and run for the same game time with the same commands
- **THEN** the same lifts break down at the same game minutes

### Requirement: Broken-down lift stops

When a lift breaks down, it SHALL stop with its normal smooth stop and its status MUST become "Broken down". It MUST stay stopped until a mechanic repairs it, and a notification "<lift> has broken down" MUST be raised.

#### Scenario: Breakdown
- **WHEN** a running T-bar breaks down
- **THEN** it slows to a standstill as it does when stopped, shows "Broken down", and a notification is raised

#### Scenario: No mechanic
- **WHEN** a lift breaks down and the resort has no mechanics
- **THEN** it stays stopped for as long as the game runs

### Requirement: Closing at Critical

When a lift's condition drops below 25%, it SHALL stop with its normal smooth stop and its status MUST become "Closed for safety". It MUST stay stopped until a mechanic services it, and a notification "<lift> is closed for safety" MUST be raised.

#### Scenario: Worn out
- **WHEN** a running lift's condition drops from 25.0% to 24.9%
- **THEN** it stops, shows "Closed for safety", and a notification is raised

### Requirement: Restoring after work

When a mechanic finishes a service or repair on a lift, the lift's condition SHALL be set to 100%. A lift that was broken down or closed for safety MUST start again with its normal smooth start, and a notification "<lift> is running again" MUST be raised for it, unless the lift has no valid certificate or waits for an incident inspection (`lift-inspections`). Such a lift MUST stay stopped with condition 100% until the inspection passes, and the "running again" notification MUST be raised only when it starts.

#### Scenario: Repair finished
- **WHEN** a mechanic finishes repairing a broken-down chairlift at 41%
- **THEN** its condition is 100%, its band is Good, and it speeds up smoothly to its set line speed

#### Scenario: Service while running
- **WHEN** a mechanic finishes servicing a running Button lift at 78%
- **THEN** its condition is 100% and the lift was not stopped during the service

#### Scenario: Repair after a major incident
- **WHEN** a mechanic finishes repairing a lift that had a major incident
- **THEN** its condition is 100%, it stays stopped with status "Awaiting inspection", and no "running again" notification is raised yet

#### Scenario: Service after a failed inspection
- **WHEN** a mechanic finishes servicing a lift whose certificate was withdrawn
- **THEN** its condition is 100% and it stays stopped until its re-inspection passes

### Requirement: No mechanics warning

The first time any lift turns Worn while no mechanic is employed, the notification "Lifts need maintenance: build a maintenance garage and hire a mechanic" SHALL be raised. It MUST NOT be raised again until mechanics have been employed and then all dismissed.

#### Scenario: First worn lift
- **WHEN** the resort's first lift turns Worn and there are no mechanics
- **THEN** the warning is raised once
