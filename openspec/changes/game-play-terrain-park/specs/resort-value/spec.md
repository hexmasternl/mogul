## MODIFIED Requirements

### Requirement: Factor scores

The game SHALL compute a score from 0 to 100 for each of these factors: Terrain, Lift service, Piste quality, Snow conditions, Food & drink, Accommodation, Services, Value for money and Terrain park. Each factor's formula MUST be the one documented in `docs/resort-value.md`. The Terrain park factor MUST be the rating of the best open terrain park, or 0 when the resort has no open park.

#### Scenario: Scores stay in range
- **WHEN** the factors are computed for any resort state, including an empty resort and a very large one
- **THEN** every available factor score is between 0 and 100 inclusive

#### Scenario: More uphill capacity raises lift service
- **GIVEN** a resort whose lifts carry fewer people per hour than the expected visitor demand
- **WHEN** a lift is added that raises the total uphill capacity
- **THEN** the Lift service score is higher than before

#### Scenario: Best park counts
- **GIVEN** a resort with two open parks rated 40 and 75
- **WHEN** the factors are computed
- **THEN** the Terrain park score is 75

### Requirement: Visitor segments

The game SHALL value the resort per visitor segment. The segments are the five skill levels (beginner, novice, intermediate, advanced, expert) crossed with the four budgets (economy, standard, premium, luxury), plus a freerider profile and a freestyle profile. Each segment has a share of visitors and its own factor weights. The freestyle profile's share MUST be 6 %, taken from 3 % of the intermediates, 2 % of the advanced visitors and 1 % of the experts.

#### Scenario: Shares sum to one
- **WHEN** the segment table is loaded
- **THEN** the segment shares sum to 1, the freerider profile's share is 5% and the freestyle profile's share is 6%

#### Scenario: Beginners value easy terrain
- **GIVEN** two resorts that differ only in that one has green pistes and the other has only black pistes of the same total length
- **WHEN** the segment appeals are computed
- **THEN** the beginner segments rate the resort with green pistes higher, and the expert segments rate the black-only resort at least as high

## ADDED Requirements

### Requirement: Freestylers value the terrain park

Only the freestyle profile SHALL weigh the Terrain park factor; every other segment MUST give it weight 0. The freestyle profile MUST give Terrain park a weight of 0.25 and scale the default weights of the other factors by 0.75, use standard-budget expectations and count the pistes an advanced visitor can ski. When the Top reasons include Terrain park, the text MUST be "No terrain park for freestylers" when the factor is 0 and "The terrain park is too small or worn" otherwise. Terrain park comes last in the tie order of factors.

#### Scenario: A park raises freestyle appeal only
- **GIVEN** two resorts that differ only in that one has an open park rated 80
- **WHEN** the segment appeals are computed
- **THEN** the freestyle appeal is higher for the resort with the park, and every other segment's appeal is the same for both

#### Scenario: Reason without a park
- **GIVEN** a resort without a terrain park whose Terrain park shortfall is among the three most costly
- **WHEN** the reasons are computed
- **THEN** one reason reads "No terrain park for freestylers"
