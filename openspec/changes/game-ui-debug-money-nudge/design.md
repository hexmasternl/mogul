## Context

`HudDebugPanel` (`game/Assets/Mogul/UI/Game/HudDebugPanel.cs`, compiled only under `UNITY_EDITOR || DEVELOPMENT_BUILD`) builds its money row from one constant, `public const long Nudge = 5_000;`. The buttons call `HudSession.AddToBalance(±Nudge)`, which books through the session ledger (archived `game-play-economy` design §5), and their labels are `"+" + HudFormat.Taler(Nudge)` and `HudFormat.Minus + HudFormat.Taler(Nudge)`. Buttons have `minWidth`/`minHeight` 48, `flexShrink = 0`, and sit in a no-wrap row. `HudDebugPanelTests` checks button sizes at 1920×1080 and expects `Tl 1,995,000` after a minus nudge from the Tl 2,000,000 start. `ReleaseBuildContentTests` checks that the panel is compiled out.

## Goals / Non-Goals

**Goals:**
- One tap moves the balance by Tl 500,000, with the labels following.
- The money row keeps fitting the panel and keeps 44×44 px targets.

**Non-Goals:**
- A configurable step, extra buttons, or changes to other debug controls.
- Any change to the money pill, the income flash or the debt rules.

## Decisions

### D1. Change the constant only

Set `Nudge = 500_000`. The labels become `+Tl 500,000` and `−Tl 500,000` through `HudFormat.Taler`, which only shortens at Tl 100,000,000, so no format change is needed. Alternative: a balance-file entry or setting. Rejected: it is a development tool, and the issue asks for a fixed step.

### D2. Tests derive from the constant

Rewrite the expected balances in `Nudges_MoveTheBalance_AndAnIncreaseFlashes` from the starting balance and `HudDebugPanel.Nudge` (formatted with `HudFormat.Taler`) instead of literals, and assert the labels equal `"+" + HudFormat.Taler(Nudge)` and `HudFormat.Minus + HudFormat.Taler(Nudge)`, so a later step change touches one line. Keep one literal assertion of `+Tl 500,000` so the spec's label stays guarded.

### D3. Layout check at both scales

Each label grows by two digits and a comma (about 4 characters). The row does not wrap and buttons do not shrink, so a wider row widens the panel; at 1920×1080 that is harmless, but at mobile scale the panel must stay inside the debug stack's safe area. Extend the panel test to open it at 1920×1080 and at a mobile-scale resolution, and assert both money buttons are at least 44×44 px, their labels are not clipped (text width within the button's content box) and the buttons lie within the panel's bounds. If the row overflows at mobile scale, allow the money row to wrap (`Wrap.Wrap`) rather than shrinking the buttons.

## Risks / Trade-offs

- [Five minus taps from the start reach overdraft and start debt rules, warnings and eventually a rescue loan] → Intended: it makes debt testing easy. Testers can tap plus to recover.
- [A wider panel could cover the camera controls at small sizes] → D3's mobile-scale check catches it.

## Open Questions

- Is a second, larger step (for example ±5,000,000) worth adding later for the most expensive cable cars?
