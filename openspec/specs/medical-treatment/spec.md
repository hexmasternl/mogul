# medical-treatment Specification

## Purpose

TBD - created by archiving change game-play-ski-patrol-rescue. Update Purpose after archive.

## Requirements

### Requirement: Patients at the medical centre

A built medical centre SHALL take every patient brought to it or walking in, with no limit on how many it treats at once. A patient inside the medical centre MUST NOT be drawn.

#### Scenario: Several patients
- **GIVEN** a medical centre treating 3 patients
- **WHEN** a patroller hands over a fourth
- **THEN** the medical centre treats 4 patients

### Requirement: Treatment time

A moderately injured patient SHALL be treated for 2 game hours, and a minor walk-in for 30 game minutes, counted from when they enter the medical centre.

#### Scenario: Moderate patient
- **WHEN** a moderately injured visitor is handed over at 11:20
- **THEN** their treatment ends at 13:20

### Requirement: Insurance fee

When a treatment ends, the medical centre SHALL book an insurance fee to the balance: Tl 400 for a moderately injured patient and Tl 80 for a minor walk-in. The fee MUST be booked as income from medical care.

#### Scenario: Fees for a day
- **GIVEN** one moderate patient and two minor walk-ins finish treatment today
- **WHEN** the treatments end
- **THEN** Tl 560 has been added to the balance

### Requirement: After treatment

After treatment a visitor SHALL leave the medical centre and walk home to their accommodation or parking lot, and MUST NOT ski again that day. A day visitor with a moderate injury MUST leave the resort with their group. A stay guest with a moderate injury MUST end their stay early, leaving the next morning with their group as on a departure day.

#### Scenario: Stay guest after a moderate injury
- **GIVEN** a stay guest with 3 more nights booked
- **WHEN** their treatment for a moderate injury ends
- **THEN** they walk back to their accommodation and leave with their group the next morning, and their beds become free

#### Scenario: Minor walk-in
- **WHEN** a minor walk-in's treatment ends
- **THEN** they walk home and do not ski again that day, but go out skiing the next day of their stay

### Requirement: Treatment statistics

The game SHALL count, per game day, the patients treated at each medical centre and the fees it booked, starting at zero when the lifts open.

#### Scenario: Counting a day
- **GIVEN** one moderate patient and one minor walk-in treated today
- **WHEN** the medical centre's statistics are read
- **THEN** they show 2 patients and Tl 480 in fees

### Requirement: Saving treatment

A save SHALL hold every patient with their medical centre, severity and time left in treatment, and each medical centre's statistics for today. Loading MUST continue every treatment where it was. A save from before this change MUST load with no patients.

#### Scenario: Treatment survives save and load
- **GIVEN** a patient with 40 game minutes of treatment left
- **WHEN** the game is saved and loaded
- **THEN** the treatment ends 40 game minutes later and the fee is booked once
