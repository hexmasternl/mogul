## ADDED Requirements

### Requirement: Major incident penalty

When a lift has a major incident (`lift-inspections`), the reputation SHALL drop at once by 3 points, not below 0. The nightly update then continues from the lowered value, and the 7-night history records the value of each night as before.

#### Scenario: Incident during the day
- **GIVEN** a reputation of 47.3
- **WHEN** a major incident is raised at 14:00
- **THEN** the reputation is 44.3 at once, and that night's update moves it from 44.3 towards its target

#### Scenario: Low reputation
- **GIVEN** a reputation of 2
- **WHEN** a major incident is raised
- **THEN** the reputation is 0
