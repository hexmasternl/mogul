## MODIFIED Requirements

### Requirement: Rentals serve at a fixed rate and lines form

Each ski rental SHALL serve visitors in order of arrival at its design's service rate per game hour, only between the lifts' early-queueing time (08:00) and closing time (17:30). Visitors waiting to be served MUST stand one behind the other in a line in front of the entrance and move up as visitors are served. A visitor who has waited 30 game minutes without being served MUST leave the line, go without rental gear and walk to a lift. At closing time everyone still in the line MUST go without.

#### Scenario: Busy morning
- **GIVEN** a Slope-side rental serving 45 visitors per game hour
- **WHEN** 30 rental visitors arrive at it at once
- **THEN** a line forms at its entrance, the first visitors are served within minutes, and the line shortens by about 45 per game hour

#### Scenario: Waited too long
- **GIVEN** a visitor at the back of a line that will take 40 game minutes to clear
- **WHEN** they have waited 30 game minutes
- **THEN** they leave the line without gear, are counted as a refusal for reason "full" and walk to a lift

#### Scenario: Early rental
- **WHEN** a rental visitor reaches a ski rental at 08:05
- **THEN** they are served before the lifts open at 08:30
