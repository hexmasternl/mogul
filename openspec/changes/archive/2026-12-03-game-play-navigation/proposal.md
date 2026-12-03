# Proposal

## Why

The Game scene shows the base map from one fixed overview camera, 300 m south of the map and far above the valley. The player cannot move, zoom or turn, so nothing can be built or inspected. The game should also open close to the foot of the mountain, where the first drag lift goes, and show only a small part of the mountain at first. More of it is revealed as the resort grows (game plan §5 and §12). Every MVP feature after this needs a camera the player controls: the drag-lift build flow, piste drawing and selecting objects all assume the player can go to a spot and look at it. MVP item 2 in the game plan is touch-compatible camera controls.

## What Changes

- An **interactive camera rig** replaces the fixed overview camera in the Game scene. It looks at a **focus point** on the ground and orbits around it at a chosen **heading** (rotation), **pitch** (tilt) and **distance** (zoom).
- **Pan**: left-drag with the mouse, or one-finger drag on touch, moves the focus point across the ground so that the ground under the cursor follows it. WASD and the arrow keys also pan. A short click or tap with no drag still counts as a click, so later selection and placement keep working.
- **Zoom**: the scroll wheel and two-finger pinch zoom towards the point under the cursor or between the fingers. On-screen **+ / −** buttons zoom towards the centre of the screen.
- **Rotate**: right-drag or middle-drag, two-finger twist, Q / E, and on-screen **rotate left / right** buttons turn the view around the focus point. An on-screen **compass** button shows north and turns the view back to north when tapped.
- **Tilt**: two-finger vertical drag, Ctrl + right-drag, R / F, and on-screen **tilt** buttons change the pitch. The pitch stays within limits, and it can follow the zoom: the view gets flatter as the player zooms in.
- **Limits**: the minimum and maximum zoom distance and the pitch range are set in one tunable settings asset. The camera always stays a set height above the terrain and never goes into it.
- **A start view**: a new game opens at a start view (focus point, heading, pitch, distance) near the base of the mountain and much closer in than today's overview. It is stored in the same settings asset. The values are placeholders until the player has found good ones with the camera read-out.
- **A visible play area**: the focus point is kept inside the **play area**, which is the part of the map that has been revealed. A new game reveals only a small start area around the apron and the valley. The play area is made of named areas that can be revealed one at a time. Revealing an area lets the camera move over it straight away. The area shapes and the order they are revealed in are placeholders in a settings asset.
- **A camera read-out for development**: in the editor and development builds, a toggle opens a panel. It shows the focus point (map x / z and altitude), the camera position, heading, pitch, distance and zoom level (0–100 %), and updates live. It has buttons to **copy the view** as text that can be pasted into the settings, to **ignore limits** so the player can look anywhere while searching for good values, and to **reveal the next area** so expanding the play area can be tested. Release builds do not include it.
- All the on-screen camera controls are ≥ 44 × 44 px, edge-anchored, collapsible and reachable by click and by tap. No camera action needs right-click, hover or a keyboard.

Out of scope: the rules for when an area is revealed (milestones, buying land), how locked ground looks (fog or greyed out) and a locked-areas overlay, "Show me" camera jumps, following a skier, saving the camera view in a save game, edge-of-screen scrolling, camera settings in the Settings panel (sensitivity, inverted axes), and gamepad input.

## Capabilities

### New Capabilities

- `camera-navigation`: how the player moves the game camera: pan, zoom, rotate and tilt with mouse, keyboard, touch gestures and on-screen controls, the zoom and pitch limits, staying above the terrain, the start view of a new game and the development camera read-out.
- `play-area-bounds`: the revealed part of the map. That means the named areas it is made of, the small start area a new game reveals, how revealing another area grows it, and how it confines the camera. Later area unlocks, build tools and the locked-areas overlay use the same play area.

### Modified Capabilities

None. There are no accepted specs yet. The in-flight change `game-play-scene` defines `base-terrain`, whose requirement "The Game scene shows the base map" describes a fixed overview at the start of a game. Its own design says the camera-rig change replaces that camera. When both changes are archived, that requirement should be read as satisfied by the start view; the frame-budget profiling of that change keeps using the overview pose (see design).

## Impact

- **Depends on** `game-engine-scaffolding` (Input System, Cinemachine, the Game scene, `Mogul.UI`) and `game-play-scene` (the base map, `MapAltitude`, `BaseMapLoader`, the terrain height query). It shares the Game HUD with `game-player-hud`. The camera controls sit in the bottom-right corner, above the debug toggles, and stay clear of the Build button (bottom centre) and the Main menu button (bottom left).
- **Code:** `Mogul.Simulation` gets the play area (named areas as polygons in map metres, which ones are revealed, and the point-in-area and nearest-point maths), with no UnityEngine types. `Mogul.Presentation/Camera` gets the camera rig state and its limit maths (pure, edit-mode testable), the rig behaviour that drives a Cinemachine camera, the input handling (Input System actions plus Enhanced Touch gestures) and the camera settings asset. `Mogul.UI` gets the on-screen camera controls and the development camera read-out. `Mogul.Editor` updates `GameSceneSetup` to build the rig instead of the fixed camera.
- **Input:** a `Camera` action map is added to the project's input actions, as `docs/engine.md` §9 plans.
- **Assets:** a `CameraSettings` asset (limits, start view, speeds) and a `PlayAreaSettings` asset (areas and their reveal order), plus icons for the camera buttons (rotate, zoom, tilt, compass), drawn to the design system's 2 px / 24 px icon rule.
- **Performance:** moving the camera rebuilds the tree draw lists (`TerrainTreeRenderer`) every frame while it moves. The start view is much closer in than the overview, so it must stay within the 4 ms terrain budget in `docs/engine.md` §10, and is profiled the same way.
- **Docs:** `docs/engine.md` §9 is updated with the bindings as built and with where the camera and play-area settings live.
- **Tests:** edit-mode tests for the rig maths (limits, terrain clearance, zoom-to-point, pan that keeps the ground under the cursor) and the play-area maths (confinement, revealing). Play-mode tests check the start view, the on-screen buttons, scroll and keyboard input through the Input System test fixture, simulated touch gestures, and that the read-out is absent from release builds.
