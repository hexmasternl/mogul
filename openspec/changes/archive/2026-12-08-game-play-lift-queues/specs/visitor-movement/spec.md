# Spec Delta

## ADDED Requirements

### Requirement: Visitors prefer shorter waits

When a visitor can reach several lifts they may use, they SHALL choose the one with the lowest sum of walking or skiing time to its queue and its current wait. A lift whose wait is 20 min or more or Stopped MUST only be chosen when every other reachable lift also has a wait of 20 min or more or is Stopped.

#### Scenario: Shorter wait wins over a short walk
- **GIVEN** a slope end zone with lift A 20 m away and a wait of 15 min, and lift B 150 m away and a wait of 2 min, both allowed for the visitor
- **WHEN** a visitor reaches the end zone and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: Equal waits
- **GIVEN** two allowed lifts with the same wait
- **WHEN** a visitor chooses between them
- **THEN** the visitor queues for the nearer lift

#### Scenario: Only one lift
- **GIVEN** a single allowed lift with a wait of 25 min
- **WHEN** a visitor goes for a lift
- **THEN** the visitor queues for it
