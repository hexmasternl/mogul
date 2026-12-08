# Proposal

> GitHub issue: [#31 Vertically centre text in all text input boxes (shared input style)](https://github.com/hexmasternl/mogul/issues/31)

## Why

Text in Mogul's text input boxes sits at the top of the 44 px box instead of in the middle. The resort name field in Resort settings shows it most clearly. That looks unfinished. Each panel styles its own `TextField`, so a fix in one panel would not reach the others, or the fields added later.

## What Changes

- Add one **shared text input style** to the Mogul theme that every `TextField` picks up automatically. It covers the 44 px hit-target height, padding, border, radius, colours, the 3 px `brand` focus border, and the text alignment: **left horizontally, centred vertically**, for typed text and placeholder text, idle and focused.
- Make sure the text stays centred when the border goes from 1 px to 3 px on focus (no visible jump).
- Remove the duplicated input rules from the Resort settings and Lift passes panels. Have the accommodation nightly price field use the shared style instead of inline sizing only. Panels keep only layout rules such as width and margins.
- The lift pass price fields, right-aligned today, become left-aligned like every other input (see open questions).

Out of scope: multi-line text areas, changes to what fields accept (length limits, number clamping), and a restyle of inputs to the design system's `radius-sm` corners and `ink-muted` borders.

## Capabilities

### New Capabilities

- `text-input-style`: how every single-line text input in the game UI looks: hit-target height, text alignment, placeholder alignment and focus state, applied to all text inputs without per-panel styling.

### Modified Capabilities

None. `resort-identity`, `lift-pass-pricing` and `accommodation-options` keep their requirements. They gain the look from `text-input-style` without any change to what their fields do.

## Impact

- `game/Assets/Mogul/UI/Styles/mogul-base.uss`: new shared text input rules (the theme `MogulTheme.tss` already imports this file).
- `game/Assets/Mogul/UI/Hud/ResortSettingsPanel.uss`, `game/Assets/Mogul/UI/Hud/LiftPassesPanel.uss`: input rules removed, layout rules kept.
- `game/Assets/Mogul/UI/Details/AccommodationDetailsContent.cs`: inline `minHeight` dropped in favour of the shared style.
- `game/Assets/Tests/PlayMode.Tests/`: a new play-mode test for alignment, height and focus on every current text input.
- No simulation, save-file or gameplay changes.

## Assumptions & open questions

- **Assumption:** the lift pass price fields become left-aligned, as the issue asks for all text inputs. *Open question:* should numeric fields stay right-aligned (a numeric modifier class would allow that later)?
- **Assumption:** the shared style keeps today's look (border `line`, `radius-md`, 16 px text). This change fixes alignment and removes duplication only. *Open question:* should inputs move to the design system's `radius-sm` and `ink-muted` border in a follow-up?
- **Assumption:** the root cause is that `MogulTheme.tss` does not import Unity's default runtime theme, so the `TextField`'s inner text element gets no default layout and sits at the top of the input. The fix therefore styles the inner parts as well as the outer input. The implementer should confirm this in the UI Toolkit debugger (see design.md).
- **Assumption:** the shared rules go in `mogul-base.uss` rather than in a new stylesheet.
