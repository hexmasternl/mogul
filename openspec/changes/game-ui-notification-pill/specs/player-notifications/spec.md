## ADDED Requirements

### Requirement: Notification pill placement

The HUD SHALL show a notification pill in the top bar that fills the width between the money pill on the left and the Resort pill on the right, keeping a `space-4` gap to each and the same top inset as the other pills. The pill MUST stay inside the safe area and MUST NOT overlap any other HUD element.

#### Scenario: Pill between money and Resort pills
- **WHEN** the pill is shown at 1920×1080
- **THEN** its left edge is 16 reference pixels right of the money pill, its right edge is 16 reference pixels left of the Resort pill, and it is on the same row as both

### Requirement: Pill appears with the first notification

The notification pill SHALL be hidden until the first notification of the session is raised. While hidden it MUST NOT take up space or block input on the game world. When the first notification is raised, the pill MUST appear with an entry animation that grows it from its horizontal centre and slides it down into place in no more than 0.5 seconds. From then on it MUST stay visible for the rest of the session, also when every notification is read.

#### Scenario: Quiet start
- **WHEN** a new game starts and no notification has been raised
- **THEN** nothing is shown between the money pill and the Resort pill, and clicks or taps there reach the game world

#### Scenario: First notification
- **WHEN** the first notification of the session is raised
- **THEN** the pill grows out from the centre and slides down into place within 0.5 seconds, showing that notification

#### Scenario: Everything read
- **WHEN** the player has read every notification
- **THEN** the pill is still shown and reads "No new notifications"

### Requirement: Pill shows the unread count

When no notification is taking over the pill, the pill SHALL show the number of unread notifications in the history: "No new notifications" when there are none, "1 Unread notification" when there is one, and "N Unread notifications" otherwise, with N the count. A drawer handle MUST sit at the horizontal centre of the pill in both the normal and the takeover state.

#### Scenario: Two unread
- **WHEN** two notifications are unread and no takeover is showing
- **THEN** the pill reads "2 Unread notifications" and shows the drawer handle at its centre

#### Scenario: One unread
- **WHEN** one notification is unread and no takeover is showing
- **THEN** the pill reads "1 Unread notification"

### Requirement: New notification takes over the pill

When a notification is raised, the pill SHALL switch to the takeover state within 0.3 seconds. In this state it uses a `snow` fill with `brand` text and shows the notification's severity icon followed by its title, and an **OK** button at its right end. The title MUST stay on one line and MUST be cut off with an ellipsis when it does not fit. Tapping or clicking the title MUST open the drawer on that notification's details.

#### Scenario: Notification arrives
- **WHEN** the Warning notification "Queue at Dorfbahn: 16 min" is raised
- **THEN** within 0.3 seconds the pill turns `snow` with `brand` text and shows the Warning icon, "Queue at Dorfbahn: 16 min" and an OK button

#### Scenario: Long title
- **WHEN** a notification's title is wider than the space on the pill
- **THEN** the pill shows the start of the title ending in an ellipsis, on one line, and the severity icon, drawer handle and OK stay visible

#### Scenario: Tap the title
- **WHEN** the player taps the title on a pill in the takeover state
- **THEN** the drawer opens on that notification's details and the notification is marked read

### Requirement: OK and the takeover timer

Tapping or clicking **OK** on a pill in the takeover state SHALL mark that notification read and return the pill to the normal state. When OK is not used, the pill MUST return to the normal state 10 seconds of real time after the takeover started, and the notification MUST stay unread in the history. The timer MUST run on real time, regardless of game speed or pause. Opening the drawer MUST end the takeover.

#### Scenario: OK
- **WHEN** a notification is on the pill and the player taps OK
- **THEN** the notification is marked read and the pill shows the unread count without it

#### Scenario: Timeout
- **WHEN** a notification is on the pill and the player does nothing for 10 seconds
- **THEN** the pill returns to the normal state, and the notification is listed as unread and counted

#### Scenario: Paused game
- **WHEN** game time is paused and a notification is on the pill
- **THEN** the pill still returns to the normal state after 10 seconds of real time

### Requirement: Latest notification wins

When a notification is raised while another is taking over the pill, the pill SHALL show the new notification, the replaced one MUST stay unread in the history, and the 10-second timer MUST restart. Severity MUST NOT change which notification is shown.

#### Scenario: Burst of two
- **WHEN** an Urgent notification is raised and an Info notification follows 2 seconds later
- **THEN** the pill shows the Info notification, the Urgent one is unread in the list, and the pill returns to the normal state 10 seconds after the Info notification arrived

### Requirement: Notification history keeps the 25 latest

The game SHALL keep a history of the 25 latest notifications of the session with their read state, newest first. When a 26th notification is raised, the oldest MUST be dropped, and a dropped notification MUST no longer count as unread. The history and read states MUST NOT be saved with the game. After loading a save the pill is hidden until the next notification is raised.

#### Scenario: Twenty-sixth notification
- **WHEN** 25 notifications are in the history and another is raised
- **THEN** the history holds the 25 newest and the oldest is gone from the list and the unread count

#### Scenario: Loading a save
- **WHEN** the player loads a saved game
- **THEN** the history is empty and the pill is hidden until the next notification

### Requirement: Drawer lists the notification history

Tapping or clicking the drawer handle SHALL pull a panel down from the pill that lists the history, newest first. Each row MUST show the severity icon, the title on one line with an ellipsis, the game date and time it was raised, and an unread mark (a dot plus bold title) that does not rely on colour alone. The list MUST scroll when it is taller than the drawer's maximum height. The drawer MUST offer **Mark all read** and **Close**.

#### Scenario: Open the drawer
- **WHEN** the history holds three notifications, two unread, and the player taps the drawer handle
- **THEN** the drawer opens below the pill with three rows, newest first, and the two unread rows show the unread mark

#### Scenario: Long list
- **WHEN** the history holds 25 notifications and the drawer is open
- **THEN** the list scrolls to show every row

#### Scenario: Mark all read
- **WHEN** the player taps Mark all read
- **THEN** every row loses its unread mark and the pill reads "No new notifications"

### Requirement: Opening a notification from the drawer

Tapping or clicking a row SHALL show that notification's details inside the drawer: its severity icon with a text label, title, full message (scrolling when long), the game date and time it was raised, **Show me** and the action button where the notification has them, and **Back** to return to the list. Opening the details MUST mark the notification read.

#### Scenario: Read a notification
- **WHEN** the player taps an unread row
- **THEN** the drawer shows the full title, message, severity with label and time, and a Back button, and the notification is marked read

#### Scenario: Back to the list
- **WHEN** the player taps Back in the details
- **THEN** the drawer shows the list again at the same scroll position

### Requirement: Closing the drawer

The drawer SHALL close when the player taps the drawer handle again, taps **Close**, taps outside the drawer or presses Escape. A tap outside MUST NOT select or build anything in the world. The drawer is the "notification drawer" of the one-top-popup rule: opening it closes the Resort menu or the build row, and opening either of those closes it.

#### Scenario: Close by handle
- **WHEN** the drawer is open and the player taps the drawer handle
- **THEN** the drawer closes and only the pill remains

#### Scenario: Escape
- **WHEN** the drawer is open and the player presses Escape
- **THEN** the drawer closes

#### Scenario: Resort menu closes the drawer
- **WHEN** the drawer is open and the player opens the Resort menu
- **THEN** the drawer closes and the Resort menu is shown

### Requirement: Pill and drawer are touch-safe

The drawer handle, OK, Mark all read, Close, Back, Show me, the action button and every list row SHALL each be at least 44×44 reference pixels. Each MUST work by tap, click, or focus plus Submit, and nothing MUST open or change on hover. No right-click is needed.

#### Scenario: Touch size
- **WHEN** an automated UI test inspects the drawer handle, OK and a list row
- **THEN** each has a laid-out size of at least 44×44 reference pixels

#### Scenario: Keyboard
- **WHEN** the player focuses the drawer handle and presses Submit
- **THEN** the drawer opens as if it had been tapped

## MODIFIED Requirements

### Requirement: Severity is visible without colour

Each notification SHALL show its severity (Urgent, Warning or Info) as an icon on the pill in the takeover state and in each drawer row, and as an icon with a text label in the notification's details.

#### Scenario: Urgent notification
- **WHEN** an Urgent notification takes over the pill and is then opened from the drawer
- **THEN** the pill shows the Urgent icon, its row shows the Urgent icon, and the details show the Urgent icon with the label "Urgent"

### Requirement: Show me moves the camera to the problem

A notification MAY carry a world location. When it does, its details in the drawer SHALL show a **Show me** button of at least 44 × 44 reference pixels. Tapping or clicking it MUST close the drawer, move the camera smoothly so the location is the focus point at the centre of the screen, and keep the current heading. Notifications without a location MUST NOT show the button.

#### Scenario: Show me on a stuck notification
- **GIVEN** the details of an Urgent notification about visitors stuck at a slope end zone
- **WHEN** the player taps Show me
- **THEN** the drawer closes and the camera moves until the end zone is at the centre of the screen

#### Scenario: No location
- **WHEN** the player opens a notification that has no world location
- **THEN** the details show no Show me button

### Requirement: Notification action button

A notification MAY carry one action with a short label, such as **Show in build menu** or **Open Research**. When it does, its details in the drawer SHALL show a button with that label, at least 44 × 44 reference pixels. Tapping or clicking it MUST run the action and close the drawer. Notifications without an action MUST NOT show the button.

#### Scenario: Show in build menu
- **GIVEN** the details of the Info notification "Triple chairlift invented" with a Show in build menu action
- **WHEN** the player taps Show in build menu
- **THEN** the drawer closes and the build row opens

#### Scenario: No action
- **WHEN** the player opens a notification that has no action
- **THEN** the details show no action button

#### Scenario: Keyboard
- **WHEN** the details show an action button and the player focuses it and presses Submit
- **THEN** the action runs as if it had been tapped

## REMOVED Requirements

### Requirement: Drawer hidden when there is nothing to show

**Reason**: The pill stays visible once the first notification of the session has been raised, even when nothing is unread.
**Migration**: See "Pill appears with the first notification".

### Requirement: New notification shows as one line

**Reason**: The `ember` collapsed line is replaced by the pill's takeover state (`snow` fill, `brand` text, OK).
**Migration**: See "New notification takes over the pill".

### Requirement: Opening shows the full message

**Reason**: Full messages are opened from a row in the drawer's list rather than from the collapsed line.
**Migration**: See "Opening a notification from the drawer".

### Requirement: Severity decides how long a notification stays

**Reason**: Every notification takes over the pill for 10 seconds or until OK, whatever its severity. No notification fades out of the history unread.
**Migration**: See "OK and the takeover timer".

### Requirement: Dismiss without opening

**Reason**: OK on the pill and Mark all read in the drawer replace Dismiss.
**Migration**: See "OK and the takeover timer" and "Drawer lists the notification history".

### Requirement: Notifications queue

**Reason**: The severity-ordered queue with a "+N" indicator is replaced by the latest-wins takeover and the unread count.
**Migration**: See "Latest notification wins" and "Pill shows the unread count".

### Requirement: Drawer is touch-safe and stays clear of the HUD

**Reason**: Superseded by the touch rules for the pill and drawer and the pill placement.
**Migration**: See "Pill and drawer are touch-safe" and "Notification pill placement".
