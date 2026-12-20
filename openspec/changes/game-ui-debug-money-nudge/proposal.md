# Proposal

> GitHub issue: [#180 HUD debug panel: change the money buttons from ±5,000 TL to ±500,000 TL](https://github.com/hexmasternl/mogul/issues/180)

## Why

The HUD debug panel's two money buttons change the balance by Tl 5,000. Lifts, area unlocks and buildings cost hundreds of thousands to millions of Taler, so testing anything expensive, or testing what happens when money runs out, takes dozens or hundreds of taps. A step of Tl 500,000 makes either one or a few taps away.

## What Changes

- The debug panel's money buttons change the balance by Tl 500,000 instead of Tl 5,000, and read `+Tl 500,000` and `−Tl 500,000` (U+2212 minus, HUD number format).
- The ±5,000 buttons are replaced, not kept alongside.
- The money row is checked to fit the panel with the longer labels, with every button at least 44×44 px, at desktop and mobile-scale resolutions.
- Release builds are unchanged: the debug panel stays compiled out.

## Capabilities

### New Capabilities
- `hud-debug-panel`: the development-only HUD debug panel. This change specifies its money buttons; the other controls (sample notifications, Advance night, Spawn visitors) keep their current behaviour and can be specified here later.

### Modified Capabilities
- None. The money pill, the income flash and the debt rules are unchanged; the larger step only reaches them sooner.

## Impact

- Code: `game/Assets/Mogul/UI/Game/HudDebugPanel.cs` (`Nudge` constant from `5_000` to `500_000`; labels follow through `HudFormat.Taler`).
- Tests: `game/Assets/Tests/PlayMode.Tests/HudDebugPanelTests.cs` (expected balances after a nudge; layout of the wider money row).
- No save format, balance file, simulation or player-facing UI change.

## Assumptions & open questions

- Assumption: the buttons are replaced, not supplemented; the issue asks to change them.
- Assumption: the minus button may take the balance below zero, as today. From the Tl 2,000,000 start, five taps reach overdraft, and the debt rules apply as in play. That is useful for testing them, so no guard is added.
- Assumption: the amount stays a code constant; a development-only tool needs no setting or balance-file entry.
- Open question: is a second, larger step (for example ±5,000,000 for the most expensive cable cars) worth adding later?
