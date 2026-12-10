# Proposal

> GitHub issue: [#109 [Game] - Notification pill across the top bar with a pull-down drawer of the 25 latest notifications](https://github.com/hexmasternl/mogul/issues/109)

## Why

Today's notification drawer shows one `ember` line at a time, ordered by severity. Info notifications fade after 8 seconds and the line hides once everything is read or dismissed. As a result the player can't see how much needs attention and can't look back at what happened. A notification pill that stays in the top bar, with an unread count and a history of the 25 latest notifications, tells the player at a glance whether something needs attention. A new notification still catches the eye for a short while.

## What Changes

- **BREAKING (spec):** replace the collapsed `ember` line, the severity-ordered queue with "+N", the 8-second Info fade and the Dismiss button with a **notification pill**. The pill spans the top bar between the money pill and the Resort pill, with a `space-4` gap to both.
- The pill is hidden until the first notification of the session. It then enters with an animation (grows from the centre and slides down) and stays visible.
- Normal state: **No new notifications** / **1 Unread notification** / **N Unread notifications**, with a drawer handle at the horizontal centre.
- Takeover state: a new notification turns the pill `snow` with `brand` text and shows its severity icon, its title (one line, ellipsised) and an **OK** button. OK marks it read. Otherwise the pill returns to the normal state after 10 seconds of real time and the notification stays unread. In a burst the latest notification always wins and the timer restarts.
- Drawer: the handle pulls down a scrollable list of the 25 latest notifications, newest first. Each row has a severity icon, title, game time and read/unread mark. Tapping a row opens a details view (full message, Show me, action button, Back) and marks the notification read. The drawer also has **Mark all read** and **Close**. It closes by handle, Close, a tap outside or Escape, and follows the one-top-popup rule.
- History beyond 25 notifications is dropped. History and read states last for the session only (not saved).
- Update `docs/game-plan.md` (HUD section) to describe the pill.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `player-notifications`: the drawer and queue rules are replaced by the notification pill, takeover, unread count and 25-item drawer. Severity icons, Show me and the action button move into the drawer's details view.
- `game-hud`: the no-overlap rule includes the notification pill, which shrinks to fit between the money pill and the Resort pill. The pill's own placement is specified in `player-notifications`.

## Impact

- Code: `UI/Hud/NotificationQueue.cs` is replaced by a notification history model (25 latest, read state, takeover timer). `UI/Hud/NotificationDrawerController.cs` and the HUD UXML/USS are rebuilt as pill + drawer. `UI/Hud/HudPopups.cs` and `HudController.cs` wiring is updated. Notification sources (`INotificationFeed` implementations) are unchanged.
- Tests: `Tests/Simulation.Tests/Hud/NotificationQueueTests.cs` is rewritten for the new rules. The HUD layout tests gain the pill.
- Specs: `player-notifications`, `game-hud`. The open change `game-play-milestones` also edits the `player-notifications` action button. Whichever is archived second must reconcile the two (see design.md).
- Docs: `docs/game-plan.md` HUD section.

## Assumptions & open questions

- **Assumed:** all severities behave the same on the pill (10 s, OK). Urgent is not held longer. *Open: should Urgent stay on the pill until OK?*
- **Assumed:** **Mark all read** is in scope, because the unread count no longer clears by itself.
- **Assumed:** history and read states are session-only. After loading a save the pill is hidden until the next notification. *Open: should they be saved with the game?*
- **Assumed:** a row opens a details view inside the drawer, so Show me and notification actions keep working. Running either closes the drawer and marks the notification read.
- **Assumed:** the drawer handle sits at the horizontal centre of the pill in both states.
- **Assumed:** the 10-second timer is real time (also while paused or sped up). Opening the drawer ends the takeover.
- **Assumed:** "white with blue text" means the `snow` fill with `brand` text. The Night theme uses those tokens' Night values.
