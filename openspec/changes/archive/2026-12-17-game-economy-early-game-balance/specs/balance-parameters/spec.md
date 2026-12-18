## MODIFIED Requirements

### Requirement: First balance targets

The shipped balance file SHALL meet these targets, checked by an automated test from the file and the price rules:

- **Affordable start:** a reference first resort costs at most 60% of the starting balance, with every price rounded as players pay it. The reference resort is:
  - two Button lifts of 400 m and one T-bar of 640 m, each clearing 20 trees
  - four slopes of 600 m, each clearing 100 trees and 5 rocks, with 3,000 m² reshaped and 2,000 m³ of earth moved
- **Pays its way:** the reference starter resort's (see `starter-resort-economy`) running costs for one day cost at most 60% of the income of 100 day visitors buying a 1-day pass at its default price. A day counts the lifts for the lift opening hours (see `lift-opening-hours`), the buildings, the parking lot and the road for 24 game hours, and one mechanic's daily wage.
- **Something to save up for:**
  - a 1,000 m fixed-grip Double costs at least 25% of the starting balance
  - a 1,500 m Detachable Quad costs more than the starting balance

#### Scenario: Reference first resort is affordable
- **WHEN** the reference first resort is priced from the shipped file
- **THEN** its total is at most 60% of the starting balance

#### Scenario: Reference resort covers its running costs
- **WHEN** the daily running cost of the reference starter resort (its lifts for the lift opening hours, its buildings, parking lot and road for 24 game hours, and one mechanic) is compared with 100 default 1-day passes
- **THEN** the running cost is at most 60% of the passes' income

#### Scenario: Lifts count only their opening hours
- **GIVEN** the lift opening hours run from 08:30 to 17:30
- **WHEN** the daily running cost of the reference starter resort's lifts is computed for the target
- **THEN** each lift counts 9 hours of its hourly running cost, not 24

#### Scenario: Bigger lifts stay a goal
- **WHEN** a 1,500 m Detachable Quad is priced from the shipped file
- **THEN** it costs more than the starting balance
