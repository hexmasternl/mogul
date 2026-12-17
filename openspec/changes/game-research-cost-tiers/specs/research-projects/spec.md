# Spec Delta

## ADDED Requirements

### Requirement: Saves with points beyond a lowered cost

When a save is loaded, every project that is not planned, has all its prerequisites invented, and holds at least the points it needs SHALL be invented at load, in catalogue order. Its points beyond the need MUST be added to the unassigned points. Loading MUST NOT raise an invention or "New research available" notification. A project below its need keeps its points.

#### Scenario: Hotels past the new cost
- **GIVEN** a save in which `research.hospitality.hotels` is switched on with 60 points and now needs 50
- **WHEN** it is loaded
- **THEN** Hotels is invented and not switched on, the Regular hotels can be built, the unassigned points have grown by 10, and no notification is raised

#### Scenario: Switched-off project past its cost
- **GIVEN** a save in which `research.lifts.extra-carriers` is switched off with 40 points and now needs 25
- **WHEN** it is loaded
- **THEN** Extra carriers is invented and the unassigned points have grown by 15

#### Scenario: Project below its cost
- **GIVEN** a save in which `research.hospitality.luxury-hotels` is switched on with 80 points and needs 100
- **WHEN** it is loaded
- **THEN** it is still switched on with 80 points
