## MODIFIED Requirements

### Requirement: Notification action button

A notification MAY carry one action with a short label, such as **Show in build menu** or **Open Research**. When it does, the open drawer SHALL show a button with that label, at least 44 × 44 reference pixels, next to Close and Show me. Tapping or clicking it MUST run the action, mark the notification read and close the drawer. Notifications without an action MUST NOT show the button.

#### Scenario: Show in build menu
- **GIVEN** an open Info notification "Triple chairlift invented" with a Show in build menu action
- **WHEN** the player taps Show in build menu
- **THEN** the drawer closes, the notification is marked read, and the build row opens

#### Scenario: No action
- **WHEN** the player opens a notification that has no action
- **THEN** the drawer shows no action button

#### Scenario: Keyboard
- **WHEN** the drawer shows an action button and the player focuses it and presses Submit
- **THEN** the action runs as if it had been tapped
