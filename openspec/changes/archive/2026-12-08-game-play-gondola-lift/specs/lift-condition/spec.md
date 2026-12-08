## MODIFIED Requirements

### Requirement: Condition of a new lift

Every built lift (Button lift, T-bar, fixed-grip chairlift, detachable chairlift, gondola) SHALL have a condition between 0% and 100%. A newly built lift MUST start at 100%.

#### Scenario: Built lift
- **WHEN** a T-bar is built
- **THEN** its condition is 100% and its band is Good

#### Scenario: Built gondola
- **WHEN** a Gondola 8 is built
- **THEN** its condition is 100% and its band is Good

### Requirement: Wear while running

A lift's condition SHALL drop for every game hour its cable runs, at its type's wear rate: Button lift 0.4%, T-bar 0.5%, fixed-grip chairlift 0.8%, detachable chairlift 1.2% and gondola 1.4% per running hour. A stopped lift MUST NOT lose condition. Condition MUST NOT go below 0%.

#### Scenario: A day of running
- **WHEN** a Button lift at 100% runs for 10 game hours
- **THEN** its condition is 96%

#### Scenario: Gondola day
- **WHEN** a gondola at 100% runs for 10 game hours at its maximum speed
- **THEN** its condition is 86%

#### Scenario: Stopped lift
- **WHEN** a broken-down lift stands still for 5 game hours
- **THEN** its condition does not change
