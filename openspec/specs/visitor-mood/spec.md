# visitor-mood Specification

## Purpose

TBD - created by archiving change game-play-visitor-inspect. Update Purpose after archive.

## Requirements

### Requirement: Every visitor has a mood

Every visitor SHALL have a mood from 0 to 100. A stay guest MUST start at 65 on arrival and a day visitor at 60. Each night a stay guest's mood MUST move halfway back towards 65. The mood MUST be shown as a band: Delighted (80 or more), Happy (60–79), OK (40–59), Unhappy (20–39) or Miserable (below 20). Mood MUST NOT change reputation, arrivals or visitor behaviour.

#### Scenario: New day visitor
- **WHEN** a day visitor arrives at a parking lot
- **THEN** their mood is 60 and their band is Happy

#### Scenario: Overnight recovery
- **WHEN** a stay guest goes to bed with mood 25
- **THEN** their mood the next morning is 45

#### Scenario: Mood does not move reputation
- **WHEN** every visitor in the resort is Miserable at night
- **THEN** the nightly reputation update gives the same result as when they are all Happy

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

### Requirement: Patience sets the accepted wait

Every visitor SHALL have a patience from 0 to 100, and their accepted wait in a lift queue MUST be 5 + 0.15 × patience minutes.

#### Scenario: Patient visitor
- **WHEN** a visitor has patience 100
- **THEN** they accept waits up to 20 minutes without losing mood

### Requirement: Events write thoughts

Every mood-changing event SHALL write a thought for that visitor: the game time, the kind of event, the place it concerns (lift, slope, building or stuck place) and whether it is positive or negative, shown as a short sentence such as "Waited 18 minutes at Dorfbahn." Thoughts MUST name places by their current name. A visitor MUST keep only their five latest thoughts. A thought of the same kind about the same place within 60 game minutes of an earlier one MUST replace that earlier one instead of adding a new entry.

#### Scenario: Queue thought
- **WHEN** a visitor boards the Dorfbahn at 10:42 after an 18-minute wait over their accepted wait
- **THEN** their latest thought is "Waited 18 minutes at Dorfbahn." at 10:42

#### Scenario: Repeated laps
- **WHEN** a visitor finishes three great runs on the Wiese within 40 minutes
- **THEN** they have one "Great run on Wiese." thought, with the time of the last run

#### Scenario: Only five
- **WHEN** a visitor has five thoughts and a new event writes one about another place
- **THEN** the oldest thought is gone and five remain

#### Scenario: Renamed lift
- **WHEN** the player renames the Dorfbahn to Talbahn after a visitor's queue thought
- **THEN** the thought reads "Waited 18 minutes at Talbahn."

### Requirement: Mood and thoughts are deterministic

Mood, patience and thoughts SHALL be computed in the simulation step from seeded values and events only, so the same save with the same player commands MUST give the same moods and thoughts at every game speed.

#### Scenario: Two speeds
- **WHEN** the same save is run for one game day at normal speed and at the fastest speed with the same commands
- **THEN** every visitor ends with the same mood and the same thoughts

### Requirement: Mood and thoughts are saved

A save SHALL keep every visitor's patience, mood, thoughts and spending. Loading a save from before this change MUST give each visitor a patience drawn deterministically from their id, the start mood for their kind, no thoughts and no spending.

#### Scenario: Round trip
- **WHEN** a game is saved with a visitor at mood 42 with three thoughts and loaded again
- **THEN** that visitor has mood 42 and the same three thoughts

#### Scenario: Older save
- **WHEN** a save from before this change is loaded twice
- **THEN** both times each visitor has the same patience, the start mood and no thoughts

### Requirement: Lift hours and mood

The wait that changes mood on boarding SHALL be counted from when the visitor joined the queue or from the lifts' opening time, whichever is later. A lift stopping or standing still because of the lift hours (`lift-opening-hours`) MUST NOT count as the lift stopping through a breakdown or closure.

#### Scenario: Waiting for the lift to open
- **GIVEN** a visitor whose accepted wait is 10 minutes
- **WHEN** they join a closed lift's queue at 08:05 and board at 08:31
- **THEN** their wait counts as 1 minute and their mood rises

#### Scenario: Lift stops after closing
- **GIVEN** a visitor walking back from a lift's top station at 17:50
- **WHEN** that lift stops because its queue and line are empty after closing
- **THEN** no visitor's mood changes and no "lift stopped" thought is written
