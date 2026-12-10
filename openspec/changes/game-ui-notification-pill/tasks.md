# Tasks

## 1. History model

- [x] 1.1 Add `NotificationHistory` in `UI/Hud` (design §1, §2): 25-entry cap newest first, read state, unread count, `HasAppeared`, takeover with latest-wins and a 10 s real-time timer, `Acknowledge`, `MarkRead`, `MarkAllRead`, `EndTakeover`, `Tick`, `Changed`. Delete `NotificationQueue` and `NotificationQueueTests`, and point `HudController`/`HudSession` at the new class. Verify with edit-mode tests in `Tests/Simulation.Tests/Hud/NotificationHistoryTests.cs` covering the spec scenarios "Quiet start", "Everything read", "Two unread", "OK", "Timeout", "Paused game" (fake clock), "Burst of two", "Twenty-sixth notification" and "Mark all read", and that the project compiles with no references to `NotificationQueue` left.

## 2. Pill

- [x] 2.1 Replace the `ember` line in the HUD UXML/USS with the `notification-pill` (severity icon, ellipsised label, centred 48×48 drawer handle, OK) in the top row between the money pill and the top-right group with `space-4` gaps, plus the normal and `--takeover` (`snow` fill, `brand` text) styles from tokens (design §3). Add `NotificationPillController` that renders the history: hidden until `HasAppeared`, count text ("No new notifications" / "1 Unread notification" / "N Unread notifications"), takeover title and OK. Verify with edit-mode UI tests for "Pill between money and Resort pills", "Notification arrives", "Long title", "One unread" and "Touch size" (handle and OK at least 44×44).
- [x] 2.2 Add the entry animation (design §4) and the HUD tick that calls `NotificationHistory.Tick` with an unscaled clock. Verify with a play-mode test that the pill is `display: none` before the first notification, finishes its entry within 0.5 s of the first notification, and returns to the normal state 10 s after a takeover while the game is paused.

## 3. Drawer

- [x] 3.1 Add the drawer panel under the pill: header with Mark all read and Close, a virtualised list of history rows (severity icon, ellipsised title, game date and time, unread dot + bold title, 56 px rows), max height half the screen (design §3). Open and close by the handle, register it as `HudPopups.NotificationDrawer`, and close on Close, tap outside (swallowed) and Escape. Verify with edit-mode UI tests for "Open the drawer", "Long list", "Mark all read", "Close by handle", "Escape", "Resort menu closes the drawer" and "Keyboard" (handle opens on Submit), and that a list row is at least 44×44.
- [x] 3.2 Add the details view (severity icon + label, title, scrolling message, time, Show me, action button, Back), reusing the existing Show me and action plumbing, so that opening a row marks it read and Show me or an action closes the drawer. Tapping the takeover title opens the drawer on its details. Verify with edit-mode UI tests for "Read a notification", "Back to the list", "Tap the title", "Urgent notification", "No location", "No action" and "Keyboard" (action on Submit), and a play-mode test for "Show me on a stuck notification" and "Show in build menu".

## 4. Layout, theme and docs

- [ ] 4.1 Check the layout at 1280×720, 1440×1080 at the largest UI scale and 2560×1080, in Day and Night themes, with a long takeover title. Extend the existing HUD no-overlap test with the notification pill. Verify the `game-hud` scenarios "Narrow window" and "Wide window" pass, and record the minimum pill width and contrast checks (`brand` on `snow`, Day and Night) in the task notes.
- [ ] 4.2 Update `docs/game-plan.md` (HUD section): describe the notification pill, unread count, takeover with OK and the 25-item drawer, and keep "notification drawer" in the one-top-popup sentence. Verify by reading the doc back against the `player-notifications` delta.
