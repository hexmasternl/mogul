# motion-time Specification

## Purpose

TBD - created by archiving change game-play-real-time-motion. Update Purpose after archive.

## Requirements

### Requirement: Movement runs in real time at Play

All physical movement SHALL advance in simulation seconds: visitors walking, skiing and riding, lift cables and their carriers. At Play one simulation second MUST pass per real second, so every movement runs at its real-world speed. Movement MUST NOT advance by calendar (game) seconds.

#### Scenario: Walking visitor
- **GIVEN** a visitor walking at 1.2 m/s on open ground
- **WHEN** 10 real seconds pass at Play
- **THEN** the visitor has walked 12 m, give or take one step

#### Scenario: Skier
- **GIVEN** an intermediate visitor skiing a slope at 8 m/s
- **WHEN** 5 real seconds pass at Play
- **THEN** the visitor has skied 40 m along the slope, give or take one step

#### Scenario: Visitor and lift side by side
- **GIVEN** a T-bar running at 3 m/s
- **WHEN** 10 real seconds pass at Play
- **THEN** each of its carriers and each rider on it has moved 30 m along the line

### Requirement: The calendar runs faster than movement

The game calendar SHALL keep advancing 15 game seconds per simulation second by day (and faster during the night fast-forward), independently of movement. A game day from 08:00 to 21:00 MUST take about 52 real minutes at Play.

#### Scenario: One game hour of skiing
- **GIVEN** a skier at 6 m/s at 10:00
- **WHEN** the clock reaches 11:00 at Play
- **THEN** 240 real seconds have passed and the skier has moved about 1 440 m, not 21.6 km

#### Scenario: T-bar ride in game time
- **GIVEN** a 640 m T-bar running at 3 m/s
- **WHEN** a visitor rides it from bottom to top at Play
- **THEN** the ride takes about 213 real seconds and about 53 game minutes

### Requirement: Schedules and waits stay in game time

Fixed times of day (visitor generation, departures, arrivals, lifts opening, heading home, the stuck return and the night), venue stays, the stuck wait and retry timers SHALL be measured in game time on the calendar, not in simulation seconds.

#### Scenario: Venue stay
- **GIVEN** a guest who enters a bar for 60 game minutes at 18:00
- **WHEN** the clock reaches 19:00
- **THEN** the guest leaves the bar, after about 4 real minutes at Play

#### Scenario: Heading home
- **WHEN** the clock reaches 16:00
- **THEN** visitors stop joining lift queues, whatever distance they have covered that day

### Requirement: Game speed scales movement and calendar together

The game speed factor SHALL scale movement and the calendar by the same factor, so both stay in the same ratio at every speed, and the same actions and the same number of steps MUST give the same game state at every speed and frame rate.

#### Scenario: Fastest
- **GIVEN** a T-bar at 3 m/s
- **WHEN** 1 real second passes at Fastest (factor 20)
- **THEN** its carriers have moved 60 m and the clock has advanced 5 game minutes

#### Scenario: Same day at two speeds
- **WHEN** the same resort with visitors and running lifts is run for 10 game hours once at Play and once at Fastest
- **THEN** both runs end with the same game time, balance, visitor positions and states, and lift carrier positions

#### Scenario: Paused
- **WHEN** the game is paused for 30 real seconds with visitors riding and skiing
- **THEN** no visitor, carrier or clock has moved
