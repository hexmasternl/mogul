## MODIFIED Requirements

### Requirement: Visitors stay within their skill

A visitor SHALL NOT ski a slope whose colour is above their skill level, and SHALL NOT join the queue of a lift whose end station has no way down they can ski or ride. A gondola that carries riders down counts as a way down from each of its upper stations. A lift that leads only to harder slopes and no ride down MUST NOT be chosen as the nearest lift.

#### Scenario: Beginner and a red slope
- **GIVEN** a lift whose only slope down is red
- **WHEN** a beginner looks for a lift
- **THEN** the beginner does not queue for that lift

#### Scenario: Beginner and a gondola
- **GIVEN** a gondola whose top station connects only to a red slope
- **WHEN** a beginner looks for a lift
- **THEN** the beginner may queue for the gondola, because they can ride it down again

## ADDED Requirements

### Requirement: Riding a gondola

At a gondola station, visitors SHALL be able to board in either direction the gondola runs from that station, and get off at any later station on their way, including the mid-station. A visitor at a gondola's top or mid-station with no slope there they can ski, or who is heading home, MUST ride the gondola down instead of becoming stuck, as long as it runs. A visitor who rides down gets off at the lower station and continues from there as from a slope end zone.

#### Scenario: Ride down after the day
- **GIVEN** a visitor at a gondola's top station at 16:00 whose only way down is a black slope
- **WHEN** they head home
- **THEN** they ride the gondola down to the base station and walk home from there

#### Scenario: Skiing from the mid-station
- **GIVEN** a gondola whose mid-station exit lies in the start zone of a blue slope
- **WHEN** an intermediate skier who boarded at the base chooses that slope
- **THEN** they get off at the mid-station and ski the blue slope

#### Scenario: Stopped gondola
- **GIVEN** a visitor at a gondola's top station with no slope they can ski and the gondola broken down
- **WHEN** 5 game minutes pass
- **THEN** the visitor is stuck at the top station until the gondola runs again

### Requirement: Gondola mid-station connects to slopes

A gondola's mid-station SHALL connect to the slope start zones its exit lies in and the slope end zones its entrance lies in, like a base or end station.

#### Scenario: Slope ends at the mid-station
- **GIVEN** a green slope whose end zone contains a gondola mid-station's entrance
- **WHEN** a beginner skis it to the end
- **THEN** they can queue at the mid-station and ride up or down
