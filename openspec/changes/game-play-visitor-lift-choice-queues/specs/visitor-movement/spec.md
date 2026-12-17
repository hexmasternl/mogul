## MODIFIED Requirements

### Requirement: Visitors prefer shorter waits

When a visitor can reach several lifts they may use, they SHALL choose the one with the lowest sum of walking or skiing time to its queue and its current wait. A lift whose wait is 20 min or more or Stopped MUST only be chosen when every other reachable lift also has a wait of 20 min or more or is Stopped. Every lift choice MUST follow this rule.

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

## ADDED Requirements

### Requirement: Lift choice after a stop

A visitor who comes out of a lift pass office or ticket window, a ski rental, a locker room, a toilet, a lesson or a mountain stop and goes on to the lifts SHALL choose their lift by **Visitors prefer shorter waits**, counting every lift they may use whose base-station entrance lies within the walk radius (300 m). They MUST NOT join the lift nearest to where they come out without this choice.

#### Scenario: After buying a pass at a lift's ticket window
- **GIVEN** two allowed lifts whose base stations are 20 m apart, lift A with a wait of 15 min and lift B with a wait of 1 min
- **WHEN** a visitor buys a pass at lift A's ticket window and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: After a rental beside a busy lift
- **GIVEN** a ski rental next to lift A's base station, lift A with a wait of 12 min, and allowed lift B 60 m away with a wait of 2 min
- **WHEN** a rental visitor leaves the rental and goes for a lift
- **THEN** the visitor queues for lift B

#### Scenario: Neighbour with equal wait
- **GIVEN** two allowed lifts whose base stations are 20 m apart with the same wait, and a visitor coming out of a building next to lift A
- **WHEN** the visitor goes for a lift
- **THEN** the visitor queues for lift A

#### Scenario: Lift beyond the walk radius
- **GIVEN** a visitor coming out of the ticket window of lift A with a wait of 15 min, and allowed lift C 400 m away with a wait of 0 min
- **WHEN** the visitor goes for a lift
- **THEN** lift C is not a candidate and the visitor queues for lift A

### Requirement: Neighbouring lift bases

A visitor who finds themselves at a lift's base station without having chosen that lift SHALL compare it, with no walk, against every other lift they may use whose base-station entrance lies within the walk radius (300 m), using the walk time plus wait and the 20-minute rule of **Visitors prefer shorter waits**, and go to the best one. A visitor who chose a lift MUST join its queue on arrival without choosing again.

#### Scenario: Put down at a busy base
- **GIVEN** a visitor put down at lift A's base station after another lift was removed, lift A with a wait of 20 min and allowed lift B 40 m away with a wait of 3 min
- **WHEN** the visitor goes on
- **THEN** the visitor walks to lift B and queues there

#### Scenario: No back and forth
- **GIVEN** a visitor who chose lift B and is walking to it
- **WHEN** they reach lift B's base station and lift A's wait has meanwhile dropped below lift B's
- **THEN** the visitor joins lift B's queue

### Requirement: Twin lifts share the load

Lifts whose base stations stand close together and that lead to the same place SHALL share the visitors so that neither builds a long queue while the other stands empty. The same game state and commands MUST give the same lift choices at every game speed.

#### Scenario: Busy morning with twin tow lifts
- **GIVEN** two identical tow lifts whose base stations are 20 m apart and share a top, and one lift pass office beside lift A
- **WHEN** a busy morning is simulated until 12:00
- **THEN** the two lifts' peak waits today differ by no more than 3 min

#### Scenario: Two speeds
- **WHEN** the same busy morning is run once at normal speed and once at the fastest speed
- **THEN** every visitor queues for the same lifts in both runs
