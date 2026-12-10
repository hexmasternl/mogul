# Proposal

> GitHub issue: [#59 [Game] - Map overlays: steepness, snow depth, guest density, queue times, locked areas](https://github.com/hexmasternl/mogul/issues/59)

## Why

The player can't see the data that should shape the resort. Steepness is only visible in a 1.2 km square while the slope creator is open, snow depth is two numbers in the weather pill, crowding and queues are only visible by zooming in on visitors, and nothing shows which land is still locked. Game plan §14 lists overlays "you can toggle with buttons (not hover): slope steepness, snow depth, guest density, queue times, locked areas", and `docs/slopes.md` §7, `docs/lifts.md` §10, `docs/visitors.md` and `docs/weather.md` §9 each point to one of them. Several open changes (#36 area unlocks, #40 lift queues, #42 snowmaking, #43 weather, #44 avalanche danger) leave their overlay to this change.

## What Changes

- **Overlay control:** an Overlays button in the bottom-left corner of the HUD unfolds a column of overlay buttons (Steepness, Snow depth, Guest density, Queue times, Locked areas). Exactly zero or one overlay is on; turning one on turns the other off, tapping the active one turns it off. The Overlays button shows the active overlay's icon while folded.
- **Legend:** a collapsible panel on the left edge with the overlay's title, each band as swatch + label + numbers, and a close button.
- **Steepness overlay:** the play area tinted by the piste colour a slope there would get (green ≤ 12°, blue ≤ 20°, red ≤ 28°, black above) with ground over 38° marked as too steep. It replaces the slope creator's local tint: drawing a slope switches to it and restores the previous overlay afterwards.
- **Snow depth overlay:** ground shaded in depth bands (< 30, 30–60, 60–100, 100–150, ≥ 150 cm) from the natural depth by height, plus a snow-base label on each built slope, with thin slopes (< 30 cm) marked.
- **Guest density overlay:** a smoothed heat map of visitors on the ground on a 25 m grid, refreshed at least twice a second.
- **Queue times overlay:** a tappable label at every lift's base station with its wait or "Stopped", by band with an icon; tapping opens the lift's details panel. It reads #40's wait and is hidden until #40 has landed.
- **Locked areas overlay:** unrevealed areas greyed and hatched with their name, the play-area edge outlined; with #36, the area on offer marked "For sale" and tappable to open the expansion panel.
- **Framework:** an `IMapOverlay` registry so later overlays (avalanche danger from #44, weather overlays) plug in as extra buttons.
- **Docs:** `docs/slopes.md` §7, `docs/lifts.md` §10 and the game plan §14 line get a pointer to the overlay spec.

Out of scope: avalanche, snow surface, wind and visibility overlays; effective piste colour and per-segment crowding overlays; a 2D minimap; saving the active overlay; per-overlay keyboard shortcuts. Steepness and locked areas support MVP items 4 and 8 (game plan §15); the other three go beyond the MVP but are listed in §14 and were asked for.

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** the control sits bottom-left as a vertical column (the issue said "a row"), because every other corner and the bottom centre are taken; a column at the edge fits 4:3 windows without hitting the Build row.
- **Assumption:** the active overlay is a view setting, not saved; a loaded game starts with none.
- **Assumption:** the queue-time overlay reads `LiftQueueStats` from #40, is hidden until #40 lands, and shows every lift including waits under 5 min (answering #40's open question about small waits on demand).
- **Assumption:** natural snow depth at a height is interpolated linearly between the Valley depth at village height and the Top depth, clamped, as #42 defines; the source is whatever feeds the weather pill (placeholder now, #43 later).
- **Assumption:** a slope's label shows #42's snow base when it exists, otherwise the natural depth at the slope's lowest point.
- **Assumption:** guest density counts visitors on the ground (skiing, walking, queueing) on a 25 m grid; riders and visitors inside buildings are not counted.
- **Assumption:** "For sale" and opening the expansion panel from the locked-areas overlay appear only once #36 has landed.
- **Open:** should #44's avalanche overlay become a sixth button here once both land? This change provides the registry but does not add it.
- **Open:** should some overlays (guest density, queue times) be hidden in the off-season build phase, when they would be empty?

## Capabilities

### New Capabilities

- `map-overlays`: the overlay control and legend, the one-at-a-time rule, the five overlays (steepness, snow depth, guest density, queue times, locked areas), live updating, theming and the performance budget.

### Modified Capabilities

- `slope-creator`: "Steepness overlay while drawing" uses the map steepness overlay and restores the player's previous overlay when drawing ends.

## Impact

- **Presentation:** new `Presentation/Overlays` (overlay registry, terrain tint renderer shared by steepness, snow depth, density and locked areas, world-anchored labels). `SteepnessOverlayView` is replaced by the shared steepness overlay; `DrawSlopeOption` asks the overlay service instead of owning a view.
- **Simulation:** a read-only `GuestDensityGrid` over visitor positions in `Simulation/Visitors`; a `SnowDepthAtHeight` helper in `Simulation/Snow` (shared with #42 if it lands first). No save-format change.
- **UI:** `UI/Hud` gains the Overlays button, column and legend (UXML/USS from design tokens); queue labels reuse the lift selection path.
- **Docs:** `docs/slopes.md` §7, `docs/lifts.md` §10, `docs/game-plan.md` §14.
- **Related issues:** #36 area unlocks, #40 lift queues, #42 snowmaking, #43 weather, #44 avalanche danger.
