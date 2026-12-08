# Spec Delta

## MODIFIED Requirements

### Requirement: Hourly running cost per built asset

Every built lift and every built hotel, apartment and leisure building SHALL cost its running cost from the price list for every game hour it runs. A lift runs while its cable is running; a building runs for as long as it stands. Trees, rocks and terrain edits have no running cost.

#### Scenario: Running lift
- **WHEN** a T-bar runs for one full game hour
- **THEN** the T-bar's running cost for one hour is taken from the balance

#### Scenario: Stopped lift
- **WHEN** a lift is stopped for a whole game hour
- **THEN** it costs nothing for that hour

#### Scenario: Building
- **WHEN** a Small Luxurious apartment stands for one game hour
- **THEN** its running cost for one hour is taken from the balance

#### Scenario: Leisure building
- **WHEN** an Ice rink stands for one game hour
- **THEN** its running cost for one hour is taken from the balance
