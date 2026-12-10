## MODIFIED Requirements

### Requirement: Visitors stay within their skill

A visitor SHALL NOT ski a slope whose current colour (`slope-grooming`: one colour harder while it has moguls) is above their skill level, and SHALL NOT join the queue of a lift whose end station has no way down they can ski or ride. A gondola that carries riders down counts as a way down from each of its upper stations. A lift that leads only to harder slopes and no ride down MUST NOT be chosen as the nearest lift.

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
