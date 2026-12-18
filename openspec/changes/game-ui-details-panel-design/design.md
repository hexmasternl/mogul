# Design

## Context

The details panel (`game/Assets/Mogul/UI/Details/`) hosts one `IDetailsContent` at a time in a `ScrollView` body, under a title bar with a close button and above a confirm strip. Facts are built by `DetailsRows.Row` (16px `body` key and value, `.details-panel__row` with `min-height: var(--size-hit-target)` and a `space-1` margin). `DetailsPanel.Layout()` runs every frame and sets the frame's `top`, `bottom`, `right` and `width` so it sits below the HUD pills and the notification line, above the Build button and debug stack, and left of the camera controls. Because both `top` and `bottom` are set, the panel is always as tall as that free space. `StaffPanel.uss` and `LiftPassesPanel` reuse the details classes; `MilestonesPanel` has its own sheet with 44px rows.

The design system's only reference is the *Dorfbahn* sketch in `design-system/showcase.html` (`.panel`, `.bar`, `.in`, `.kv`, `h4`, `.btns`): `dusk` bar with a 26/30 `gold` display title, `surface-200` body with `space-4` padding and `space-4` between groups, `.kv` as a two-column grid with 14px `ink-muted` keys, 600-weight tabular values aligned right and a `space-1` row gap, `h4` group headers in display 20/24 `heading`.

## Goals / Non-Goals

**Goals:**
- One documented details panel component in the design system, with enough examples to cover every kind of content the game has.
- Game panels that match it: content height up to a maximum, the token colours, compact fact rows, 44px controls.

**Non-Goals:**
- Changing which facts or actions any panel offers.
- Moving the panel, or restyling full-screen panels (Finance, Research, Statistics).

## Decisions

### 1. Design system component section

Add a *Details panel* section to `mogul-design.md` after *Layout and touch* (next to *HUD*), with:

- **Anatomy:** title bar (`dusk`, `h2` title in `gold`, close button 44×44 with `snow` glyph), optional subtitle/status line (`label`, `ink-muted`, for example "Drag lift · open"), fact list, section headers (`h3`, `heading`), status lines (icon + text, never colour alone), blocks (upgrades, certificates, lists), action row (buttons, `space-2` apart, wrapping), inline confirm strip.
- **Tokens and type:** body `surface-200`, text `ink`; keys `label` 14/20 in `ink-muted`; values Barlow 600 16/24 aligned right with tabular figures; captions `caption`.
- **Spacing:** body padding `space-4`; `space-1` between fact rows; `space-4` between groups; `space-2` between buttons.
- **Sizing:** width 340px reference (less on narrow screens); height follows content; maximum height is the free space between the top HUD row and the bottom bar; past that only the body scrolls and the title bar, confirm strip and close button stay put.
- **Anchoring:** right edge, `space-6` inset, top aligned under the top HUD row, clear of the camera controls.
- **Touch:** only controls are 44×44; fact rows are text and are not tappable; nothing on hover.

Add examples to the "In the game" section of `showcase.html`, reusing the existing `.panel`/`.kv` classes: a building (for example a Hotel: guests, rooms, price, revenue, Demolish/Move buttons), a slope (difficulty swatch with its name, length, steepness, condition, groomed/not groomed status line), a visitor (current activity, needs as small bars with text, money), a lift with Upgrades and Certificate blocks, and the same lift clipped at its maximum height with a visible scrollbar. Regenerate `showcase.pdf` if the team keeps it in sync, and update the claude.ai artifact.

### 2. Content-height sizing

`Layout()` keeps computing the free area (top, bottom, right, width) but sets only `top`, `right` and `width`, and sets `style.maxHeight` to `bottom - top` instead of `style.bottom`. In USS, `.details-panel` loses `top: 96px; bottom: 120px` (the code owns position), `.details-panel__panel` and `.details-panel__body` stop growing (`flex-grow: 0`) and the body keeps `flex-shrink: 1` so a `ScrollView` shrinks and scrolls when the frame hits `max-height`. The title bar and confirm strip have `flex-shrink: 0`.

Alternative considered: a fixed maximum (for example 60 % of the screen). Rejected for now because the free space already scales with resolution and UI scale; it is listed as an open question.

### 3. Colours

The `.panel`, `.panel__title-bar` and `.panel__title` rules in `mogul-base.uss` already use the right tokens. The first task is to find why the body reads dark (likely candidates: the Unity runtime theme's `ScrollView`/`unity-scroll-view__content-viewport` background, a rule in a HUD sheet, or the player being in the Night theme) and to fix it at the source. No hard-coded colours; both themes via `mogul-tokens.uss`.

### 4. Compact rows

`DetailsRows.Row` gives keys the `label` class plus `details-panel__key` (`ink-muted`) and values a new semibold body style (`details-panel__value`, Barlow-SemiBold 16px, right aligned). `.details-panel__row` drops `min-height` and uses `margin-bottom: var(--space-1)`. `DetailsRows.Section` uses `h3`. Rows that hold a control (stepper, switch, swatch row, button row) use a separate `details-panel__control-row` class that keeps `min-height: var(--size-hit-target)`, so controls never shrink. Each `*DetailsContent.cs` and `*Block.cs` is checked for inline styles (`style.height`, margins, font sizes) that bypass these classes.

### 5. Panels that share the look

`StaffPanel` and `LiftPassesPanel` pick up the compact rows through the shared classes; their control rows switch to `details-panel__control-row`. `MilestonesPanel` keeps its left anchoring and full-height frame, but its read-only rows use the compact key/value styles and only Claim buttons keep 44px.

## Risks / Trade-offs

- [PlayMode tests that assert 44px on rows or a fixed panel height break] → update them to assert 44px on controls only, and add the sizing tests.
- [A `ScrollView` inside an auto-height parent can collapse to zero or never scroll] → set the body's `flex-shrink: 1` and `min-height: 0`, and test both the short and the overflowing case.
- [Panels resize as live values change (a block appears)] → the top edge stays put and the panel grows downward, so the close button never moves.
- [Smaller text at the smallest UI scale] → keys are 14px reference (the design system's `label` style); captions stay at 13px minimum.

## Assumptions & open questions

- **Assumption:** "a very light blue body" refers to the Day theme; in Night the body is the Night `surface-200`.
- **Assumption:** the maximum height is today's free space; the panel is top-anchored and grows downward.
- **Assumption:** the cause of the dark body is found during implementation and fixed at its source.
- **Assumption:** the Milestones panel keeps its anchoring and full-height layout; only rows and type change.
- **Assumption:** updating the claude.ai design system artifact belongs to the design-system task.
- **Open question:** cap the maximum height further (for example 70 % of the free space) so the mountain stays visible on small screens?
