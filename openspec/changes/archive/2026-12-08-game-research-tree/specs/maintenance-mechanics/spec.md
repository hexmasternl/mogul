# Spec Delta

## MODIFIED Requirements

### Requirement: Work at the station

On arriving, the mechanic SHALL step off the snowmobile (10 game seconds) and work at the top station. Service takes 30 game minutes for a Button lift, 45 for a T-bar, 90 for a fixed-grip chairlift and 150 for a detachable chairlift; a repair takes 30 more. The work time MUST be multiplied by the research mechanic work time multiplier (1.0 until a research effect changes it), read when the work starts; work already under way keeps its time. They MUST then step back on (10 game seconds).

#### Scenario: T-bar repair
- **WHEN** a mechanic arrives at a broken-down T-bar's top station with no work time research invented
- **THEN** they step off, work for 75 game minutes, the lift is restored, and they step back on

#### Scenario: T-bar repair after staff training
- **GIVEN** `research.operations.staff-training` is invented
- **WHEN** a mechanic arrives at a broken-down T-bar's top station
- **THEN** they work for 60 game minutes before the lift is restored
