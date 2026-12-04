# Spec Delta

## MODIFIED Requirements

### Requirement: No visitors outside the season

The generator SHALL create no visitors while the season phase demand is 0, which is only between seasons (1 May to 31 October). There is no preparation phase or opening day: the season's demand starts on 1 November.

#### Scenario: Between seasons
- **WHEN** the date is 15 May 2027
- **THEN** no stay guests and no day visitors arrive

#### Scenario: November with accommodation
- **GIVEN** a new game with a tow lift, a slope from its top back to its base, and an apartment with free beds
- **WHEN** the day's arrivals of 15 November 2026 are generated
- **THEN** the early-season demand of 0.3 applies and stay guests can arrive

## ADDED Requirements

### Requirement: Early season starts on 1 November

The season phase demand SHALL be 0.3 from 1 November to 19 December in every season. The phases from 20 December onwards MUST be unchanged.

#### Scenario: First day of the game
- **WHEN** the season phase demand of 1 November 2026 is read
- **THEN** it is 0.3

#### Scenario: Later season
- **WHEN** the season phase demand of 10 November 2027 is read
- **THEN** it is 0.3

### Requirement: A new resort draws extra visitors

During the first season of the game (1 November 2026 to 30 April 2027), the number of stay-guest candidates and day visitors generated on a day SHALL be multiplied by a new-resort factor, on top of the season phase demand, the reputation factor and the day of the week. The factor MUST be 3.0 on 1 November 2026, fall linearly to 1.0 on 30 April 2027, and be 1.0 from the second season on.

#### Scenario: Start of the game
- **WHEN** the new-resort factor of 1 November 2026 is read
- **THEN** it is 3.0

#### Scenario: Fading out
- **WHEN** the new-resort factors of 1 November 2026, 31 January 2027 and 30 April 2027 are read
- **THEN** they fall from 3.0 to about 2.0 to 1.0

#### Scenario: Second season
- **WHEN** the new-resort factor of 1 November 2027 is read
- **THEN** it is 1.0

#### Scenario: More guests in the first season
- **GIVEN** the same resort, reputation and free beds
- **WHEN** arrivals are generated over 30 days from 1 November 2026, and once more over 30 days from 1 November 2027
- **THEN** more stay-guest groups arrive in the 2026 run

### Requirement: The new-resort boost leaves the price check alone

The new-resort factor SHALL NOT change the price check: guests MUST compare the nightly price using the resort's real reputation factor.

#### Scenario: Price check unchanged
- **GIVEN** an apartment priced at four times its nightly value in November 2026
- **WHEN** arrivals are generated
- **THEN** the guests refuse the price as often per candidate as without the boost
