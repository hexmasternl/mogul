# Spec Delta

## MODIFIED Requirements

### Requirement: No visitors outside the season

The generator SHALL create no visitors while the season phase demand is 0: before the resort's opening day (see the `resort-opening` capability: the first day the resort is ready, or the first Saturday of December at the latest), and after the season has ended.

#### Scenario: November without a ski loop
- **GIVEN** a new game with an apartment and a tow lift but no slope
- **WHEN** the date is 15 November 2026
- **THEN** no stay guests and no day visitors arrive

#### Scenario: November with an open resort
- **GIVEN** a new game whose resort opened on 3 November with a ski loop and an apartment
- **WHEN** the day's arrivals of 15 November are generated
- **THEN** the early-season demand of 0.3 applies and stay guests can arrive
