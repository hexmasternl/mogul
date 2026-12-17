# Design

## Context

The speed control group (`time-controls` spec, `game/Assets/Mogul/UI/Hud/SpeedControls*`) has five 44 × 44 round buttons. Pause holds only an icon. The four running speeds carry the `speed-button--factor` class, which stacks an 18 px icon over a `Label` (`speed-<speed>-factor`) that `SpeedControlsController.Refresh` fills with `FactorText` (speed factor × the 15× daytime rate). Issue #128 asks for the text to go.

## Goals / Non-Goals

**Goals:** all five buttons look alike (icon only, same icon size); no dead factor elements, styles or code remain; layout, hit targets, selection, accessibility and shortcuts keep working.

**Non-Goals:** changing speeds, factors, icons, group position or the shortcut keys.

## Decisions

1. **Remove, don't hide.** The labels are deleted from the UXML rather than hidden with `display: none`, so no invisible text element lingers and the acceptance criterion "no dead `-factor` elements" holds. Alternative (hide by USS) rejected: it leaves dead markup and a code path that still writes text.
2. **Running speeds use the plain `speed-button` style.** Dropping `speed-button--factor` brings back the row layout, zero padding and the default icon size Pause already uses, so the five buttons are identical in shape. `speed-button--last` stays on Fastest.
3. **Accessible label unchanged.** `AccessibleLabelOf` keeps "Name, N times" for running speeds and "(selected)" for the selected one. It needs `GameTimeFactorOf`, which stays. `FactorText` (visible text only) and `FactorLabelOf` are removed. If the team answers the open question with "name only", only `AccessibleLabelOf` and one test assertion change.
4. **Tests assert absence.** `RunningSpeeds_ShowTheirFactor_AndPauseOnlyItsIcon` becomes a test that every button holds no `Label` (or `TextElement`) child with text, and that Play–Fastest icons have the same resolved size as Pause's. `HudLayoutTests` drops the factor-label containment check; its width/height/inside-safe-area checks stay.

## Risks / Trade-offs

- Players lose the at-a-glance number. Mitigation: icons and order show relative speed; the accessible label still names the factor. Noted as an open question in the proposal.
- Other code or tests might use `FactorLabelOf` / `FactorText`. A grep at triage found only `SpeedControlsTests` and `HudLayoutTests` (the `FactorText` in `ResortValuePanel` is an unrelated method of that panel and must not be touched).
