# Proposal

> GitHub issue: [#148 HUD pills change width whenever their figures change, so the top bar flickers](https://github.com/hexmasternl/mogul/issues/148)

## Why

The HUD pills take their width from their current text. The money balance, the weather figures, the visitor counts, the Goals badge, the notification count and the lift wait badges change all the time, and whenever one gains or loses a digit (or a narrow `1` becomes a wider digit) its pill changes width and pushes its neighbours. With several values updating on every HUD poll, the top bar seems to flicker, in the one part of the interface the player glances at dozens of times a minute. Taps also risk landing on a pill that just moved.

The design system's new **HUD** chapter (`design-system/mogul-design.md` § HUD, *Stable widths*) sets the rule: the figures change, the shapes do not. Only the time pill follows it today (`TimePillController.ReserveWidth`).

## What Changes

- **A shared width reservation helper**, generalised from `TimePillController.ReserveWidth`: a label gets a *template* (its widest expected text, with `0` for every digit). Before measuring, each `0` is replaced by the widest digit of the label's resolved font, measured at run time. The result is set as the label's `min-width` and measured again on `GeometryChangedEvent` (font size or UI scale change). A value wider than its template grows the slot once; the slot never shrinks back during the session.
- **Every ticking HUD figure reserves its template**: money `−Tl 00,000,000`, temperature `−00 °C`, wind `000 km/h`, snow depth Top and Valley `000 cm`, visitors Resort and Slopes `00,000`, Goals badge `00`, lift wait badge `00 min`, notification count the widest of `No new notifications` and `00 Unread notifications`. The time pill moves onto the same helper with its existing `Wed 30 Sep · 23:59` template.
- **Numbers align right** inside their reserved slot; the time read-out stays left-aligned.
- **The money pill always reserves its warning icon** (empty while the balance is positive), so a balance around zero doesn't change its width.
- **The Goals badge shows `99+`** above 99 unclaimed rewards, and only rewrites its text when the count changes.
- The notification takeover keeps truncating its title with an ellipsis; switching between count and takeover remains an allowed width change.
- Specs: `game-hud` (stable pill widths), `milestones-panel` (badge `99+`, stable width), `player-notifications` (stable count width), `lift-queues` (stable wait badge width).

## Assumptions & open questions

- **Assumption:** the widest digit is found by measuring `0`–`9` with the label's own resolved style instead of hard-coding a Barlow digit, so a font or weight change keeps working.
- **Assumption:** the grown-once width lives in memory only; it is not saved, and a new session starts from the templates.
- **Assumption:** the notification pill reserves its count template only in the count state; in the takeover it keeps its flexible width with an ellipsis.
- **Assumption:** the lift wait badge is included, although it floats over the world, because the design system lists it.
- **Open:** the design system says "every label stays" when the top bar is short, but `HudController.UpdateWrap` already hides the weather wind and the Goals caption at narrow windows and the largest UI scale. This change keeps those steps; revisit them against the HUD chapter in a separate change?
- **Open:** reserved widths make the pills slightly wider up front, so the short-row steps (compact weather and Goals, second row, tight) may start at slightly larger windows than today. Acceptable as long as every element stays visible and nothing overlaps?

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `game-hud`: the money, weather and visitors pills keep their width while their figures change (template widths, right-aligned figures, grow-once, reserved warning icon).
- `milestones-panel`: the Goals badge reserves its width and shows `99+` above 99.
- `player-notifications`: the notification pill keeps its width while the unread count changes.
- `lift-queues`: the wait badge keeps its width while the wait changes.

## Impact

- Code: new shared helper under `game/Assets/Mogul/UI/Hud/` (for example `ReservedWidth`), used by `TimePillController`, `MoneyPillController`, `WeatherPillController`, `VisitorsPillController`, `GoalsPillController`, `NotificationPillController` and `game/Assets/Mogul/UI/Game/LiftWaitBadges.cs`; USS for right alignment and the money warning slot; `HudController.UpdateWrap` measurements (compact widths) must still work with reserved widths.
- Tests: new PlayMode tests for stable widths; `HudLayoutTests`, `TimePillTests` and the milestones and notification pill tests must still pass.
- No save format, simulation or balance changes.
