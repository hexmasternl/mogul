# Design

## Context

See proposal.md, Why. Current state:

- `UI/Styles/MogulTheme.tss` imports only `mogul-tokens.uss` and `mogul-base.uss`. It deliberately does **not** import Unity's default runtime theme (`mogul-base.uss` already compensates for one effect of that by stretching the UIDocument root itself).
- A UI Toolkit `TextField` is built from nested parts: the field (`.unity-text-field` / `.unity-base-field`), its input (`.unity-base-text-field__input` / `.unity-text-field__input`), and inside it the text-input container and the inner text element (`.unity-text-element--inner-input-field-component`). The default theme lays these parts out. Without it they get no layout: the inner text element is only one line tall and sits at the top of the 44 px input.
- `ResortSettingsPanel.uss` already sets `-unity-text-align: middle-left` on the input, and the text still sits at the top. So alignment on the outer input alone is not enough: the inner parts need to fill the input height (or the input needs to centre its content).
- `LiftPassesPanel.uss` has an almost identical block (`middle-right`). `AccommodationDetailsContent.cs` sets only `width` and `minHeight` inline and has no USS for the field.

## Goals / Non-Goals

**Goals:**
- One rule set, in the theme, that styles every `TextField` input and its inner parts.
- No text movement between the 1 px idle and the 3 px focus border.

**Non-Goals:**
- Importing Unity's default runtime theme (it would restyle every control and clash with the Mogul look).
- A general form-control library (dropdowns, sliders, toggles).

## Decisions

1. **Type selectors on Unity's built-in classes, in `mogul-base.uss`.** Style `.unity-text-field > .unity-base-text-field__input` (and the `.unity-text-field__input` alias) plus the inner text element, rather than adding a `mogul-text-input` class to each field. Every `TextField`, including ones built in code and future ones, gets the style with no opt-in, which is what the issue asks for. *Alternative:* an opt-in class like `mogul-button`. Rejected because a forgotten class brings the bug back.
2. **Centre by layout, not just by text alignment.** The input becomes a flex container that centres its content vertically (`justify-content: center` for a column, or `align-items: center` for a row, whichever matches the input's flex direction). The inner text element (and the text-input container, if present) gets `-unity-text-align: middle-left` and no extra margin or padding. `-unity-text-align` is inherited, so the placeholder text, which is drawn by the same inner text element, follows. The implementer confirms the actual hierarchy in the UI Toolkit debugger first and records it as a comment above the rules.
3. **No jump on focus: keep the outer box constant.** The focus state changes border width from 1 px to 3 px. To keep the content box (and the text) still, the focused state reduces padding by the same 2 px on every side (`padding` in the focus rule = idle padding − 2 px). Height stays fixed at `--size-hit-target` by using `height` together with `min-height`. *Alternative:* draw the focus ring with an outline. Rejected because UI Toolkit has no `outline` property.
4. **Panels keep layout only.** `.resort-settings__field` and `.lift-passes__price` keep width and margin. Their `> .unity-*-text-field__input` blocks are deleted. `AccommodationDetailsContent` keeps `style.width = 72` and drops `style.minHeight = 44`.
5. **Today's look stays.** Same tokens as now (`--color-line` border, `--radius-md`, `--color-surface-100` fill, `--color-ink` text, 16 px, `--color-brand` focus), so the only visible change is alignment (and lift pass prices moving to the left).

## Risks / Trade-offs

- [Unity's internal class names change between versions] → Match both `.unity-base-text-field__input` and `.unity-text-field__input`. The play-mode test checks resolved layout (text element centred inside the input), not class names, so a rename fails the test instead of passing silently.
- [Global type selectors also hit `TextField`s inside debug panels (`CameraDebugPanel`, `HudDebugPanel`, `SnowDebugPanel`)] → Acceptable and arguably wanted. Check that these panels still look right.
- [USS specificity: a panel rule could override the shared one by accident] → Panel rules no longer target the input part at all.
- [Left-aligned prices read less well in a column of numbers] → Recorded as an open question in the proposal. A numeric modifier can be added later without changing this design.

## Open Questions

- The exact inner element names for Unity 6.6's `TextField` are confirmed during implementation (task 1.1). This doesn't change the approach.
