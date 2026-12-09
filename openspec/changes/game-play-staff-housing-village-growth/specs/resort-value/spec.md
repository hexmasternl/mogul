# Spec Delta

## ADDED Requirements

### Requirement: Village factor

The game SHALL compute a Village factor score from 0 to 100, in addition to the factors listed under "Factor scores". The score MUST be the ratio curve of `docs/resort-value.md` applied to liveliness ÷ max(4, peak demand ÷ 100). Village is available as soon as plots can be zoned, and is not an essential.

#### Scenario: No private buildings
- **GIVEN** no private building has grown in the village
- **WHEN** the factors are computed
- **THEN** Village is available and scores 0

#### Scenario: A café opens
- **GIVEN** a peak demand of 300 visitors and 2 village houses (liveliness 2 against an expected 4, ratio 0.5)
- **WHEN** a café grows in the village (liveliness 4, ratio 1.0)
- **THEN** the Village score rises from 30 to 80

#### Scenario: Peak demand above the minimum
- **GIVEN** a peak demand of 1,000 visitors
- **WHEN** the expected liveliness is computed
- **THEN** it is 10

### Requirement: Village liveliness

The village's liveliness SHALL be the number of village houses plus 2 × the number of cafés and shops (see `village-growth`).

#### Scenario: Mixed village
- **WHEN** the village has 3 houses, 1 café and 1 shop
- **THEN** its liveliness is 7

### Requirement: Village weight by budget

The Village factor SHALL weigh 0.04 for the economy and standard budgets and 0.06 for the premium and luxury budgets, before the weights are renormalised, as documented in `docs/resort-value.md`.

#### Scenario: Luxury guests care more
- **GIVEN** two resorts that differ only in that one has a lively village
- **WHEN** the segment appeals are computed
- **THEN** the gain in appeal from the village is larger for the luxury segments than for the economy segments
