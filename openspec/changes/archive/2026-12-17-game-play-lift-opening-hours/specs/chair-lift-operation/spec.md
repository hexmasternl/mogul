## MODIFIED Requirements

### Requirement: Starting and stopping

A chairlift SHALL start running when it is set up if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the cable speed MUST change smoothly at no more than 0.5 m/s², and the chairs and wheels MUST follow the cable without jumping. A stopped lift's chairs MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a Double running at 3.2 m/s is stopped
- **THEN** it slows to a standstill in at least 6.4 seconds and the chairs stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped chairlift is started again
- **THEN** it speeds up smoothly to its set line speed from where the chairs stood

#### Scenario: Set up before opening
- **WHEN** a chairlift is set up at 08:10
- **THEN** it stands still until 08:30 and then starts smoothly
