## MODIFIED Requirements

### Requirement: Starting and stopping

A detachable lift SHALL start running when it is set up if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the line speed MUST change smoothly at no more than 0.5 m/s², and every chair, on the cable and in the stations, and the wheels MUST follow without jumping. A stopped lift's chairs MUST stay where they stopped.

#### Scenario: Stop
- **WHEN** a Quad running at 5.0 m/s is stopped
- **THEN** it slows to a standstill in at least 10 seconds, the chairs in the stations stop at the same moment as those on the cable, and all stay where they stopped

#### Scenario: Restart
- **WHEN** a stopped detachable lift is started again
- **THEN** it speeds up smoothly to its set line speed from where the chairs stood

#### Scenario: Set up after closing
- **WHEN** a detachable lift is set up at 20:00
- **THEN** it stands still until 08:30 the next morning and then starts smoothly
