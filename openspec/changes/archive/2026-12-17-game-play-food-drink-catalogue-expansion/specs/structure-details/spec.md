# Spec Delta

## MODIFIED Requirements

### Requirement: Food and drink facts

A restaurant's, bar's or dancing's panel SHALL show, besides the common facts, its number of seats, its opening hours, its status (`venue-opening-hours`) and the number of guests it had today. Revenue today and this season MUST show the venue's paid visits. A slopeside venue's panel MUST also show its party hours, and while it is not connected, the reason "Party closed: no slope to the valley". The values MUST update while the panel is open.

#### Scenario: Village pub
- **WHEN** the player opens a Village Pub
- **THEN** the panel shows its name, type, build date, running cost, revenue today and this season, seats, opening hours 16:30–21:00, its status and guests today

#### Scenario: Unconnected slopeside venue
- **GIVEN** a Snow Lounge whose party slope was deleted
- **WHEN** the player opens it at 17:00
- **THEN** the panel shows the status "Party closed: no slope to the valley"
