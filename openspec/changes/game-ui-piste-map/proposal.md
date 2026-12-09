# Proposal

> GitHub issue: [#93 [Game] - Piste map: an auto-generated resort trail map](https://github.com/hexmasternl/mogul/issues/93)

## Why

The 3D camera is the only way to see the resort. Once a resort has a dozen lifts and slopes over several areas, the player can no longer read at a glance which lift serves which slope, which ones are closed, or where the queues are. Real resorts solve this with a piste map, and the game's own design already assumes one: `docs/simulator.md` §4 and `docs/emergency-services.md` §4 say "the piste map shows both colours" of a mogulled slope, and the long-term goal in game plan §1 and §13 (a connected area over several mountains and villages) needs an overview that the free camera of §14 doesn't give.

## What Changes

- **Piste map panel (new):** a **Piste map** entry in the Resort menu (and an optional `M` shortcut) opens a full-screen piste map drawn from the live resort: a stylised oblique view of the terrain seen from the valley, with every lift as a line between its stations, every slope as a line in its difficulty colour with a number badge, buildings as category icons, the village and the resort name. Locked areas are greyed out.
- **Moving around the map:** drag or one-finger drag to pan, scroll or pinch to zoom, on-screen **+**, **−** and **Fit** buttons. No rotation.
- **Selecting on the map:** tapping or clicking a lift, slope or building shows a small info card (name, kind, colour, status, wait) with **Show in world**, which closes the map, moves the camera to the item and selects it so its details panel opens. Where several items lie under the finger, a short "Which one?" list appears.
- **Layers:** toggle buttons for **Names**, **Status** (open/closed; on by default), **Queue times** and **Grooming**. Closed lifts and slopes are drawn dashed with a closed icon, never by colour alone. Grooming stays hidden until the grooming service exists.
- **Live updates:** building, demolishing or editing a lift, slope or building redraws the map while it is open; status and queue layers refresh at least once a second.
- **Legend:** a collapsible legend explains slope colours, line styles and icons.
- **Export:** **Save image** writes the whole revealed resort as a PNG (with title, date and legend) to the player's screenshots folder and raises a notification with its file name.

Out of scope: using the map as loading-screen art (there is no loading screen yet), rotating the map, hand-painted art, editing or building on the map, a minimap in the HUD, slope naming, heli-ski routes and walkways. This feature goes beyond the MVP (game plan §15); it is not in §14 either and is proposed as a post-MVP UI addition.

## Assumptions & open questions

Carried over from the issue triage:

- **Assumption:** the map is a full-screen panel opened from the Resort menu ("Resort menu ▸ Piste map" in the issue), not a HUD minimap. Escape or the close button closes it.
- **Assumption:** "painted-style" means a stylised render of the real terrain (hillshade, snow, forest, rock and the village) from one fixed oblique angle looking up the mountain from the valley, not hand-painted art.
- **Assumption:** the game keeps running while the map is open, so the status and queue layers are live; the time controls still work.
- **Assumption:** slopes have no names yet; the map uses "Slope <id>" (as `game-play-avalanche-control` does) and shows the number in a badge shaped by colour (circle green, square blue, diamond red, double diamond black), so colour is never the only signal.
- **Assumption:** "open" means the resort is open and the item is usable: a lift is closed while the resort is closed, while it is broken down, closed for safety or being serviced, or closed by the player once `game-play-avalanche-control` lands; a slope is closed while the resort is closed or once it can be closed by the player.
- **Assumption:** the queue layer reads the wait from `lift-queues` (minutes, or "Stopped").
- **Assumption:** the grooming layer appears only when the grooming service exists (`docs/emergency-services.md` §4); until then its button is hidden.
- **Assumption:** the export covers the whole revealed resort (not the current zoom) at 3840×2160 with the layers that are switched on, saved as `<slug>-piste-map-<yyyyMMdd-HHmm>.png` in a `Screenshots` folder next to the saves.
- **Open:** should the exported or last-generated map be shown as the loading-screen or save-slot image once those exist? Left to a later change (and to #84 photo mode, which also saves images).
- **Open:** should the slope badge follow the European colours only, or should a later setting offer North-American symbols?
- **Open:** should the map show the effective ("currently skis as red") colour of mogulled slopes once grooming lands, as `docs/simulator.md` §4 describes? This change draws the built colour and leaves the effective colour to the grooming change.

## Capabilities

### New Capabilities

- `piste-map`: the piste map panel and its Resort menu entry; what it draws (terrain, lifts, slopes, buildings, village, locked areas); panning and zooming; selecting items and Show in world; the Names, Status, Queue times and Grooming layers; the legend; live updates; PNG export; touch, keyboard and theme rules.

### Modified Capabilities

None. The Resort menu gains an entry the way `resort-menu` already allows ("later entries plug into the same menu").

## Impact

- **Presentation:** a new `Presentation/PisteMap` that renders the terrain backdrop once with an orthographic oblique camera into a render texture (re-rendered when terrain, areas or buildings change) and projects world points to map space.
- **UI:** a new `UI/Game/PisteMap` panel (UXML/USS from design tokens) with a vector layer drawn with `Painter2D` for lifts, slopes, badges, icons and labels; hit testing; info card; layer toggles; legend; Resort menu entry in `GameSceneController`.
- **Simulation (read-only):** a `PisteMapModel` built from `SlopeNetwork`, the lift systems, building placements, `PlayArea` and lift status/queue stats; no new saved state and no save-format change.
- **Platform:** writing a PNG to `<persistentData>/Screenshots`; a notification through `player-notifications`.
- **Related:** #59 `game-ui-map-overlays` (shares the colour and icon vocabulary, not the code path), `game-play-avalanche-control` (closures and slope names), `game-play-area-unlocks` (locked areas), #84 photo mode (image export), grooming (future).
