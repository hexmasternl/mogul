# visitor-feed Specification

## Purpose

TBD - created by archiving change game-play-visitor-inspect. Update Purpose after archive.

## Requirements

### Requirement: What visitors say entry

The Resort menu SHALL have an entry **What visitors say** that opens the What visitors say panel. The panel MUST be anchored to the left screen edge between the top HUD row and the bottom bar, MUST close with its Close button, a tap outside it or Escape, and every control in it MUST be at least 44×44 px and work with a single tap or click.

#### Scenario: Open the feed
- **WHEN** the player opens the Resort menu and chooses What visitors say
- **THEN** the What visitors say panel opens

### Requirement: Thoughts grouped by kind and place

The panel SHALL group the thoughts written in the last 24 game hours by visitors who are in the resort, by kind of thought and the place it concerns. Each group MUST show a summary sentence, the number of distinct visitors and, for waits, the average wait. Negative and positive groups MUST be listed separately, each with at most 8 groups, the most visitors first. Thoughts older than 24 game hours, or of visitors who left the resort, MUST NOT be counted. The panel MUST update while open.

#### Scenario: Busy lift
- **GIVEN** 34 visitors waited longer than they accept at the Dorfbahn in the last 24 hours, on average 17 minutes
- **WHEN** the player opens What visitors say
- **THEN** the negative list shows "Waited too long at Dorfbahn" with 34 visitors and "avg 17 min"

#### Scenario: Old thoughts drop out
- **WHEN** a group of thoughts was last written 25 game hours ago
- **THEN** it is no longer listed

#### Scenario: Nothing yet
- **WHEN** no visitor has had a thought in the last 24 hours
- **THEN** the panel says that visitors have nothing to say yet

### Requirement: Show me from the feed

Every group in the panel SHALL have a Show me button that moves the camera to the place it concerns: a lift's base station, a slope's start, a building, or a stuck place.

#### Scenario: Show the lift
- **WHEN** the player taps Show me on "Waited too long at Dorfbahn"
- **THEN** the camera moves to the Dorfbahn's base station
