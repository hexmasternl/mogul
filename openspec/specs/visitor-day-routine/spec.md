# visitor-day-routine Specification

## Purpose

Describes a visitor's day: when they go out to ski or board, when they come back, what they do in the evening, and when a stay ends.

## Requirements

### Requirement: Skiing needs a lift and slope loop

Visitors SHALL only go out to ski or board while the resort has at least one lift whose end station connects to the start zone of a slope, and at least one slope whose end zone connects to a lift's queue. While there is no such loop, stay guests MUST stay in their accommodation and no day visitors come.

#### Scenario: A lift with no slope
- **GIVEN** a resort with one tow lift and no slopes, and stay guests in a hotel
- **WHEN** the morning comes
- **THEN** the guests stay inside the hotel and no day visitor arrives

#### Scenario: First loop is built
- **GIVEN** a resort with one tow lift and stay guests in a hotel
- **WHEN** the player confirms a slope that starts at the lift's end station and ends at its base station, during the morning
- **THEN** guests start leaving the hotel to ski within one game hour

### Requirement: Going out in the morning

On each day of their stay, stay guests SHALL leave their accommodation to ski or board at a start time spread between the time lifts open and 11:00. Day visitors MUST go out directly after they arrive.

#### Scenario: Morning start
- **GIVEN** a resort with a lift and slope loop and 20 stay guests
- **WHEN** the morning passes
- **THEN** guests leave the hotel at different times between lift opening and 11:00, not all at once

### Requirement: Late arrivals stay in

Stay guests who arrive at 16:00 or later SHALL NOT go out to ski or board on their arrival day.

#### Scenario: Evening arrival
- **WHEN** a group of stay guests arrives at 17:30
- **THEN** they stay in their accommodation (or go to an evening venue) and do not go to a lift that day

### Requirement: Heading home at 16:00

From 16:00, visitors SHALL stop joining lift queues. Visitors already in a queue or on a lift MUST finish their ride. Every skiing visitor then skis down to the end zone nearest their accommodation or parking lot that they can reach, takes off their skis or board, and walks back.

#### Scenario: Last run
- **GIVEN** a visitor at the top of a lift at 15:58
- **WHEN** the clock passes 16:00
- **THEN** the visitor skis down without taking another lift and walks back to their accommodation from the end zone

#### Scenario: In the queue at four
- **GIVEN** a visitor in a lift queue at 16:00
- **WHEN** their turn comes
- **THEN** they still ride the lift and then ski down towards home

### Requirement: Evening at bars, restaurants and dancings

After skiing, stay guests SHALL visit the resort's open bars, restaurants and dancings in the evening, each for a while, and then return to their accommodation before the night. A visitor inside a venue MUST NOT be drawn.

#### Scenario: Après-ski
- **GIVEN** a resort with a village pub and stay guests back from skiing
- **WHEN** the evening passes
- **THEN** some guests walk to the pub, are hidden while inside, walk back to their accommodation, and every guest is in their accommodation by 21:00

#### Scenario: No venues
- **GIVEN** a resort without bars, restaurants or dancings
- **WHEN** the evening passes
- **THEN** guests stay in their accommodation after skiing

### Requirement: Stays end on the departure day

On the morning after the last day of their stay, stay guests SHALL leave their accommodation and the resort before lifts open, and their beds become free.

#### Scenario: Departure
- **GIVEN** a group whose 3-day stay began on Monday
- **WHEN** Thursday morning comes
- **THEN** the group leaves, is removed from the resort, and the accommodation has their beds free again
