# Tasks

## 1. Icon-only speed buttons

- [x] 1.1 Remove the `speed-<speed>-factor` labels and the `speed-button--factor` class from `game/Assets/Mogul/UI/Hud/SpeedControls.uxml` (keep `speed-button--last` on Fastest) and update its comment; remove `.speed-button--factor`, `.speed-button--factor > .speed-button__icon`, `.speed-button__factor` and `.speed-button--selected > .speed-button__factor` from `SpeedControls.uss` (design §1, §2). Verify the project compiles and that a grep for `-factor` / `__factor` in `UI/Hud/SpeedControls*` finds nothing.
- [x] 1.2 In `SpeedControlsController.cs`, remove `FactorText`, `FactorLabelOf`, the `_factors` dictionary and the code that fills the labels; keep `AccessibleLabelOf` (name plus factor in words, "(selected)" when selected) and update the class summary (design §3). Do not touch `ResortValuePanel.FactorText`. Verify the project compiles.

## 2. Tests

- [x] 2.1 Replace `SpeedControlsTests.RunningSpeeds_ShowTheirFactor_AndPauseOnlyItsIcon` with a play-mode test that, for every speed selected in turn, no speed button contains a text element with non-empty text, and that the Play, Fast, Faster and Fastest icons have the same resolved size as the Pause icon; keep the assertions that Fast's accessible label starts with "Fast, 60 times" and Pause's with "Pause" (spec "Speed control group on the HUD").
- [x] 2.2 In `HudLayoutTests`, remove the factor-label containment check and keep the 44 × 44 and inside-safe-area checks for every button; run the HUD layout test across the sizes, aspect ratios and UI scales (spec "HUD still fits with the speed control group").

## 3. Docs

- [ ] 3.1 Update the "Controls" bullet of `docs/seasons.md` §2 so the running speeds no longer show their factor under the icon (icon-only buttons; the factor is in the accessible label).
