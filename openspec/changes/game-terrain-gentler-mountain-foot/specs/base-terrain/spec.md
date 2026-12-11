## ADDED Requirements

### Requirement: Buildable start area

The start area of a new game (x 1448–2648 m, z 150–1350 m) SHALL be mostly buildable: at least 85% of its area SHALL be 30° or flatter, and no connected patch of ground steeper than 35° inside it SHALL cover more than 2,500 m². To get there, the foot of the mountain across the start area reaches at most 80 m further into the valley, with a longer, gentler climb. All other `base-terrain` requirements still hold.

#### Scenario: Buildable share
- **WHEN** steepness is measured over the start area of the committed base map
- **THEN** at least 85% of its area is 30° or flatter

#### Scenario: No large steep rock patch
- **WHEN** the start area is searched for connected ground steeper than 35°
- **THEN** no such patch covers more than 2,500 m²

#### Scenario: Valley still large enough
- **WHEN** the valley floor of the committed base map is measured
- **THEN** it covers at least 1.2 km² at 1,200 m (±15 m), at least 90% of it is 5° or flatter, and the valley road lies on it

### Requirement: Foot reshaping leaves the upper mountain unchanged

The foot reshaping SHALL change heights only inside its band at the foot of the mountain and the band's blend zone. Ground above the band and outside the start area's width plus blend MUST keep the heights the generator gives without the reshaping. With its settings at zero the reshaping MUST change nothing.

#### Scenario: Upper mountain unchanged
- **WHEN** the generator runs twice with the same seed and settings, once with the foot reshaping and once without
- **THEN** heights above the band's top line and outside its width plus blend are the same within 1 cm, and heights inside the band differ

#### Scenario: Reshaping off
- **WHEN** the generator runs with the foot-reshaping settings at zero
- **THEN** it produces the same heights as before the reshaping step was added
