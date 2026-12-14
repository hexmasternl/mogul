## MODIFIED Requirements

### Requirement: Schedules and waits stay in game time

Fixed times of day (visitor generation, departures, arrivals, early queueing, lifts opening and closing, heading home, the stuck return and the night), venue stays, the stuck wait and retry timers SHALL be measured in game time on the calendar, not in simulation seconds.

#### Scenario: Venue stay
- **GIVEN** a guest who enters a bar for 60 game minutes at 18:00
- **WHEN** the clock reaches 19:00
- **THEN** the guest leaves the bar, after about 4 real minutes at Play

#### Scenario: Heading home
- **WHEN** the clock reaches the lifts' closing time, 17:30
- **THEN** visitors stop joining lift queues, whatever distance they have covered that day
