## MODIFIED Requirements

### Requirement: Starting and stopping

A gondola SHALL start running when it is built if the lifts are open, and otherwise at the next opening time (`lift-opening-hours`). When it is stopped or started, the line speed MUST change smoothly at no more than 0.5 m/s², and every cabin, on the cable and in the stations, and the wheels MUST follow without jumping. A stopped gondola's cabins MUST stay where they stopped, and riders stay in them.

#### Scenario: Stop
- **WHEN** a gondola running at 6.0 m/s is stopped
- **THEN** it slows to a standstill in at least 12 seconds and all cabins stay where they stopped

#### Scenario: Built after closing
- **WHEN** a gondola is built at 18:30
- **THEN** it stands still until 08:30 the next morning and then starts smoothly
