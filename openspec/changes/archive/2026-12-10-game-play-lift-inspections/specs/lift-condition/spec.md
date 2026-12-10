## MODIFIED Requirements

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
