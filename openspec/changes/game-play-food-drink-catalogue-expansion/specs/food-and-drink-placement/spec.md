# Spec Delta

## ADDED Requirements

### Requirement: Venues stay off slopes

When a venue of any placement class is placed, its full footprint SHALL NOT overlap the path of a built slope (centre line ± half its width). An overlapping placement MUST be invalid with the reason "on a slope". Venues placed before this rule existed MUST be left where they are.

#### Scenario: Pub on a slope
- **WHEN** a Village Pub is checked where its footprint overlaps the path of a slope in the valley
- **THEN** the placement is invalid with the reason "on a slope"

#### Scenario: Old venue on a slope
- **GIVEN** a save with an Alpine hut whose terrace overlaps a slope
- **WHEN** the save is loaded
- **THEN** the Alpine hut stays where it is

### Requirement: Slopeside designs next to a slope that runs to the valley

A slopeside design SHALL pass the mountain slope check and stand on support poles like a mountain design. It MUST also have at least one **party slope**: a built slope whose path edge lies within 30 m of the design's full footprint and that runs to the valley. A slope runs to the valley when it, or a slope reached from its end zone through slopes that share zones (start zone of the next slope is the end zone of the previous one), without a lift ride, ends in an end zone whose centre lies in the valley region. Without a party slope, the placement MUST be invalid with the reason "no slope to the valley nearby". A refused placement gives one reason, in this order: "outside the map", "on a slope", "too steep", "too uneven", "no slope to the valley nearby".

#### Scenario: Next to a valley run
- **GIVEN** a slope from a lift's top station that ends in an end zone in the valley
- **WHEN** a Mountain Party Alm is checked on even 20° ground 10 m beside that slope
- **THEN** the placement is valid and the slope is its party slope

#### Scenario: Chain of slopes
- **GIVEN** slope A whose end zone is the start zone of slope B, and B ends in the valley
- **WHEN** a Snow Lounge is checked 15 m beside slope A
- **THEN** the placement is valid

#### Scenario: Slope ends at a lift on the mountain
- **GIVEN** a slope that ends at a lift's base station on the mountain, and no slope continues from its end zone
- **WHEN** a Snow Lounge is checked beside it
- **THEN** the placement is invalid with the reason "no slope to the valley nearby"

#### Scenario: Away from slopes
- **WHEN** a Mountain Party Alm is checked 80 m from the nearest slope
- **THEN** the placement is invalid with the reason "no slope to the valley nearby"

## MODIFIED Requirements

### Requirement: Placement result is deterministic

The placement check and the resulting floor height, plinth and pole layout SHALL depend only on the terrain heights, the map regions, the built slopes, the design, the position and the rotation, and MUST give the same result every time for the same inputs.

#### Scenario: Repeat check
- **WHEN** the same design is checked twice at the same position and rotation on the same terrain with the same slopes
- **THEN** both checks give the same validity, reason, floor height and pole layout
