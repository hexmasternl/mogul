## ADDED Requirements

### Requirement: Research node unlocks the type

Every gondola type SHALL carry the id of the research node that unlocks it, `research.lifts.gondola`. A gondola type MUST count as locked until that node is invented, and as unlocked from then on.

#### Scenario: Same node for both types
- **WHEN** the research ids of Gondola 8 and Gondola 10 are read
- **THEN** both carry `research.lifts.gondola`

#### Scenario: Locked in a new game
- **WHEN** a new game is started and the gondola types are checked for being unlocked
- **THEN** both are locked

#### Scenario: Unlocked by the gondola node
- **GIVEN** a game where `research.lifts.gondola` is invented
- **WHEN** the gondola types are checked for being unlocked
- **THEN** both are unlocked

## REMOVED Requirements

### Requirement: Research id
**Reason**: The research system now gates gondolas: the gondola node is a real node that unlocks both types, so "every type counts as unlocked while no research system exists" no longer holds.
**Migration**: Replaced by "Research node unlocks the type". The research id stays `research.lifts.gondola`.
