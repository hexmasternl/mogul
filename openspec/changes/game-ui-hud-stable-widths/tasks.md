# Tasks

## 1. Shared width reservation

- [x] 1.1 Add a `ReservedWidth` helper in `Mogul.UI.Hud` (design §1): attached to a `Label` with a template; measures the digits `0`–`9` with the label's resolved style, replaces every `0` in the template with the widest, measures it and sets `ceil(width)` as `style.minWidth` (only when it differs); re-measures on `GeometryChangedEvent` when the font size changed; `Grow()` measures the current text and keeps the widest width for the session, scaled with the font size on a UI scale change. Verify the project compiles.
- [x] 1.2 Let `HudLabel` take an optional `ReservedWidth` and call `Grow()` after each text write; add the template constants next to `HudFormat` (design §2). Edit-mode test: the typical outputs of `HudFormat.Taler`, `Temperature`, `Wind`, `SnowDepth` and `Count` have no more characters than their templates for in-range values.
- [x] 1.3 Move `TimePillController` onto the helper with its existing `Wed 30 Sep · 23:59` template and remove its private `ReserveWidth`; `TimePillTests` still pass.

## 2. HUD pills

- [ ] 2.1 Add a `hud-figure--reserved` USS class that right-aligns the text, and use it on the money, weather and visitors figures; the time label stays left-aligned (design §3).
- [ ] 2.2 Reserve the money (`−Tl 00,000,000`), weather (`−00 °C`, `000 km/h`, `000 cm` ×2) and visitors (`00,000` ×2) figures through the helper in their controllers.
- [ ] 2.3 Keep `money-warning` in layout while the balance is positive (`visibility: hidden` instead of `display: none`), keep `ShowsWarning` true only for a negative balance, and check the negative styling and income flash still work (design §4).
- [ ] 2.4 Goals badge: format `99+` above 99, write the text only when the formatted string changes, reserve `00` (design §5).
- [ ] 2.5 Notification pill: reserve the count template in the count state, suspend it in the takeover and restore it on return; the takeover title keeps its ellipsis (design §6).
- [ ] 2.6 Lift wait badges: reserve `00 min` on each badge's text label when it is created (design §7).

## 3. Tests

- [ ] 3.1 PlayMode test (spec game-hud "HUD figures keep their width", "Money pill reserves its warning icon"): drive the visitors pill through `9` → `10` → `1,000`, the weather pill through `−1 °C` → `−12 °C`, `9` → `12 km/h`, `98` → `102 cm`, and the money pill through `Tl 9,980` → `Tl 10,020` → `−Tl 3,200` → `Tl 800`; assert each pill's `resolvedStyle.width` doesn't change.
- [ ] 3.2 PlayMode test (spec game-hud "Outgrown slots grow once", "HUD figures align right"): `99,999` → `100,000` grows the visitors pill once and `900` doesn't shrink it; a short figure sits at the right end of its slot.
- [ ] 3.3 PlayMode tests for the Goals badge (`9` → `10` keeps the width, `120` reads `99+`), the notification count (`No new notifications` → `1 Unread notification` → `12 Unread notifications` keeps the width; a long takeover title moves no other pill) and a lift wait badge (`9 min` → `12 min` keeps the width).
- [ ] 3.4 PlayMode test (spec game-hud "Reserved widths follow the UI scale"): changing the UI scale from 100% to 130% re-measures every reservation and nothing overlaps.
- [ ] 3.5 Run `HudLayoutTests` (every supported shape at the smallest and largest UI scale, tight state, second row), `TimePillTests`, the milestones and notification pill tests; fix the compact-step measurements in `HudController.UpdateWrap` if reserved widths broke them (design §8), and record in design.md if the short-row steps now start at larger windows.
