## ADDED Requirements

### Requirement: Ski school facts

A ski school's panel SHALL show, besides the common facts: the number of instructors out of 10 with Hire instructor and Dismiss, the wage per instructor per day, the three lesson prices each with −, a number field and + (steps of Tl 5, limited to 0–999) and a note that they apply to every ski school, today's sessions with the busy instructors in each, today's pupils, today's refusals for "price" and "full", and the school's ski school income today and this season. Hire instructor MUST be disabled at 10 and Dismiss at 3; Dismiss MUST ask for confirmation. Every control MUST be usable by tap or click alone, at least 44 × 44 reference pixels, without hover or right-click.

#### Scenario: Hiring raises capacity and cost
- **WHEN** the player taps Hire instructor on a school with 3 instructors
- **THEN** the panel shows 4 instructors and the shown running cost rises by the wage per hour

#### Scenario: Price by touch
- **WHEN** the player taps + next to the Adult group price of Tl 55
- **THEN** the Adult group price is Tl 60 for every ski school

#### Scenario: Dismiss at minimum
- **WHEN** a school's panel shows 3 instructors
- **THEN** Dismiss is disabled
