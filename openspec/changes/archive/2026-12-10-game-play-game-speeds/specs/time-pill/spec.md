## MODIFIED Requirements

### Requirement: Time pill stays current

The time pill SHALL show the current game minute within half a second of real time, at every game speed and during the night fast-forward.

#### Scenario: Minute ticks
- **WHEN** the game runs at Play for four real seconds from 10:00
- **THEN** the time pill shows `10:01` within half a second

#### Scenario: Minute ticks at Fastest
- **WHEN** the game runs at Fastest for one real second from 10:00
- **THEN** the time pill shows `10:05` within half a second
