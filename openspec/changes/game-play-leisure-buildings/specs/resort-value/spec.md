# Spec Delta

## MODIFIED Requirements

### Requirement: Factor scores

The game SHALL compute a score from 0 to 100 for each of these factors: Terrain, Lift service, Piste quality, Snow conditions, Food & drink, Accommodation, Services, Leisure and Value for money. Each factor's formula MUST be the one documented in `docs/resort-value.md`.

#### Scenario: Scores stay in range
- **WHEN** the factors are computed for any resort state, including an empty resort and a very large one
- **THEN** every available factor score is between 0 and 100 inclusive

#### Scenario: More uphill capacity raises lift service
- **GIVEN** a resort whose lifts carry fewer people per hour than the expected visitor demand
- **WHEN** a lift is added that raises the total uphill capacity
- **THEN** the Lift service score is higher than before

## ADDED Requirements

### Requirement: Leisure factor

The Leisure factor SHALL be the mean of a spa item (ratio curve of Spa & wellness capacity ÷ (stay demand × 10 %)) and an ice rink item (ratio curve of Ice rink capacity ÷ (D × 5 %)), counting only items whose design can be built. Leisure MUST be "not available yet" while no leisure design can be built. Leisure is not an essential.

#### Scenario: No leisure buildings
- **GIVEN** leisure designs can be built and none is built
- **WHEN** the factors are computed
- **THEN** Leisure is available and scores 0

#### Scenario: Building an ice rink
- **GIVEN** a resort with lifts, slopes and no leisure buildings
- **WHEN** the player builds an Ice rink
- **THEN** the Leisure score rises above 0 and the resort value does not fall

### Requirement: Leisure weight by budget

The Leisure factor SHALL have a low weight for every segment, higher for the premium and luxury budgets than for economy and standard, as documented in `docs/resort-value.md`.

#### Scenario: Luxury guests care more
- **GIVEN** two resorts that differ only in that one has a Spa & wellness
- **WHEN** the segment appeals are computed
- **THEN** the gain in appeal from the spa is larger for the luxury segments than for the economy segments
