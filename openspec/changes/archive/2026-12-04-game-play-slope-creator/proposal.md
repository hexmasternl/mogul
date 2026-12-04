# Proposal

> GitHub issue: [#23 [Game] - Slope creator: draw slopes between lift zones](https://github.com/hexmasternl/mogul/issues/23)

## Why

The player can build lifts, accommodation and services, and flatten ground, but cannot make a single piste. Without slopes the lifts lead nowhere and the coming visitor simulation (#24) has no way down the mountain. Slope drawing is MVP item 4 (game plan §7, §15), and `docs/slopes.md` already describes the slope as start zone → path → end zone with a difficulty set by its steepest section. This change builds the first version of that slope creator and the slope network it produces.

## What Changes

- Add a **Draw slope** option to the build menu's Slopes tool (the terrain editor), next to Flatten surface. Draw slope is selected when the tool opens.
- **Start zone**: a round zone placed by click or tap, 40–160 m across (default 60 m), resized with the mouse wheel or Smaller/Larger buttons. A start zone that contains a lift's top-station exit connects to that lift. Starting inside an existing zone joins it.
- **End zone**: placed and resized the same way. An end zone that contains a lift's base-station entrance connects to that lift's queue.
- **Preview**: after the end zone is placed, a **white strip** runs from start to end with a translucent **blue "not finished" mask** and a **blue centre line**. Dragging the line bends the slope; dragging a bend point moves it. One width per slope (15–80 m, default 30 m) with Narrower/Wider buttons, and Undo.
- **Difficulty and validity**: the preview shows the slope's colour (green/blue/red/black) from its steepest 30 m stretch, with the colour name and the place of the steepest section. Uphill stretches, stretches over 38°, buildings, lift stations or towers, a tow lift's track and the play-area edge make the slope invalid, with a text reason.
- **Cost panel** in the step bar at the bottom: total price and its parts (slope length, trees and rocks cleared, ground smoothed), updated live. Prices come from the `game-play-economy` price list plus a new price per metre of slope.
- **Confirm** charges the shown price, removes trees and rocks inside the outline, smooths bumpy ground inside the outline slightly (only where needed), and builds the slope at once. The amount spent rises in red from the slope's centre and fades out over 2 seconds. **Cancel** changes nothing.
- **Slope network**: built slopes and their zones are kept in the simulation as nodes (zones) and edges (slopes), with their lift connections, drawn on the terrain as finished slopes, and saved and loaded with the game.

## Capabilities

### New Capabilities
- `slope-creator`: the Draw slope tool: zones, centre line and width editing, preview look, validity and difficulty feedback, cost panel, Confirm and Cancel, the floating spent amount, and mouse, touch and keyboard input.
- `slope-network`: what a built slope is: its zones, path, width and difficulty colour, how zones connect to lifts and to each other, how the ground and cover change when it is built, how it is drawn, and how it is saved.

### Modified Capabilities
- `terrain-editor`: the Slopes tool's options bar now offers Draw slope as well as Flatten surface, and opens with Draw slope selected.

## Assumptions & open questions

Carried over from the issue triage:

- **Assumption:** the slope creator is a second option of the existing Slopes tool (terrain editor), not a new build-menu entry.
- **Assumption:** zone size 40–160 m (default 60 m, 10 m steps); slope width 15–80 m (default 30 m), one width per slope. Numbers follow `docs/slopes.md` §4–5.
- **Assumption:** "smoothened slightly" means removing local bumps inside the outline with a capped height change per point; it never regrades the slope's overall steepness, so the colour shown before Confirm stays valid after it.
- **Assumption:** the slope is built at once and opens straight away; construction time and the snow base needed to open come later.
- **Assumption:** prices use the `game-play-economy` price list (per tree, per rock, per m² reshaped, per m³ moved) plus a new price per metre of slope for preparation and markers.
- **Assumption:** the floating red amount is a slope feature for now; other tools may reuse it later.
- **Assumption:** a slope may pass under a chair lift's cables, but not over its towers or stations, and never across a tow lift's track.
- **Assumption:** an end zone with no lift is allowed, with a "dead end" warning in the panel (visitors' routing is #24).
- **Open question:** the blue "not finished" mask and line share a colour family with the blue difficulty. The design keeps the issue's blue but always labels the difficulty by name; should the planning colour change?
- **Open question:** should the floating spent amount become a rule for every build tool?

## Impact

- **Simulation** (`Mogul.Simulation`): new slope model (zones, path, segments, colour), slope planning and validity checks, the network registry with lift connections, a slope quote in the cost calculator, smoothing in the terrain editing code, save snapshot entries and a save version bump.
- **Tools** (`Mogul.Tools`): a Draw slope option in the terrain editor with its own step flow; the editor's options bar gets two entries.
- **Presentation**: the slope preview strip, mask and centre line, zone rings, finished slope rendering on the terrain, and the floating spent amount.
- **UI**: slope step bar content (zone size, width, undo, cost parts, difficulty, warnings).
- **Depends on** `game-play-economy` (price list, quotes, ledger, affordability rule). If it is not applied yet when this change is applied, it is applied first.
- **Used by** #24 visitor spawning, which routes visitors over the slope network.
