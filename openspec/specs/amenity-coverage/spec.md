# amenity-coverage Specification

## Purpose

TBD - created by archiving change game-play-guest-amenities. Update Purpose after archive.

## Requirements

### Requirement: Coverage rule

A point SHALL be covered by an amenity kind when it lies within 300 m straight-line of a built amenity of that kind. For toilets, every built food and drink venue MUST count as well. The points that matter are every lift base station and every slope end zone.

#### Scenario: Covered base station
- **GIVEN** a Toilet block 250 m from a lift base station
- **WHEN** toilet coverage is computed
- **THEN** that base station is covered

#### Scenario: Venue covers
- **GIVEN** no Toilet block and a restaurant 100 m from a slope end zone
- **WHEN** toilet coverage is computed
- **THEN** that slope end zone is covered

### Requirement: Coverage while placing

While an amenity preview is shown, the map SHALL show a 300 m ring around every built amenity of the previewed kind and around the preview itself, and mark every lift base station and slope end zone that is not covered by that kind, counting the preview. The display MUST disappear when placement ends.

#### Scenario: Preview closes a gap
- **GIVEN** an uncovered lift base station
- **WHEN** the player moves a Toilet block preview to within 300 m of it
- **THEN** the base station's uncovered marker disappears

### Requirement: Show coverage from the details panel

Every amenity's details panel SHALL have a Show coverage toggle button of at least 44×44 reference pixels that shows the same rings and markers for that amenity's kind while it is on. Closing the panel MUST turn it off. Coverage MUST never depend on hovering.

#### Scenario: Toggle by tap
- **WHEN** the player taps Show coverage in a Locker room's panel
- **THEN** rings around every Locker room and markers on uncovered points appear, and tapping it again hides them

### Requirement: Amenities overlay

When the game has an overlay control, it SHALL offer an Amenities overlay that shows the rings of all three kinds at once, each kind in its own colour with an icon, and a legend naming the kinds and the uncovered marker.

#### Scenario: Overlay on
- **WHEN** the player turns on the Amenities overlay
- **THEN** rings of pass offices, locker rooms and toilets appear in three colours and the legend explains them
