## MODIFIED Requirements

### Requirement: Starting and stopping

A built tow lift SHALL start running when it is built if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When the lift is stopped or started, the cable speed MUST change smoothly at no more than 0.5 m/s², and the carriers and wheels MUST follow the cable without jumping. A stopped lift's carriers MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a T-bar running at 3.0 m/s is stopped
- **THEN** it slows to a standstill in at least 6 seconds and the carriers stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped lift is started again
- **THEN** it speeds up smoothly to its set line speed from where the carriers stood

#### Scenario: Built after closing
- **WHEN** a T-bar is built at 18:00
- **THEN** it stands still until 08:30 the next morning and then starts smoothly
