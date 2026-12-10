# Spec Delta

## MODIFIED Requirements

### Requirement: Hiring a mechanic

The player SHALL be able to hire a mechanic at a built maintenance garage. Each hire MUST add one mechanic based at that garage and one snowmobile parked on its forecourt. A garage MUST hold at most 4 mechanics; hiring at a full garage MUST change nothing. When no staff bed is free at the moment of hiring (see `staff-housing`), the hire MUST also take the recruitment fee of Tl 1,000 from the balance, once; with a free bed no fee is taken.

#### Scenario: Hire
- **WHEN** the player hires a mechanic at a garage with no mechanics
- **THEN** the garage has 1 mechanic, idle at the garage, and 1 snowmobile is parked on its forecourt

#### Scenario: Full garage
- **WHEN** the player tries to hire a fifth mechanic at one garage
- **THEN** nothing is added and Hire mechanic is shown disabled

#### Scenario: Hire with a free bed
- **GIVEN** the resort has 8 beds and 5 staff
- **WHEN** the player hires a mechanic
- **THEN** only the first day's wage is taken from the balance

#### Scenario: Hire without a free bed
- **GIVEN** the resort has 8 beds and 8 staff
- **WHEN** the player hires a mechanic
- **THEN** the first day's wage and the Tl 1,000 recruitment fee are taken from the balance

### Requirement: Mechanic wage

Each mechanic SHALL cost Tl 230 per game day multiplied by the housing wage factor of `staff-housing`, rounded to whole Taler, for the whole day's payment of all mechanics together. The first day's wage MUST be taken from the balance when the mechanic is hired, and then again at the start of every following game day for each employed mechanic, using the wage factor at that moment. The balance MAY go below zero.

#### Scenario: Two mechanics, one new day
- **GIVEN** every staff member has a bed
- **WHEN** a new game day starts with 2 mechanics employed
- **THEN** Tl 460 is taken from the balance

#### Scenario: Two mechanics, half the staff unhoused
- **GIVEN** the resort has 10 staff and 5 beds, so the wage factor is 1.15
- **WHEN** a new game day starts with 2 mechanics employed
- **THEN** Tl 529 is taken from the balance
