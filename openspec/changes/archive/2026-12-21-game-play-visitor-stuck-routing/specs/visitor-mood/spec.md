## MODIFIED Requirements

### Requirement: Simulation events change mood

A visitor's mood SHALL change only on these simulation events, by tunable amounts, and stay within 0–100:

- boarding a lift after a wait above their accepted wait (lower, more for longer waits) or of 2 minutes or less (raise);
- finishing a run on a slope whose colour they enjoy (raise), or can ski but do not enjoy (lower);
- skiing a slope above their skill (lower, more than a dull run);
- becoming stuck (lower);
- the lift they queue for or ride stopping through a breakdown or closure (lower);
- leaving a bar, restaurant or dancing (raise);
- arriving at their accommodation (raise when the nightly price is at most its value, otherwise lower).

#### Scenario: Long wait
- **GIVEN** a visitor whose accepted wait is 10 minutes
- **WHEN** they board a lift after waiting 18 minutes
- **THEN** their mood falls

#### Scenario: Good run
- **WHEN** an intermediate visitor finishes a run on a red slope
- **THEN** their mood rises

#### Scenario: Riding without events
- **WHEN** a visitor rides a lift that keeps running
- **THEN** their mood does not change during the ride

#### Scenario: Too difficult
- **WHEN** a beginner starts skiing a red slope named Wiese because it is their only way on
- **THEN** their mood falls by the "too difficult" amount, their latest thought is "Wiese is too difficult for me.", the thought counts towards the Pistes topic of their rating, and finishing the run writes no "a bit hard" thought
