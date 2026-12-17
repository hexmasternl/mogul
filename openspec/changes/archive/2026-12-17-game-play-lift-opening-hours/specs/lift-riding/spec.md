## MODIFIED Requirements

### Requirement: Riders board a passing carrier

A lift SHALL board visitors from the front of its queue onto the carrier that passes its loading point, up to the carrier's free places: one on a Button lift, two on a T-bar, and the seat count on a chairlift. A carrier that passes while nobody waits MUST go up empty. Nobody MUST board while the lift is stopped or before the lifts open. After closing, a lift MUST board only the visitors already in its queue (`lift-opening-hours`).

#### Scenario: Two on a T-bar
- **GIVEN** five visitors in the queue of a running T-bar
- **WHEN** the next carrier passes the loading point
- **THEN** the first two visitors in the queue are on that carrier and three remain in the queue

#### Scenario: Full chair
- **GIVEN** a Quad chairlift with two visitors in its queue
- **WHEN** the next chair passes the loading point
- **THEN** both visitors sit on that chair and the chair has two free places

#### Scenario: Stopped lift
- **GIVEN** a stopped tow lift with visitors in its queue
- **WHEN** 60 real seconds pass at Play
- **THEN** nobody boards

#### Scenario: Before opening
- **GIVEN** a closed lift with a queue at 08:15
- **WHEN** the clock reaches 08:30
- **THEN** the lift starts, the first carrier passing the loading point after 08:30 takes the first riders, and none boarded before

#### Scenario: After closing
- **GIVEN** a T-bar with four visitors in its queue at 17:30
- **WHEN** the next two carriers pass the loading point
- **THEN** all four visitors board and nobody else joins the queue
