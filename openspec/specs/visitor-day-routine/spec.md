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

On each day of their stay, stay guests SHALL leave their accommodation to ski or board at a start time spread between the early-queueing time (08:00) and 11:00. Day visitors MUST go out directly after they arrive. A visitor who reaches a lift before opening MUST join its queue and wait for it to open (`lift-opening-hours`).

#### Scenario: Morning start
- **GIVEN** a resort with a lift and slope loop and 20 stay guests
- **WHEN** the morning passes
- **THEN** guests leave the hotel at different times between 08:00 and 11:00, not all at once

#### Scenario: Early guest
- **WHEN** a stay guest leaves their hotel at 08:00 and reaches a lift at 08:12
- **THEN** they join its queue and board when it opens at 08:30

### Requirement: Late arrivals stay in

Stay guests who arrive at 16:00 or later SHALL NOT go out to ski or board on their arrival day.

#### Scenario: Evening arrival
- **WHEN** a group of stay guests arrives at 17:30
- **THEN** they stay in their accommodation (or go to an evening venue) and do not go to a lift that day

### Requirement: Heading home at closing time

From the lifts' closing time (17:30), visitors SHALL stop joining lift queues. Visitors already in a queue or on a lift MUST finish their ride. Every skiing visitor then skis down to the end zone nearest their accommodation or parking lot that they can reach, takes off their skis or board, and walks back.

#### Scenario: Last run
- **GIVEN** a visitor at the top of a lift at 17:28
- **WHEN** the clock passes 17:30
- **THEN** the visitor skis down without taking another lift and walks back to their accommodation from the end zone

#### Scenario: In the queue at closing
- **GIVEN** a visitor in a lift queue at 17:30
- **WHEN** their turn comes
- **THEN** they still ride the lift and then ski down towards home

#### Scenario: In the queue at four
- **GIVEN** a visitor in a lift queue at 16:00
- **WHEN** they have ridden the lift and finished their run at 16:20
- **THEN** they join a lift queue again instead of heading home

### Requirement: Evening at bars, restaurants and dancings

After skiing, stay guests SHALL visit the resort's open bars, restaurants and dancings within reach in the evening, following the venues' opening hours, seats and spend per visit (`venue-opening-hours`, `venue-visits`). Each visit lasts a while, and then the guests return to their accommodation. No new visit starts after 20:30, and every guest MUST have left their venue by 21:00. A visitor inside a venue MUST NOT be drawn, except partygoers on a slopeside terrace (`apres-ski-parties`). Stay guests who partied at a slopeside venue go home after skiing down, and may still visit an open valley venue before 20:30.

#### Scenario: Après-ski
- **GIVEN** a resort with a Village Pub and stay guests back from skiing
- **WHEN** the evening passes
- **THEN** some guests walk to the pub after 16:30, pay, are hidden while inside, walk back to their accommodation, and every guest has left the pub by 21:00

#### Scenario: Venues closed in the afternoon
- **GIVEN** a resort with only a Village Pub and stay guests back from skiing at 16:05
- **WHEN** the clock is between 16:05 and 16:30
- **THEN** no guest is inside the pub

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

### Requirement: Lunch stop during the ski day

A skier SHALL be able to stop once per day for lunch, between 11:30 and 14:00, at an open mountain or slopeside venue beside the slope they are on (`venue-visits`). After the stop they ski on from the same slope, and the stop does not change their homeward time.

#### Scenario: Back on the slope
- **GIVEN** a skier who stopped at a Panorama restaurant at 12:10 for 40 minutes
- **WHEN** the stop ends
- **THEN** the skier puts their skis on and continues down the same slope
