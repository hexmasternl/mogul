# Spec Delta

## ADDED Requirements

### Requirement: Rental in the Services checklist

For beginner and novice segments, the Services checklist SHALL include a rental item: 100 when a ski rental stands within 300 m straight-line of a ski school or ski garden, or when any ski rental is built and the resort has neither; 50 when ski rentals are built but none is that near; 0 when no ski rental is built. The rental item MUST NOT be part of the checklist for intermediate, advanced and expert segments.

#### Scenario: Rental beside the ski school
- **GIVEN** a ski school with instructors, a medical centre, and a Ski rental 120 m from the ski school
- **WHEN** Services is computed
- **THEN** beginners and novices score the rental item 100, and their Services equals that of intermediates

#### Scenario: No rental
- **GIVEN** a ski school with instructors and a medical centre, and no ski rental
- **WHEN** Services is computed
- **THEN** beginners and novices score Services lower than intermediates, and intermediates score it as before this change

#### Scenario: Rental far away
- **GIVEN** a ski garden, and a Slope-side rental 900 m from it
- **WHEN** Services is computed
- **THEN** beginners and novices score the rental item 50

### Requirement: Rental reason text

When Services is among a beginner or novice segment's top reasons and the rental item is that segment's lowest Services item, the reason text SHALL name the rental: "No ski rental for beginners" when none is built, or "The ski rental is far from the ski school" when one is built but none is near.

#### Scenario: No rental reason
- **GIVEN** a resort with a ski school with instructors, a medical centre and no ski rental, where Services is a top reason for beginners
- **WHEN** the reasons are shown
- **THEN** the Services reason reads "No ski rental for beginners"
