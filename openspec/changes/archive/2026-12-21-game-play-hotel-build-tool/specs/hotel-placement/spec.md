## ADDED Requirements

### Requirement: No overlap with other buildings

A hotel placement SHALL be invalid with the reason "space taken" when any module of its footprint, for its current shape and sections per wing, overlaps the footprint of a standing building: an apartment, chalet, guesthouse, hostel, another hotel, a food and drink venue, a retail or service building, a ski school, a ski garden or a parking lot. In turn, every other building's placement check MUST treat a standing hotel's full footprint, both wings, as taken. "Outside the map" and "outside the valley" take priority over "space taken", and "space taken" takes priority over "too steep" and "too uneven".

#### Scenario: Wing over a chalet
- **WHEN** a hotel is checked where the end cap of its right wing overlaps a built chalet
- **THEN** the placement is invalid with the reason "space taken"

#### Scenario: Apartment beside an Angled hotel
- **WHEN** an apartment is checked where it overlaps only the left wing of a built Angled hotel
- **THEN** the apartment placement is invalid with the reason "space taken"

#### Scenario: Next to each other
- **WHEN** a hotel is checked right next to a built apartment, with no part of their footprints overlapping
- **THEN** the hotel placement is not refused for space
