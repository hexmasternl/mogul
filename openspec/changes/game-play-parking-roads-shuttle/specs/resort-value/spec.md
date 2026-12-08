## ADDED Requirements

### Requirement: Lift access counts for Services

The Services factor's checklist SHALL include a Lift access item: the share of the resort's beds and parking spaces, together, whose building or lot lies within 300 m (straight line) of a lift base station, or within 150 m of a bus stop on a shuttle line that also stops within 150 m of a lift base station, times 100. A resort with no beds and no parking spaces MUST leave the item out of the checklist.

#### Scenario: Shuttle raises lift access
- **GIVEN** a resort with 100 beds next to a lift and 100 beds 1 km from every lift, and no shuttle line
- **WHEN** a shuttle line is created with stops within 150 m of the far beds and of a lift base, and the resort value is recalculated
- **THEN** Lift access rises from 50 to 100 and the Services score rises

#### Scenario: Nothing to reach
- **GIVEN** a resort with no beds and no parking lots
- **WHEN** the factors are computed
- **THEN** Lift access is not part of the Services checklist
