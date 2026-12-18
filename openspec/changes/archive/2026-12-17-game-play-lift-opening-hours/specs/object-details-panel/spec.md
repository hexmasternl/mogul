## ADDED Requirements

### Requirement: Lift hours status

Besides the statuses of *Lift details*, the lift panel SHALL show the status "Closing" while a lift empties after closing, and "Closed – opens 08:30" (with the opening time from the lift hours) while an able lift is stopped by the lift hours; Wait now then reads Closed. A fault or works status MUST take precedence over both. The panel MUST update while open.

#### Scenario: Closing time
- **GIVEN** the open panel of a running lift with 20 people in its queue
- **WHEN** the clock passes 17:30
- **THEN** the status reads "Closing" while the queue empties, and "Closed – opens 08:30" with Wait now Closed once the lift has stopped, without reopening the panel

#### Scenario: Broken down after closing
- **WHEN** the panel of a lift that broke down and is not repaired is open at 19:00
- **THEN** the status reads "Broken down", not "Closed – opens 08:30"

#### Scenario: Before opening
- **WHEN** the panel of a working lift is opened at 08:10
- **THEN** the status reads "Closed – opens 08:30" and Wait now reads Closed
