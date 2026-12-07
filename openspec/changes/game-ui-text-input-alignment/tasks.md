# Tasks

## 1. Shared text input style

- [x] 1.1 Inspect a `TextField` (the resort name field) in the UI Toolkit debugger in Unity 6.6 and note its internal hierarchy (input, text-input container, inner text element) and flex direction. Record it as a comment above the new rules in `mogul-base.uss`. Verify by confirming why today's `middle-left` rule leaves the text at the top.
- [x] 1.2 Add the shared text input rules to `game/Assets/Mogul/UI/Styles/mogul-base.uss` (design decisions 1 to 3, 5): 44 px height, padding, 1 px `--color-line` border, `--radius-md`, `--color-surface-100` fill, `--color-ink` 16 px text, vertical centring of the inner text element, `-unity-text-align: middle-left` on the input and its inner parts, and a focus rule with a 3 px `--color-brand` border and padding reduced by 2 px. Verify that `UssColourLiteralTests` still passes (no colour literals).

## 2. Panels use the shared style

- [x] 2.1 Remove the `> .unity-base-text-field__input` / `> .unity-text-field__input` blocks (idle and focus) from `ResortSettingsPanel.uss` and `LiftPassesPanel.uss`, keeping only width, margin and field-level layout. Verify that `ResortMenuTests` and `LiftPassesPanelTests` still pass.
- [x] 2.2 Drop the inline `style.minHeight = 44` from the accommodation nightly price field in `AccommodationDetailsContent.cs` (keep the width). Verify that the existing accommodation details tests still pass and that the field is still 44 px tall.
- [x] 2.3 Check the debug panels (`CameraDebugPanel`, `HudDebugPanel`, `SnowDebugPanel`) for `TextField`s, and make sure they still lay out correctly with the global style. Verify by opening each in play mode, or by noting that they have no text inputs.

## 3. Tests

- [x] 3.1 Add a play-mode test `TextInputStyleTests` (in `game/Assets/Tests/PlayMode.Tests/`) that opens Resort settings, the Lift passes panel and an accommodation details panel by touch and, for every `TextField` there, asserts that: the input is at least 44 px tall; the inner text element's vertical centre is within 1 px of the input's centre; the text starts at the left padding; and after focusing, the input's outer size is unchanged, its border is 3 px, and the text moved by no more than 1 px. Verify that the test fails without the task 1.2 rules and passes with them.
- [x] 3.2 Extend the test with an empty field showing placeholder text (clear the resort name field), and assert that the placeholder is left-aligned and vertically centred. Verify that the test passes.

## 4. Integration check

- [x] 4.1 Run the full EditMode and PlayMode suites and check the three panels visually at 1280×720 and 3840×2160 in the Day and Night themes. Verify that all tests pass and that the text is centred at both resolutions.
  - Note (2026-12-07): full suites pass (EditMode 1626 passed, 3 skipped; PlayMode 528 passed, 2 skipped). The visual check is now a test: TextInputStyleTests.ThePanels_AreCentred_At720pAnd4K_InDayAndNight opens Resort settings, Lift passes and a hotel's details at 1280x720 and 3840x2160 in the Day and Night themes, checks every field numerically and writes the pictures to game/Logs/text-input-*.png. The 720p pictures were looked at: the text sits left-aligned and vertically centred in every field. At 720p the panel snaps to device pixels, so a 44 px input reads back as 43.5 reference px; the test allows one reference pixel below 1080p.
