## ADDED Requirements

### Requirement: Snowboard share follows the terrain park

When a visitor who skis or boards is generated, the chance that their sport is snowboard SHALL be 25 % plus 10 % × (Terrain park factor ÷ 100), using the Terrain park factor at the moment the day's arrivals are drawn. With no open park the chance MUST be 25 %. The draw MUST come from the generator's seeded random source.

#### Scenario: No park
- **GIVEN** a resort with no open terrain park
- **WHEN** 10,000 visitors are generated
- **THEN** between 23 % and 27 % of them are snowboarders

#### Scenario: Top park
- **GIVEN** a resort whose Terrain park factor is 100
- **WHEN** 10,000 visitors are generated
- **THEN** between 33 % and 37 % of them are snowboarders
