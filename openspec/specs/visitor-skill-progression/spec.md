# visitor-skill-progression Specification

## Purpose

TBD - created by archiving change game-play-ski-school-lessons. Update Purpose after archive.

## Requirements

### Requirement: Skill points behind the level

Every visitor SHALL have skill points from 0 to 100, and their skill level MUST follow from the points: Beginner 0–19, Novice 20–39, Intermediate 40–64, Advanced 65–84, Expert 85–100. At arrival the level MUST be drawn with the existing shares and the points drawn uniformly within that level's band, deterministically for the same seed.

#### Scenario: Arrival
- **WHEN** a visitor arrives as a Novice
- **THEN** their skill points are between 20 and 39

#### Scenario: Unchanged mix
- **WHEN** 10,000 visitors arrive
- **THEN** the shares of levels are the same as before this change, within normal random spread

### Requirement: Lessons raise skill

When a pupil finishes a lesson session they SHALL gain 4 skill points for a group lesson or 7 for a Private lesson, up to 100. Skiing without a lesson MUST NOT change skill points.

#### Scenario: Group lesson
- **WHEN** a pupil with 12 points finishes an Adult group session
- **THEN** they have 16 points

#### Scenario: Private lesson
- **WHEN** a pupil with 12 points finishes a Private session
- **THEN** they have 19 points

### Requirement: Level-ups change piste choice

When a visitor's points cross a level boundary, their level SHALL change at once, and their next route choices MUST use the new level for which pistes they can ski and enjoy.

#### Scenario: Beginner becomes Novice
- **GIVEN** a Beginner with 18 points in a resort with a green and a blue slope from the same lift
- **WHEN** they finish an Adult group session
- **THEN** they have 22 points, are a Novice, and may choose the blue slope on their next run

### Requirement: Skill points are saved

A save SHALL contain every visitor's skill points. A save from before this change MUST load with each visitor's points at the middle of their level's band (10, 30, 52, 75 or 92).

#### Scenario: Older save
- **WHEN** a save from before this change with an Intermediate visitor is loaded
- **THEN** that visitor has 52 skill points and is still Intermediate
