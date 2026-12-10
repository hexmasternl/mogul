## ADDED Requirements

### Requirement: Notification action button

A notification MAY carry one action with a short label (for example "Claim"). When it does and the action is still available, the open drawer SHALL show a button with that label, at least 44 × 44 reference pixels, next to Close (and next to Show me when both are present). Tapping or clicking it MUST run the action and mark the notification read. Notifications without an action MUST NOT show the button.

#### Scenario: Claim from the drawer
- **GIVEN** an open Info notification "Milestone reached: Open your first lift" with a Claim action
- **WHEN** the player taps Claim
- **THEN** the reward is applied and the notification is marked read

#### Scenario: No action
- **WHEN** the player opens a notification without an action
- **THEN** the drawer shows no action button

### Requirement: Unavailable action is hidden

When a notification’s action is no longer available, the open drawer SHALL NOT show its button.

#### Scenario: Already claimed
- **GIVEN** the player claimed "Open your first lift" in the Goals panel
- **WHEN** the player opens its notification
- **THEN** the drawer shows Close and no Claim button
