## MODIFIED Requirements

### Requirement: Holders come as day visitors

From the day after the sale, each open season day a number of holders SHALL come as day visitors: the holders × the day's visit rate (a balance parameter, higher on Saturday and Sunday than on weekdays), rounded half up. They MUST arrive and leave like other day visitors, come by car like them and take a parking lot when their car enters, in arrival order with the paying day visitors (game-play-main-road-cars: a car chooses its lot on entering, so holders no longer get the spaces first), and come only when day visitors can come.

#### Scenario: A Saturday
- **GIVEN** 30 holders and a Saturday visit rate of 0.35
- **WHEN** the day's day visitors arrive on an open Saturday
- **THEN** 11 holders arrive at parking lots between 08:00 and 10:00

#### Scenario: Parking full
- **GIVEN** one parking lot for 20 visitors, 11 holders coming and 30 paying day visitors wanted
- **WHEN** the day's day visitors arrive
- **THEN** 20 visitors arrive in all, holders and paying day visitors in the order their cars come, and the others are turned away
