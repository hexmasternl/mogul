# Spec Delta

## MODIFIED Requirements

### Requirement: Reputation scales arrivals

The number of stay guests and day visitors generated on a day SHALL be multiplied by the reputation factor (0.3 at reputation 0 to 1.5 at reputation 100) and by the game's visitor demand (× 1 on Normal difficulty), on top of the season phase demand and the day of the week.

#### Scenario: Famous against unknown
- **GIVEN** the same resort, date and free capacity
- **WHEN** arrivals are generated once at reputation 90 and once at reputation 10
- **THEN** more visitors arrive at reputation 90

#### Scenario: Easy demand
- **GIVEN** the same resort, date, reputation and free capacity
- **WHEN** arrivals are generated once with visitor demand × 1 and once with × 1.2
- **THEN** about 20 % more visitors are generated with × 1.2
