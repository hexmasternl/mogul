# Spec Delta

## ADDED Requirements

### Requirement: Long queues lower lift service

The Lift service factor SHALL be multiplied by a queue multiplier from the previous complete day's average wait: 1.0 up to 5 min, 0.9 at 10 min, 0.7 at 20 min and 0.5 at 30 min or more, linear between those points. Before the first complete day of play the multiplier MUST be 1.0.

#### Scenario: Busy yesterday
- **GIVEN** a resort whose Lift service would score 80 and whose average wait yesterday was 20 min
- **WHEN** the factors are computed
- **THEN** Lift service scores 56

#### Scenario: Short waits
- **GIVEN** an average wait yesterday of 4 min
- **WHEN** the factors are computed
- **THEN** the queue multiplier does not change Lift service

### Requirement: Long-queue reason

When Lift service is one of the top reasons and its queue multiplier costs it more than capacity and comfort do, the reason SHALL read "Lift queues are too long (average wait N min)", with N the previous day's average wait in whole minutes.

#### Scenario: Queues hold the resort back
- **GIVEN** a resort with ample uphill capacity on paper, an average wait yesterday of 25 min, and Lift service among the top reasons
- **WHEN** the reasons are computed
- **THEN** the Lift service reason reads "Lift queues are too long (average wait 25 min)"
