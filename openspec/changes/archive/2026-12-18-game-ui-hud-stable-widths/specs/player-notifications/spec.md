## ADDED Requirements

### Requirement: Unread count keeps the pill's width

In the count state, the notification pill's text SHALL reserve the width of the wider of "No new notifications" and "00 Unread notifications", measured with the widest digit of its font, so the pill's width MUST NOT change while the unread count changes. Switching between the count and takeover states may change its width; a takeover title MUST NOT widen the top bar and is cut off with an ellipsis instead.

#### Scenario: Count changes
- **WHEN** the pill goes from "No new notifications" to "1 Unread notification" to "12 Unread notifications" without a takeover in between
- **THEN** the pill's width stays the same

#### Scenario: Long takeover title
- **WHEN** a notification whose title is wider than the top bar's centre slot takes over the pill
- **THEN** the title ends in an ellipsis and no other HUD pill moves
