# player-notifications Specification

## Purpose

How notifications about events and problems in the resort reach the player during play: a drawer at the top centre of the screen that shows each notification in one line and opens to the full message on a click or tap.

## Requirements

### Requirement: Drawer hidden when there is nothing to show

The notification drawer SHALL be hidden while there are no unread notifications. It MUST NOT take up space or block input on the game world while hidden.

#### Scenario: Quiet start
- **WHEN** a new game starts and no notification has been raised
- **THEN** nothing is shown at the top centre of the screen, and clicks or taps there reach the game world

### Requirement: New notification shows as one line

When a notification is raised, the drawer SHALL appear at the top centre of the screen in its collapsed state: one line with a severity icon and the notification's title, using an `ember` fill with `ink` text. A title too long for the line MUST be cut off with an ellipsis, never wrapped.

#### Scenario: Notification arrives
- **WHEN** the notification "Queue at Dorfbahn: 16 min" is raised
- **THEN** within 0.3 seconds a single line with the Warning icon and the text "Queue at Dorfbahn: 16 min" appears at the top centre

#### Scenario: Long title
- **WHEN** a notification's title is wider than the collapsed line
- **THEN** the line shows the start of the title ending in an ellipsis, on one line

### Requirement: Opening shows the full message

Clicking or tapping the collapsed line SHALL open the drawer to show the complete notification: its severity, title, full message text and the game date and time it was raised, with a Close button. A message taller than the drawer's maximum height MUST scroll inside the drawer.

#### Scenario: Read a notification
- **WHEN** the player clicks or taps the collapsed line
- **THEN** the drawer opens downward and shows the full title, message, severity and time, and a Close button

#### Scenario: Close the drawer
- **WHEN** the player clicks or taps Close in the open drawer
- **THEN** the notification is marked read and the drawer collapses or hides

### Requirement: Severity is visible without colour

Each notification SHALL show its severity (Urgent, Warning or Info) as an icon in the collapsed line and as an icon with a text label in the open drawer.

#### Scenario: Urgent notification
- **WHEN** an Urgent notification is shown collapsed and then opened
- **THEN** the collapsed line shows the Urgent icon and the open drawer shows the Urgent icon with the label "Urgent"

### Requirement: Severity decides how long a notification stays

Urgent and Warning notifications SHALL stay in the drawer until the player opens them or, for Warning, dismisses them. An Info notification that is not opened MUST leave the drawer on its own after 8 seconds of real time.

#### Scenario: Info fades
- **WHEN** an Info notification "Dorfbahn reopened" is shown and the player does not touch it
- **THEN** after 8 seconds it leaves the drawer and is no longer counted as unread

#### Scenario: Urgent stays
- **WHEN** an Urgent notification is shown and the player does not touch it for several minutes
- **THEN** it is still shown in the collapsed line

### Requirement: Dismiss without opening

The collapsed line SHALL offer a Dismiss button for Info and Warning notifications that removes the shown notification without opening it. Urgent notifications MUST NOT offer Dismiss in the collapsed line.

#### Scenario: Dismiss a warning
- **WHEN** the player clicks or taps Dismiss on a collapsed Warning
- **THEN** that notification is removed and the next unread notification is shown, or the drawer hides if there is none

#### Scenario: Urgent cannot be dismissed unread
- **WHEN** an Urgent notification is shown collapsed
- **THEN** no Dismiss button is shown on the line

### Requirement: Notifications queue

When several notifications are unread, the collapsed line SHALL show one of them and the number of other unread notifications. The shown notification MUST be the one with the highest severity, and among equal severity the oldest. When it is read, dismissed or fades, the next one takes its place.

#### Scenario: Three unread
- **WHEN** an Info, then a Warning, then an Urgent notification are raised and none is read
- **THEN** the collapsed line shows the Urgent notification with an indicator of 2 more unread

#### Scenario: Working through the queue
- **WHEN** the player opens and closes the shown Urgent notification
- **THEN** the collapsed line shows the Warning notification with an indicator of 1 more unread

### Requirement: Drawer is touch-safe and stays clear of the HUD

The collapsed line, Dismiss and Close buttons SHALL each be at least 44×44 reference pixels. The drawer MUST NOT overlap the money, weather or visitors pills in its collapsed state, at every supported window shape.

#### Scenario: Touch size
- **WHEN** an automated UI test inspects the collapsed line and its Dismiss button
- **THEN** each has a laid-out size of at least 44×44 reference pixels

#### Scenario: Narrow window
- **WHEN** a notification is shown collapsed in a 1440×1080 window
- **THEN** the collapsed line does not intersect any of the top pills

### Requirement: Show me moves the camera to the problem

A notification MAY carry a world location. When it does, the open drawer SHALL show a **Show me** button of at least 44 × 44 reference pixels next to Close. Tapping or clicking it MUST move the camera smoothly so the location is the focus point at the centre of the screen, keep the current heading, and mark the notification read. Notifications without a location MUST NOT show the button.

#### Scenario: Show me on a stuck notification
- **GIVEN** an open Urgent notification about visitors stuck at a slope end zone
- **WHEN** the player taps Show me
- **THEN** the camera moves until the end zone is at the centre of the screen, and the notification is marked read

#### Scenario: No location
- **WHEN** the player opens a notification that has no world location
- **THEN** the drawer shows Close and no Show me button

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
