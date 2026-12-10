# Design

## Context

See proposal.md (Why). Today `UI/Hud/NotificationQueue.cs` holds the unread list, sorted by severity and then age. It handles the 8 s Info fade (real-time clock injected), Dismiss and Open/Close. `NotificationDrawerController` renders the `ember` line and the open drawer from named elements in the HUD UXML. `HudPopups` enforces one top popup (Resort menu, notification drawer, build row). Notification sources raise `Notification` objects through `INotificationFeed`. Several feeds already exist (research, area unlocks, visitors, maintenance), and they stay unchanged.

## Goals / Non-Goals

**Goals:**
- A rendering-free history model that holds every rule in the specs (25 cap, read state, takeover, 10 s timer, latest wins) and can be tested in edit mode.
- A pill + drawer view that keeps the existing Show me and action plumbing.

**Non-Goals:**
- Saving the history, sounds, filtering or grouping in the list, new notification sources.

## Decisions

### 1. `NotificationHistory` replaces `NotificationQueue`
A new class in `UI/Hud` with `Func<double>` real-time clock, `Listen(INotificationFeed)`, `Add`, `Entries` (newest first, at most 25, each with `Notification` and `IsRead`), `UnreadCount`, `Takeover` (the notification on the pill or null), `Acknowledge()` (OK), `MarkRead(id)`, `MarkAllRead()`, `EndTakeover()`, `HasAppeared` and `Tick()` for the 10 s timeout, with a `Changed` event.
*Alternative:* extend `NotificationQueue`. Rejected: almost every rule changes (ordering, fade, Dismiss), so a new class with new tests is clearer than patching. The old class and its tests are deleted.

### 2. Real-time timer, driven by the HUD's update tick
`Tick()` is called from the existing HUD update (as the Info fade is today) with an unscaled clock, so pause and game speeds don't affect it. The timer restarts on every `Add` (latest wins).

### 3. View: `NotificationPillController` + drawer
The HUD UXML gets one `notification-pill` element in the top row between the money pill and the top-right group. It uses `flex-grow: 1` with `space-4` margins, so it fills the gap at every window shape. Its children are the severity icon, a label (`text-overflow: ellipsis`, `white-space: nowrap`, `overflow: hidden`), the centred drawer handle (absolutely positioned at 50 %, 48×48 hit area) and OK. The text never runs under the handle. In the normal state the count text sits in the left half, before the handle. In the takeover state the title fills the left half (icon to handle) and ellipsises before the handle. The right half holds OK at the far end. Takeover styling is a USS class (`notification-pill--takeover`) switching to `snow` / `brand` tokens, so the Night theme follows automatically.
The drawer is a panel anchored below the pill, the pill's width but at least 360 reference px and at most 640, with a maximum height of half the screen. It holds a `ListView` (virtualised, fixed row height of 56) for the list view and a details view that reuses today's details markup (severity icon + label, title, scrolling message, time, Show me, action, plus Back). Mark all read and Close sit in the drawer's header.
*Alternative:* the handle as a tab hanging below the pill. Rejected for now: it adds height under the top bar and can collide with world-anchored labels. Revisit if playtests show the centred handle eats too much title space.

### 4. Entry animation
On the first `Changed` with `HasAppeared` true, the pill starts at `scale(0.2, 1)` and `translate(0, -100%)` with opacity 0. A USS transition (0.4 s, ease-out) brings it to identity. While hidden the pill has `display: none`, so it blocks no input. `HudFade` handles the opacity part like the other HUD elements.

### 5. Popups and input
`HudPopups.NotificationDrawer` stays the popup id. Tap-outside and Escape reuse the Resort menu's existing close path, so a tap outside is swallowed and doesn't select or build.

### 6. Session-only history
The history lives in the HUD session (`HudSession`) and is created empty when a game is started or loaded. Nothing is written to the save file. The `Notification` value types already survive saving, so persisting the history later stays a small follow-up.

## Risks / Trade-offs

- [At 1280×720 or 4:3 with the largest UI scale, little room is left between the money pill and the Resort group] → The pill has a minimum width of icon + handle + OK (about 3 × 48 px plus gaps). Below that the text disappears entirely, and the layout test at 1440×1080 at the largest scale proves the pill fits without overlap. If even that fails, the pill wraps to a second row under the top bar (fallback to decide during apply, recorded in the task notes).
- [Removing Dismiss and the severity order means an Urgent notification can be pushed off the pill by an Info one within seconds] → It stays unread in the drawer and is counted. The open question on holding Urgent is carried over (below).
- [The open change `game-play-milestones` also adds a "Notification action button" requirement to `player-notifications`] → Whichever change is archived second reconciles its delta against the main spec. This change's MODIFIED action button requirement places the button in the drawer details, and milestones' "Unavailable action is hidden" still applies there.
- [The unread count only ever grows until the player acts] → Mark all read in the drawer.

## Migration Plan

UI-only, with no save format change. Delete `NotificationQueue` and its tests in the same task that adds `NotificationHistory`, so nothing references both.

## Open Questions

- Should Urgent notifications stay on the pill until OK instead of timing out after 10 s? (A later tweak to `NotificationHistory.Tick`; it doesn't change the structure.)
- Should the history and read states be saved with the game?
