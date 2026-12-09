## ADDED Requirements

### Requirement: Helipad running and flight costs

A built helipad SHALL pay its running cost (provisional Tl 400) every game hour, like other built assets. In addition, each heli drop job SHALL book a fuel cost (provisional Tl 250) when it starts. Both costs may overdraw the balance.

#### Scenario: One hour, two flights
- **GIVEN** a helipad standing a full game hour in which two jobs start
- **WHEN** the hour is booked
- **THEN** the running costs include Tl 400 for the helipad and Tl 500 for fuel
