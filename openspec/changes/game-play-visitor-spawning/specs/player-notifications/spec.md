# Spec Delta

## ADDED Requirements

### Requirement: Show me moves the camera to the problem

A notification MAY carry a world location. When it does, the open drawer SHALL show a **Show me** button of at least 44 × 44 reference pixels next to Close. Tapping or clicking it MUST move the camera smoothly so the location is the focus point at the centre of the screen, keep the current heading, and mark the notification read. Notifications without a location MUST NOT show the button.

#### Scenario: Show me on a stuck notification
- **GIVEN** an open Urgent notification about visitors stuck at a slope end zone
- **WHEN** the player taps Show me
- **THEN** the camera moves until the end zone is at the centre of the screen, and the notification is marked read

#### Scenario: No location
- **WHEN** the player opens a notification that has no world location
- **THEN** the drawer shows Close and no Show me button
