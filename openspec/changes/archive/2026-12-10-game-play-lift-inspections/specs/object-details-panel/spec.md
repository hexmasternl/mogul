## MODIFIED Requirements

### Requirement: Lift details

The lift panel SHALL show the lift's name or type and its condition as a whole percentage with its band (Good, Worn, Poor, Critical). It MUST also show the lift's status: Running, Broken down, Closed for safety, Mechanic on the way, Being serviced, No certificate, or Awaiting inspection. It MUST also show the number of people in the queue, the wait now (in minutes, or Stopped) and the peak wait today. It MUST also show the Certificate section of `lift-inspections`. The panel MUST update while open.

#### Scenario: Mechanic arrives
- **WHEN** the panel of a broken-down lift is open and the claiming mechanic starts working
- **THEN** the status changes from "Mechanic on the way" to "Being serviced" without reopening the panel

#### Scenario: Queue grows while the panel is open
- **GIVEN** the open panel of a running lift with a capacity of 600 people per hour and 60 people in its queue
- **WHEN** the queue grows to 120 people
- **THEN** the panel shows Queue 120, Wait now 12 min, and a Peak wait today of at least 12 min, without reopening the panel

#### Scenario: Stopped lift
- **WHEN** the panel of a broken-down lift with people in its queue is open
- **THEN** Wait now reads Stopped

#### Scenario: Waiting for a re-inspection
- **WHEN** the panel of a serviced lift with a booked re-inspection is open
- **THEN** the status reads "Awaiting inspection" and Wait now reads Stopped

#### Scenario: Expired certificate
- **WHEN** the panel of a lift whose certificate expired and whose required work is not done is open
- **THEN** the status reads "No certificate"
