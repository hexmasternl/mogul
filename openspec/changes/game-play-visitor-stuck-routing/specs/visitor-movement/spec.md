## MODIFIED Requirements

### Requirement: Stuck visitors

A visitor SHALL become stuck when they are at a place with no lift, slope or walk they may use to go on or to get home, and nothing changes for 5 game minutes. A visitor MUST NOT become stuck while an open slope continues from where they stand (one above their skill is skied as in **Skiing on when a slope is too difficult**), or while they are in the zone of an open lift they may ride. A stuck visitor MUST stay in place, try again when the network changes, and continue as soon as a way exists.

#### Scenario: Dead-end slope
- **GIVEN** a slope whose end zone connects to no lift, no slope and no building
- **WHEN** a visitor skis it to the end and 5 game minutes pass
- **THEN** the visitor is stuck at the end zone

#### Scenario: Fixed by the player
- **GIVEN** a visitor stuck at a slope end zone
- **WHEN** the player builds a lift whose base station lies in that end zone
- **THEN** the visitor joins that lift's queue

#### Scenario: Not stuck in a lift's zone
- **GIVEN** a slope whose end zone contains the entrance of an open T-bar whose top has a slope at the visitor's level
- **WHEN** a visitor reaches the slope's official end point and 5 game minutes pass
- **THEN** the visitor has joined the T-bar's queue or another lift chosen by **Visitors prefer shorter waits**, and is not stuck

### Requirement: Visitors stay within their skill

A visitor SHALL NOT choose a slope whose current colour (`slope-grooming`: one colour harder with moguls) is above their skill, except as in **Skiing on when a slope is too difficult**. They SHALL NOT join a lift unless its top has a way on they can ski or ride, judged over the whole way on: a lift whose top only leads, directly or further on, to slopes above their skill MUST NOT be chosen. A gondola that carries riders down counts as a way down from each upper station.

#### Scenario: Beginner and a red slope
- **GIVEN** a lift whose only slope down is red
- **WHEN** a beginner looks for a lift
- **THEN** the beginner does not queue for that lift

#### Scenario: Beginner and a gondola
- **GIVEN** a gondola whose top station connects only to a red slope
- **WHEN** a beginner looks for a lift
- **THEN** the beginner may queue for the gondola, because they can ride it down again

#### Scenario: Blue slope with moguls
- **GIVEN** a lift whose only slope down is blue and at mogul level 1
- **WHEN** a visitor who skis up to blue looks for a lift
- **THEN** the visitor does not queue for that lift, and does so again once the slope has been groomed

#### Scenario: Too difficult further down
- **GIVEN** a lift whose top has one green slope, ending in a zone whose only way on is a red slope
- **WHEN** a beginner looks for a lift
- **THEN** the beginner does not queue for that lift, although the slope at its top is green

## ADDED Requirements

### Requirement: Lifts count as a way on only for visitors who may ride them

A lift SHALL count as a way on from the zone its entrance lies in only for visitors who may ride it (**Visitors stay within their skill**). A visitor MUST NOT ski a slope into a zone whose only ways on are lifts or slopes above their skill. A lift whose top leads back to its own base, or to other lifts the visitor may ride, MUST still count as a way on.

#### Scenario: Green slope into a zone with only a red lift
- **GIVEN** lift A whose top has two green slopes: slope 1 back to lift A's base, and slope 2 ending in a zone whose only way on is lift B, whose top has only a red slope down
- **WHEN** many beginners get off lift A
- **THEN** they all take slope 1 and none takes slope 2

#### Scenario: A loop still counts
- **GIVEN** a tow lift with one green slope from its top back to its base, and no other way into the valley from there
- **WHEN** a beginner at the base looks for a lift
- **THEN** the beginner may queue for the tow lift

### Requirement: Going on after a slope changes mid-run

A skier whose slope is removed or changed while they ski it SHALL go on from where they stand, along a slope whose strip they are on: one whose current colour below that point is within their skill, otherwise the easiest of them (**Skiing on when a slope is too difficult**). Only when no strip holds them do they go to the nearest zone or lift base with a way on at their skill. They MUST NOT be sent uphill while such a way exists.

#### Scenario: Slope removed under a skier
- **GIVEN** a visitor skiing slope 4 at a point that also lies on blue slope 2's strip, and the visitor skis blue
- **WHEN** the player demolishes slope 4
- **THEN** the visitor skis on along slope 2 from that point and does not walk uphill or become stuck

#### Scenario: Only a too-difficult slope under the skier
- **GIVEN** a novice skiing slope 4 at a point that also lies on red slope 6's strip and on no other slope
- **WHEN** the player demolishes slope 4
- **THEN** the novice skis on along slope 6 at half their pace and complains that it is too difficult

### Requirement: Skiing on from a zone on another slope's run

When a slope's zone lies on another slope's run, above that slope's official end point, and is not a junction zone, visitors SHALL be able to ski on from that zone along the other slope, from where its centre line leaves the zone down to its end zone. The way on MUST be judged by the other slope's current colour below that point, and visitors MUST NOT take it when that colour is above their skill. The slopes themselves MUST NOT change: their paths, zones, colours and saved data stay as built.

#### Scenario: Slope ending partway down another slope
- **GIVEN** blue slope 3 from a lift top to the base of a chairlift, and green slope 5 from another lift top whose end zone the player placed on slope 3's run 250 m above slope 3's official end point, in a different zone from slope 3's end zone
- **WHEN** an intermediate skier reaches slope 5's official end point
- **THEN** they ski on along slope 3 from where slope 3's centre line leaves slope 5's end zone down to slope 3's end zone, and do not stop

#### Scenario: Too hard below
- **GIVEN** the same slopes with slope 3 red below the point where slope 5's end zone lies
- **WHEN** a beginner looks at slope 5 from the lift top
- **THEN** the beginner does not take slope 5 when that is its only way on

### Requirement: Overlapping zones are one place

Two slope zones whose circles overlap SHALL be one place for visitors: from either zone a visitor MAY take every slope that starts in the other zone and join every lift whose base-station entrance lies in the other zone, gliding there as in **Gliding through slope zones**. This MUST apply one step only: a visitor MUST NOT reach a third zone through a zone that only overlaps their own.

#### Scenario: Slope end overlapping a lift's zone
- **GIVEN** a slope whose end zone overlaps a second zone that contains a T-bar's base-station entrance, while the slope's own end zone does not contain it
- **WHEN** a skier who may ride the T-bar reaches the slope's official end point
- **THEN** they glide to the T-bar's queue entrance and join its queue, or another lift chosen by **Visitors prefer shorter waits**

#### Scenario: No chain of zones
- **GIVEN** zone A overlapping zone B, zone B overlapping zone C, and zone A not overlapping zone C
- **WHEN** a visitor is in zone A
- **THEN** the slopes and lifts of zone C are not among their ways on, unless zone B or A has them

### Requirement: Skiing on when a slope is too difficult

A visitor on a slope whose current colour is above their skill SHALL ski on down it instead of stopping, at half their normal pace, and SHALL complain with a negative "too difficult" thought about that slope (`visitor-mood`, **Simulation events change mood**). This applies when the colour rises under them (moguls, a reshaped slope), after **Going on after a slope changes mid-run**, and after **A too-difficult slope only as a last resort**.

#### Scenario: Moguls under a skier
- **GIVEN** a novice skiing a blue slope named Wiese
- **WHEN** the slope reaches mogul level 1 and skis as red while they are on it
- **THEN** the novice skis on to the slope's end at half their pace, their mood falls and their latest thought is "Wiese is too difficult for me."

### Requirement: A too-difficult slope only as a last resort

A visitor at a place SHALL first take a slope within their skill, a lift they may ride or a way home. Only when none exists SHALL they take the open slope from there with the easiest current colour, preferring one whose end has a way on, without waiting first. A visitor MUST NOT become stuck at a place from which any open slope leads on, whatever its colour.

#### Scenario: Only a too-difficult way on
- **GIVEN** a beginner in a zone whose only way on is an open red slope, after the green slope beyond it closed
- **WHEN** the beginner decides where to go
- **THEN** they ski the red slope at half their pace and complain that it is too difficult, and do not become stuck

#### Scenario: Never chosen when there is another way
- **GIVEN** a beginner in a zone with an open green slope and an open red slope
- **WHEN** the beginner decides where to go
- **THEN** they take the green slope
