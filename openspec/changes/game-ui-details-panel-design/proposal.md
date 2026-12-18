# Proposal

> GitHub issue: [#149 Details panels don't match the design system: too tall, dark body, large sparse type](https://github.com/hexmasternl/mogul/issues/149)

## Why

The details panel is how the player reads every lift, building, slope and visitor, but in the game it doesn't look like the design system's panel. It always stretches from the top HUD row to the Build button, even for five facts. Its body reads as dark. Every read-only fact row is a 16px row with a 44px minimum height plus a margin, so the panels are long, sparse and cover much of the mountain. The design system has only one details panel sketch (*Dorfbahn*) and no component description, so each new details content drifted further from it.

## What Changes

- **Design system:** document the details panel as a component in `design-system/mogul-design.md` (anatomy, tokens, type, spacing, sizing and anchoring), and add at least four more examples in the existing *Dorfbahn* design to `showcase.html`: a building with facts and actions, a slope, a visitor, a panel with growing blocks (upgrades, certificates), and a panel at its maximum height that scrolls. Update the design system artifact to match.
- **Content-height panel:** the details panel takes its height from its content, up to a maximum (the free space between the top HUD row and the bottom bar). Past that, only its body scrolls; the title bar and the confirm strip stay visible. It never stretches to fill the screen.
- **Colours:** `dusk` title bar with a `gold` `h2` title, `surface-200` body with `ink` text, from tokens only, in Day and Night themes. The override that makes the body dark today is removed.
- **Compact fact rows:** read-only key/value rows use 14px `ink-muted` keys, 600-weight values aligned right, `space-1` between rows and no 44px minimum height. Section headers use `h3` in `heading`. Groups are `space-4` apart.
- **Hit targets stay:** buttons, switches, steppers, swatches, fields and the close button keep their 44 × 44 reference-pixel hit target. Only read-only rows lose it.
- **Other panels with the same look:** `LiftPassesPanel`, `StaffPanel` and `MilestonesPanel` reuse the details row classes and follow the same compact rows. The Milestones panel keeps its own anchoring; its "every row 44 px" rule becomes "every control 44 px".

Out of scope: which facts each panel shows, new actions, moving the panel to another edge, and other screens (Finance, Research, Statistics). This is polish of MVP UI (game plan §15), not new scope.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `object-details-panel`: *Details panel layout* applies the 44 px rule to controls, not read-only rows; new requirements *Details panel height follows content* (content height up to a maximum, body scrolls past it) and *Details panel look* (token colours, compact fact rows).
- `structure-details`: *Panel works by touch alone* says explicitly that read-only fact rows are text, not controls, and need no hit target.
- `milestones-panel`: *Panel layout and input* asks for 44 × 44 on every control instead of every row.

## Impact

- Design system: `design-system/mogul-design.md`, `design-system/showcase.html` (and `showcase.pdf` if it is regenerated), the design system artifact.
- Game UI: `game/Assets/Mogul/UI/Details/DetailsPanel.uss`, `DetailsPanel.uxml`, `DetailsPanel.cs` (`Layout()` stops setting `bottom` and sets a maximum height), `DetailsRows.cs`, every `*DetailsContent.cs` and `*Block.cs`; `UI/Hud/LiftPassesPanel.*`, `StaffPanel.*`, `MilestonesPanel.*`.
- Tests: `game/Assets/Tests/PlayMode.Tests/DetailsPanelTests.cs` gains sizing tests; existing details and HUD PlayMode tests must keep passing at every UI scale.
- No simulation, save-game or data changes.

## Assumptions & open questions

Carried over from the issue triage:

- **Assumption:** "a very light blue body" refers to the Day theme. In the Night theme the body keeps the Night value of `surface-200` (`#12263f`) as the token table says; the rule is "use the tokens", not "always light".
- **Assumption:** the maximum height is the free space the panel has today (below the top HUD row and the notification line, above the Build button and the debug stack). The panel stays anchored at the top of that space and grows downward.
- **Assumption:** the cause of the dark body is not known from the issue alone. The shared `.panel` styles in `mogul-base.uss` already use `surface-200`, so the implementer finds the override (ScrollView default style, a per-panel rule, or the theme) and removes it rather than adding another override.
- **Assumption:** the Milestones panel keeps its left anchoring and its full-height layout; only its rows and type follow the compact rules.
- **Assumption:** updating the design system artifact on claude.ai is part of the design-system task; the repository files are the source of truth.
- **Open question:** should the maximum height be capped further (for example 70 % of the free space) so part of the mountain always stays visible on small screens? This proposal uses the full free space.
