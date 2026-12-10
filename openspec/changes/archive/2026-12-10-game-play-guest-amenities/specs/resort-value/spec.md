## ADDED Requirements

### Requirement: Toilets in the Services checklist

For every skill segment, the Services checklist SHALL include a toilets item: 100 × the share of lift base stations and slope end zones that are covered by toilets (a Toilet block or a food and drink venue within 300 m straight-line). While the resort has no lift and no slope, the toilets item MUST be left out of the checklist.

#### Scenario: Half covered
- **GIVEN** a resort with 2 lift base stations and 2 slope end zones, of which 2 have a Toilet block within 300 m
- **WHEN** Services is computed
- **THEN** the toilets item scores 50

#### Scenario: Adding a toilet helps
- **GIVEN** a resort with lifts and slopes and no toilets or venues
- **WHEN** the player builds a Toilet block beside a lift base station
- **THEN** Services rises for every skill segment

### Requirement: Lockers in the Services checklist

For every skill segment, the Services checklist SHALL include a lockers item: the ratio curve of (lockers in built Locker rooms ÷ (the day-visitor peak × 30 %)). While the day-visitor peak is 0, the lockers item MUST be left out of the checklist.

#### Scenario: Enough lockers
- **GIVEN** a day-visitor peak of 200 and one Locker room with 80 lockers
- **WHEN** Services is computed
- **THEN** the lockers item is the ratio curve of 80 ÷ 60 and scores 100

### Requirement: Toilet and locker reason texts

When Services is among a segment's top reasons and the toilets item is that segment's lowest Services item, the reason text SHALL read "No toilets near the slopes". When the lockers item is the lowest, it SHALL read "Not enough lockers".

#### Scenario: No toilets
- **GIVEN** a resort where Services is a top reason for intermediates and the toilets item is their lowest Services item
- **WHEN** the reasons are listed
- **THEN** the Services reason reads "No toilets near the slopes"
