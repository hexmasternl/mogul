## ADDED Requirements

### Requirement: Research node unlocks the type

Every cable car type SHALL carry the id of the Cable car research node that unlocks it, `research.lifts.cable-car`. A cable car type MUST count as locked until that node is invented, and as unlocked from then on.

#### Scenario: Same node for all sizes
- **WHEN** the research ids of the three cable car types are read
- **THEN** all three carry the same Cable car node id

#### Scenario: Locked in a new game
- **WHEN** a new game is started and the cable car types are checked for being unlocked
- **THEN** all three are locked

#### Scenario: Unlocked by the cable car node
- **GIVEN** a game where `research.lifts.cable-car` is invented
- **WHEN** the cable car types are checked for being unlocked
- **THEN** all three are unlocked

## REMOVED Requirements

### Requirement: Research id
**Reason**: The research system now gates cable cars: the cable car node is a real node that unlocks all three types, so "every type counts as unlocked while no research system exists" no longer holds.
**Migration**: Replaced by "Research node unlocks the type". The research id stays `research.lifts.cable-car`.
