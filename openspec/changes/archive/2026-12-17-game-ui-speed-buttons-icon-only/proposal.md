# Proposal

> GitHub issue: [#128 [Game] - Speed buttons show only their icon (remove the 15×, 60×, … factor text)](https://github.com/hexmasternl/mogul/issues/128)

## Why

The HUD speed control group shows each running speed's game-time factor (`15×`, `60×`, `120×`, `300×`) as text under its icon. The numbers make the group busy, squeeze the icons down to 18 px, and say little to the player: the one-, two- and three-arrow icons and their left-to-right order already tell the speeds apart. The Pause button is already icon-only and reads well; the running speeds should match it.

## What Changes

- Play, Fast, Faster and Fastest show **only their icon**, with the same size and layout as Pause. No number or `×` text appears on any speed button, selected or not.
- **BREAKING (spec):** the `time-controls` requirement "Speed buttons show their factor" is removed.
- The "Speed control group on the HUD" requirement now states that every button is icon-only, and "HUD still fits with the speed control group" no longer mentions factor labels.
- The accessible label (also the tooltip) is unchanged: the speed's name, plus the factor in words for running speeds ("Fast, 60 times"), and "(selected)" when selected.
- In code: the `speed-<speed>-factor` labels and the `speed-button--factor` class go from `SpeedControls.uxml`; `.speed-button--factor`, `.speed-button__factor` and the 18 px icon override go from `SpeedControls.uss`; `FactorText`, `FactorLabelOf` and the label dictionary go from `SpeedControlsController`. Tests and `docs/seasons.md` §2 are updated.

Unchanged: the five speeds and their factors (Play 1, Fast 4, Faster 8, Fastest 20), `GameSpeedControl.GameTimeFactorOf`, the selected-speed marking, click/tap selection and the Space / 1–4 shortcuts.

Out of scope: changing the speed factors, the number of speeds, the icons or the group's position. This is a polish of the existing HUD; it adds no feature and stays within the MVP scope (game plan §15).

## Assumptions & open questions

- Assumption: the accessible label keeps the factor in words ("Fast, 60 times"). It is not visible text, costs nothing, and keeps the information available to assistive technology. **Open:** should it shrink to just the name ("Fast")?
- Assumption: the running-speed icons go back to the full icon size Pause uses; the 18 px shrink only existed to make room for the text.
- Assumption: `GameSpeedControl.GameTimeFactorOf` stays because the accessible label and the simulation tests use it; only the visible-text helper is removed.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `time-controls`: the speed buttons become icon-only; the "Speed buttons show their factor" requirement is removed, and the group and HUD-fit requirements are reworded.

## Impact

- `game/Assets/Mogul/UI/Hud/SpeedControls.uxml`, `SpeedControls.uss`, `SpeedControlsController.cs`.
- Tests: `game/Assets/Tests/PlayMode.Tests/SpeedControlsTests.cs` (`RunningSpeeds_ShowTheirFactor_AndPauseOnlyItsIcon` rewritten), `HudLayoutTests.cs` (factor-label containment check removed).
- Docs: `docs/seasons.md` §2 (the "Controls" bullet).
- No save-format, simulation or balance change.
