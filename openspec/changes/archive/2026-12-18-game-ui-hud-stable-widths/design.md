# Design

## Context

`design-system/mogul-design.md` § HUD (*Stable widths*) requires every ticking HUD figure to reserve the width of its widest expected text. Today only `TimePillController` does this: on the label's `GeometryChangedEvent` it measures `WidestText` with `Label.MeasureTextSize` and sets the ceiling as `style.minWidth`. The other HUD figures size to content:

- `MoneyPillController` (`money-value`, plus the `money-warning` icon that is hidden with `hud--hidden` while the balance is positive, which removes it from layout).
- `WeatherPillController` (`weather-temperature`, `weather-wind`, `weather-snow-top`, `weather-snow-valley`).
- `VisitorsPillController` (`visitors-resort`, `visitors-slopes`).
- `GoalsPillController` (`goals-badge`, text written on every refresh, no upper bound).
- `NotificationPillController` (count text via `CountText`).
- `LiftWaitBadges` (`lift-wait-badge-text`, text written only when it changes).

`HudLabel` already writes a label only when its key changes. `HudController.UpdateWrap` handles a short top bar by making the weather pill and Goals pill compact, wrapping the notification pill to a second row and, last, the tight state; it measures `WindWidth` and `CaptionWidth` from `worldBound` before hiding them.

## Goals / Non-Goals

**Goals:**
- No HUD pill or badge changes width because a ticking value changed.
- One shared helper for every reserved figure, including the time pill.
- Width changes only on events: state switches (notification count/takeover, Goals badge shown/hidden, compact steps), window resize and UI scale change.

**Non-Goals:**
- Restyling the pills to the HUD chapter's anatomy beyond what stable widths need.
- Changing the short-row steps (compact weather and Goals, second row, tight).
- Tabular figures in other panels (finance, statistics).

## Decisions

### 1. `ReservedWidth` helper

A small class in `Mogul.UI.Hud` attached to one `Label` with a template string:

- On `GeometryChangedEvent` (and once when attached) it reads the label's resolved font size; if that differs from the last measurement (or nothing was measured yet), it measures the digits `0`–`9` with `MeasureTextSize`, takes the widest, builds the measuring string by replacing every `0` in the template with that digit, measures it, and stores `ceil(width)` as the template width.
- `min-width` = max(template width, grown width). It is only assigned when it differs from the current value, so it never triggers a layout loop (the time pill already relies on this).
- **Grow once:** after a text write, the owner calls `Grow()`, which measures the current text; if it is wider than the current `min-width`, the grown width becomes that and stays for the session. It never shrinks. Measuring the current text happens only on a write, which `HudLabel` already limits to real changes.
- A UI scale change alters the resolved font size, so the template is re-measured; the grown width is scaled by the ratio of new to old font size so it does not have to be rediscovered.

Alternatives considered: a hard-coded widest Barlow digit (breaks on font change); a monospace font (against the design system's Barlow figures); fixed `width` in USS (does not follow UI scale or localisation).

`HudLabel` gets an optional `ReservedWidth` so `Show` calls `Grow()` after each write. `TimePillController.ReserveWidth` is replaced by the helper with the existing `Wed 30 Sep · 23:59` template. The helper only substitutes `0` characters, so the time template's other digits are measured as written; the `0` in `30` becomes the widest digit, which can only make the reservation equal or wider than today.

### 2. Templates

| Label | Template |
| --- | --- |
| `money-value` | `−Tl 00,000,000` |
| `weather-temperature` | `−00 °C` |
| `weather-wind` | `000 km/h` |
| `weather-snow-top`, `weather-snow-valley` | `000 cm` |
| `visitors-resort`, `visitors-slopes` | `00,000` |
| `goals-badge` | `00` |
| `lift-wait-badge-text` | `00 min` |
| `notification` count label (count state only) | the wider of `No new notifications` and `00 Unread notifications` |
| `time-text` | `Wed 30 Sep · 23:59` |

The templates live as constants next to the formats in `HudFormat` (or the owning controller), so a test can check that every format's typical output fits its template.

### 3. Alignment

Reserved number labels get `-unity-text-align: middle-right` through a shared USS class (`hud-figure--reserved`); the time label keeps `middle-left`. The caption next to a figure therefore never moves.

### 4. Money warning slot

`money-warning` stays in layout while the balance is positive: it is hidden with `visibility: hidden` (a class such as `hud--invisible`) instead of `hud--hidden`/`display: none`, so the icon's width plus `space-1` is always reserved. `ShowsWarning` keeps its meaning (true only for a negative balance). The pill's negative styling (`hud-pill--negative`) is unchanged.

### 5. Goals badge

`ShowCount` formats `count > 99 ? "99+" : count`, writes the text only when the formatted string changes, and reserves `00`. `99+` is wider than `00`, so it grows the badge once, which the grow-once rule allows. Showing and hiding the badge stays an allowed width change.

### 6. Notification pill

In the count state the label reserves the count template. When the pill switches to the takeover, the reservation is suspended (`min-width` reset to the takeover's own rules: flexible, ellipsis), and restored on return to the count state. Both switches are events, so the width change is allowed.

### 7. Lift wait badges

Each badge's text label gets the `00 min` template when it is created. Badges are pooled per lift, so the grow-once width belongs to the badge instance.

### 8. Interplay with `UpdateWrap`

The compact steps measure `WindWidth` and `CaptionWidth` from `worldBound`, which now includes the reserved width of the wind label; that is correct (it is the room freed when hiding it). Reserved widths make the right group wider by at most a few digits per figure; the existing layout tests at 1440×1080 and 1280×720 at the largest UI scale decide whether the steps still keep everything visible.

## Risks / Trade-offs

- **Wider pills at narrow windows** → the compact and tight steps may kick in a little earlier. Mitigation: run `HudLayoutTests` at every supported shape and scale; if an element no longer fits, tighten the templates only as far as the design system allows and flag it.
- **Measuring cost** → digit measurement runs on geometry changes only (resize, scale), and `Grow()` only on real text writes, so the poll path adds one `MeasureTextSize` per changed figure at most. Acceptable at the HUD poll rate (≤ 2 Hz).
- **Layout loop** → setting `min-width` inside `GeometryChangedEvent` re-triggers it; the helper only assigns when the value differs, as the time pill already does.
- **Grow-once forever** → after a very large value the slot stays wide for the session. Accepted by the design system (one change per added digit, not per update).

## Open Questions

- Should the compact steps (hiding the wind and the Goals caption) be revisited against the HUD chapter's "every label stays"? Kept as is here.
- Is starting the short-row steps at slightly larger windows acceptable, as long as nothing overlaps?

## Implementation notes

- **UI scale.** The UI scale is applied through the panel's reference resolution (`UiService.ApplyUiScale`), so resolved font sizes stay the same in panel units when the scale changes. `ReservedWidth` therefore re-measures when the resolved font size **or** the panel's `scaledPixelsPerPoint` changes (on `GeometryChangedEvent` and on attach). A reservation in panel units scales with the panel; the grown width is scaled only by a font size ratio.
- **Several templates.** `ReservedWidth` takes one or more templates and reserves the widest; the notification count passes `No new notifications` and `00 Unread notifications`.
- **Padding and floor.** The measured width includes the label's horizontal padding and borders, because `min-width` covers the whole box. An inline `min-width` replaces the style sheet's, so the Goals badge passes its USS minimum (22 px, a disc for one digit) as `ReservedWidth.Minimum`.
- **Suspended.** While the notification pill shows a takeover, the reservation is disabled (inline `min-width` cleared) and `Grow()` does nothing, so a takeover title never grows the count slot.
- **Wait badge alignment.** The wait badge's text gets `hud-figure--reserved` too, so `9 min` sits at the right like the HUD figures.
- **Goals badge text.** `GoalsPillController.ShowCount` is public so tests can show a count without completing milestones; it writes the text only when the formatted string changes.
- **Short-row steps (task 3.5, decided with the user 2026-12-18).** Reserved widths make the top bar about 170 reference units longer at 130 %. At 1440×1080 at 130 % the right group still overflowed after every existing step, so `HudController.UpdateWrap` has a new last step: the visitors pill moves to the right end of the second row (`visitors-pill--wrapped`, `hud-top-second-row--visitors`); a wrapped notification pill then fills the room between the speed controls' padding and it. It comes back first, once the centre slot has room for its measured width plus 32 units of slack. At 2560×1080 (21:9) at 130 % the centre slot drops below `MinCentreWidth`, so the notification pill now wraps there too; the Wide window scenario holds up to 115 %. Both are in the game-hud delta spec.
