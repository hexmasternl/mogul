## MODIFIED Requirements

### Requirement: Building price includes clearing

A hotel's or apartment's build price SHALL be its build cost plus the price per tree for every tree removed under it, rounded by the price rounding rule. An apartment's build cost is the design's build cost. A hotel's build cost MUST be the design's build cost times its rooms divided by the rooms of that design's smallest layout (no sections), so a hotel with no sections costs exactly the design's build cost. A hotel's running cost per game hour MUST scale by the same factor.

#### Scenario: Apartment in the forest
- **WHEN** a Medium Regular apartment is placed where 6 trees stand under its footprint
- **THEN** its price is the design's build cost plus 6 times the price per tree, rounded by the price rounding rule

#### Scenario: Smallest hotel
- **WHEN** a Small Regular hotel with no sections is placed on open ground with no trees
- **THEN** its price is the Small Regular design's build cost, rounded by the price rounding rule

#### Scenario: Wider hotel
- **WHEN** a Small Regular hotel with 2 sections on the left and 1 on the right (54 rooms) is placed where 4 trees stand under its footprint
- **THEN** before rounding its price is 3 times the Small Regular design's build cost plus 4 times the price per tree, and its running cost is 3 times the design's running cost
