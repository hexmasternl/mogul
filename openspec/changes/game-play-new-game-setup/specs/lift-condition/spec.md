# Spec Delta

## MODIFIED Requirements

### Requirement: Random breakdowns

A running lift that is not Critical SHALL roll for a breakdown every game minute. The chance per running hour MUST be 0.5% when Good, 3% when Worn and 10% when Poor, multiplied by the game's breakdown rate (× 1 on Normal difficulty). The rolls MUST come from a seeded random stream that is saved, so the same save and the same inputs give the same breakdowns.

#### Scenario: Not certain
- **WHEN** a Worn lift runs for one game hour
- **THEN** it breaks down with a chance of about 3%, and otherwise keeps running

#### Scenario: Deterministic
- **WHEN** the same save is loaded twice and run for the same game time with the same commands
- **THEN** the same lifts break down at the same game minutes

#### Scenario: Hard breakdown rate
- **WHEN** a Poor lift runs for one game hour in a game with breakdown rate × 1.5
- **THEN** it breaks down with a chance of about 15%
