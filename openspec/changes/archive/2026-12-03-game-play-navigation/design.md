# Design

## Context

See proposal.md for why. What is there today:

- `GameSceneSetup` (**Mogul ▸ Set up Game scene world**) builds the Game scene's `World` with a plain `Main Camera` at `OverviewPosition` (2,048, 250, −300), FOV 60°, near 1 m, far 12 km, pitched down at the summit. Nothing else refers to that pose. `Mogul.Presentation/Camera/` exists but is empty.
- `BaseMapLoader` loads the map at runtime and exposes `Heights` (a `HeightField` with `AltitudeAt(x, z)`) and `WorldY(altitude)`. The world origin is the map's south-west corner. World Y 0 is the valley floor (1,200 m), and +Z is north, uphill.
- `MapRegions`/`BaseMapSettings`: the valley floor runs from z = 0 to about z = 560 (±50 m wobble), the apron to about z = 880, and both stay 300 m inside the east and west edges.
- `TerrainTreeRenderer` rebuilds its draw lists whenever the camera moves more than 0.5 m or turns more than 0.2°.
- `Mogul.UI` may reference `Mogul.Simulation` but not `Mogul.Presentation` (`docs/engine.md` §5). The snow debug controls cross that boundary through `ISnowControls` in `Mogul.Simulation.Snow`. It is a plain interface with a static `Current` that `SnowPresenter` registers itself as. The same pattern is used here.
- Tests are in `Tests/Simulation.Tests` (edit mode) and `Tests/PlayMode.Tests`. There is no edit-mode test assembly for Presentation.
- Cinemachine 6.6.0 and Input System 1.20.1 are installed. The input actions asset is still Unity's default `InputSystem_Actions` (`Player`, `UI` maps).

## Goals / Non-Goals

**Goals:**
- All camera maths (orbit, limits, pan-to-pointer, zoom-to-point, terrain clearance, confinement) is pure C# and covered by edit-mode tests, so the feel can be tuned without play-mode tests breaking.
- Every tunable value lives in an asset that can be edited while the game runs in the editor, because the user does not know the right values yet.
- The play area is a simulation concept. Later the area unlocks, build tools and the locked-areas overlay read it without going through the camera.

**Non-Goals:**
- Persisting the revealed areas or the camera view in a save game. There is no save game format yet, so a new game always starts from the settings.
- Showing locked ground differently, and the reveal rules (proposal, out of scope).
- Per-platform limit presets. There is one settings asset, and a platform override can be added to it later.

## Decisions

### 1. A focus-point orbit rig, with its maths in `Mogul.Simulation.Viewing`

The view is a `CameraView` readonly struct: `float2 Focus` (map x/z, m), `float Heading` (°, 0 = north, clockwise), `float Pitch` (° below the horizon) and `float Distance` (m). The camera position is `focus3 + Distance · (−sin h · cos p, sin p, −cos h · cos p)` turned by the heading, where `focus3` is the focus point at its ground altitude. The camera looks at `focus3`.

`CameraRigMath` (static, pure) holds the operations: `Pan`, `ZoomAbout`, `Orbit`, `Tilt`, `ApplyLimits`, `EffectivePitch` and `ScreenRay` helpers. It uses only `Unity.Mathematics` and gets terrain height through a `Func<float2, float>` delegate. `CameraLimits` holds the minimum and maximum distance, the pitch range, the pitch-follows-zoom curve and the clearance.

*Why Simulation:* it is pure and has no UnityEngine types, so it fits Simulation's reference rules. It is tested in the existing edit-mode suite. `Mogul.UI` also needs `CameraView` for the read-out and the compass.
*Alternative:* put the maths in Presentation and add a Presentation edit-mode test assembly. Rejected: that is a new assembly for one feature, and UI still could not see the types.

### 2. Cinemachine as the camera, the rig writes its pose

The scene gets a `CinemachineBrain` on `Main Camera` and one `CinemachineCamera` ("Game Camera") with no position or rotation control components. `CameraRig` (MonoBehaviour, `Mogul.Presentation.Camera`) owns the current and target `CameraView`. In `LateUpdate` it eases current towards target, applies the limits and clearance, and writes the `CinemachineCamera` transform. Lens: FOV 50°, near 0.5 m, far 12 km.

*Why not `CinemachineOrbitalFollow` + `RotationComposer`:* pan-to-pointer, zoom-to-point and the play-area clamp all need to move the focus and the distance together in one exact step. Driving an orbital follow's target and radius separately with damping on each breaks the "ground stays under the pointer" property. Cinemachine is still used for the Brain, so later "Show me" jumps can blend to another `CinemachineCamera` without changing the rig.

### 3. Smoothing: drag is direct, everything else eases

The target view changes on input. The current view follows with frame-rate-independent exponential easing, `current = lerp(current, target, 1 − exp(−dt / τ))`, with τ = 0.08 s. That comes to rest (< 1 %) within about 0.3 s. Heading eases along the shortest arc. While a drag pan is active, the focus is set on both current and target, so the pointer never lags. Zoom steps multiply the **target** distance, so the result does not depend on the frame rate.

### 4. Pan keeps the grabbed ground point under the pointer

On press, the pointer ray is intersected with the terrain (`HeightField` ray march, 2 m steps, then refined) to get the anchor `A`. During the drag, the ray is intersected with the horizontal plane at `A`'s altitude, giving `P`, and the focus moves by `A − P`. During a drag, the rig freezes the focus altitude at its value when the drag started. Afterwards it eases to the ground altitude under the new focus, so terrain bumps under the focus do not shift the image while dragging. If the ray points above the horizon (or would hit the plane more than 6 km away), the frame's pan is skipped.

The drag threshold is 8 reference px (Input System `pressPoint` is not used for this). Below it the press is passed on as a click. This keeps placement and selection, which use tap/click in later changes, separate from panning.

Keyboard pan moves the target focus by `speed · Distance · dt` along the heading (speed 0.9 screen-depths per second, set in settings).

### 5. Zoom about a point is a scaling around that point

To zoom by factor `k` about the anchor `A` under the pointer: scale the camera position around `A`, so `focus' = A + k · (focus − A)` and `distance' = k · distance`, with `k` clamped so that `distance'` stays within the limits. With an unchanged orientation, `A` keeps its exact screen position. If pitch-follows-zoom changes the pitch, a pan correction step afterwards projects `A` again and moves the focus back under the pointer. One scroll notch gives `k = 0.85` (settings), and pinch gives `k = previous finger spacing / current spacing`. The on-screen zoom buttons use the screen centre, which is the focus point itself.

### 6. Pitch follows zoom as base + offset

The effective pitch is `lerp(PitchAtMin, PitchAtMax, t) + userTiltOffset`, where `t` is the normalised zoom (log scale between the minimum and maximum distance). It is clamped to `[PitchMin, PitchMax]`. Tilting changes only `userTiltOffset`. When the setting is off, the base is constant and tilting changes the pitch directly. Placeholders: the pitch range is 15°–80°, the base is 25° at the minimum distance and 55° at the maximum.

### 7. Terrain clearance by raising the pitch

After the limits are applied, the rig samples the terrain at the camera's x/z and at the midpoint of the camera–focus line. If the camera is less than the clearance (12 m placeholder) above the ground, the rig raises the effective pitch in 0.5° steps (at most 40 iterations) until it is clear, keeping the distance and the focus. The raise eases like everything else. The stored user tilt is not changed, so the view drops back once the obstacle is gone.
*Alternative:* lift the camera straight up. Rejected: the look-at direction would change without the pitch value showing it, and the read-out would lie.

### 8. Input: a `Camera` action map plus a gesture recogniser

A `Camera` action map is added to `InputSystem_Actions`:

| Action | Type | Bindings |
|---|---|---|
| `Point` | Value Vector2 | `<Pointer>/position` |
| `Drag` | Button | `<Mouse>/leftButton` |
| `Orbit` | Button | `<Mouse>/rightButton`, `<Mouse>/middleButton` |
| `TiltModifier` | Button | `<Keyboard>/ctrl` |
| `Zoom` | Value Axis | `<Mouse>/scroll/y` |
| `Move` | Value Vector2 | WASD, arrow keys (2D composite) |
| `Rotate` | Value Axis | Q (−) / E (+) |
| `Tilt` | Value Axis | F (−) / R (+) |

Touch does not go through these actions. `TouchGestures` (plain C#, Presentation) reads `EnhancedTouch.Touch.activeTouches`. With one finger it reports a pan drag through the same path as the mouse drag. With two fingers it reports the centroid motion (pan), the spacing ratio (pinch) and the angle change (twist), all applied together, except when the first 12 px of motion is both fingers moving vertically in the same direction (spacing change < 10 %, twist < 5°). Then the gesture locks to tilt until a finger lifts. Lifting one of two fingers restarts a one-finger pan from the remaining finger without a jump.

*UI blocking:* each press, scroll and touch begin is checked against the UI panels with `IPanel.Pick` on the HUD's panel (via a small `IPointerOverUi` query that `Mogul.UI` registers, in the same `Current` pattern). Input that starts over a picking element is ignored. A drag that has already started keeps going over the UI.

### 9. UI ↔ rig through `ICameraControls`

`Mogul.Simulation.Viewing.ICameraControls` (static `Current`, registered by `CameraRig`) exposes `CameraView View`, the camera position, `float ZoomLevel` (0–1), `void Zoom(float steps)`, `Rotate(float degrees)`, `Tilt(float degrees)`, `ResetHeading()`, `bool IgnoreLimits { get; set; }` and `SetView(CameraView)`. `Mogul.UI` uses only this. Held buttons call the step methods every frame with `dt`-scaled amounts after a 0.3 s first-repeat delay. A single tap gives one step (one zoom notch, 15° rotation, 5° tilt).

### 10. On-screen controls in the HUD

`CameraControlsPanel` (`Mogul.UI.Game`) is built in UXML/USS. It is a vertical strip at the right edge, vertically centred inside the safe area. That keeps it clear of the top-right pills, the bottom-right debug toggles, the bottom-centre Build button and the bottom-left Main menu. From the top: the compass, zoom +, zoom −, rotate ⟲ / ⟳ (side by side), tilt up / down (side by side), and a collapse chevron. Each is a 48 × 48 reference-px `mogul-button` on a `surface-200` panel. Collapsed, only the chevron and the compass stay visible. The compass icon's `rotate` style is set from `−Heading` on each update, written only when it changes by more than 0.5°.

### 11. Play area: polygons in Simulation, settings in an asset

`Mogul.Simulation.Viewing.PlayArea`:
- `PlayAreaDefinition`: a list of `AreaDefinition { string Id; string Name; float2[] Outline; }`, a `StartAreaId` and a `RevealOrder` (list of ids).
- `PlayArea` (one per game): the revealed set, `Contains(float2)`, `ClosestPointInside(float2)`, `Reveal(id)`, `RevealNext()`, `ResetToStart()`, `IReadOnlyCollection<string> Revealed` and `event Action<string> AreaRevealed`. It has a static `Current` too, set by the Game scene for the running game.
- Confinement: `ClosestPointInside` returns the point itself if any revealed outline contains it. Otherwise it returns the nearest point on any revealed outline's edges. The rig confines the **target** focus after every input step. Clamping the proposed position (rather than rejecting the move) is what makes the focus slide along an edge.
- Point-in-polygon uses the even-odd rule. Outlines may be concave. Overlaps between areas are allowed, so no union polygon is built.

`PlayAreaSettingsAsset` (ScriptableObject, Presentation) holds the outlines as a list of points per area and converts them to a `PlayAreaDefinition`. The Game scene's `PlayAreaHost` (MonoBehaviour) creates the `PlayArea` from it when a game starts.

Placeholder areas (map metres, the origin at the south-west corner):

| Order | Id | Outline (rectangle x₁–x₂ × z₁–z₂) |
|---|---|---|
| start | `foot` | 1,448–2,648 × 150–1,050 (1.08 km², 6.4 % of the map) |
| 1 | `lower-slopes` | 1,248–2,848 × 1,050–1,800 |
| 2 | `west-flank` | 600–1,448 × 400–2,200 |
| 3 | `east-flank` | 2,648–3,500 × 400–2,200 |
| 4 | `upper-mountain` | 900–3,200 × 1,800–3,000 |
| 5 | `summit` | 600–3,500 × 3,000–3,900 |

### 12. Camera settings asset and the start view

`CameraSettingsAsset` (ScriptableObject, Presentation, `Content/Settings/CameraSettings.asset`) holds `CameraLimits`, the easing τ, the scroll step, the key speeds, the drag threshold and `StartView`. The rig reads it every frame in the editor, so it can be tuned in Play mode. Placeholder start view: focus (2,048, 700), heading 0°, pitch from pitch-follows-zoom, distance 350 m. Placeholder limits: distance 40–1,800 m.

The **copy format** is one line: `view focus=2048.0,700.0 heading=0.0 pitch=32.5 distance=350.0`. `CameraViewText` (Simulation, pure) formats and parses it with invariant culture. The settings asset's custom inspector (`Mogul.Editor`) has a **Paste start view** button that parses the clipboard into `StartView`. It also has a **Use current view** button, which works in Play mode and copies the live rig view.

### 13. Development read-out

`CameraDebugPanel` (`Mogul.UI.Game`, compiled only with `UNITY_EDITOR || DEVELOPMENT_BUILD`) follows `SnowDebugPanel`: a "Camera (debug)" toggle in the bottom-right debug stack opens a `panel` with labels in `figure` style. It refreshes every 0.2 s of unscaled time and writes a label only when its text changes. It shows: Focus x, z (m) and altitude (m above sea level), Camera x, z and altitude, Heading, Pitch, Distance, Zoom %, and the revealed areas. Buttons: **Copy view** (`GUIUtility.systemCopyBuffer`), **Ignore limits** (toggle), **Reveal next area** and **Reset areas**. Altitudes in the read-out use `MapAltitude` (world Y + 1,200 m).

### 14. Scene setup and the profiler

`GameSceneSetup` replaces the plain camera with the Brain, the `CinemachineCamera`, `CameraRig` and `PlayAreaHost`, and wires in the two settings assets. `OverviewPosition` stays as a constant. `OverviewProfiler` (run with `-mogulProfileOverview`) and **Mogul ▸ Capture overview** turn on Ignore limits and set that pose with `SetView`, so the frame-budget numbers stay comparable with the ones in `game-play-scene`. The start view is profiled too (task 8).

## Risks / Trade-offs

- [The start view is close in, so many trees draw at LOD0 and LOD1 instead of impostors] → Profile the start view against the 4 ms terrain budget. If it is over, raise the start distance or the minimum pitch before touching the tree renderer.
- [`TerrainTreeRenderer` rebuilds its draw lists every frame while the camera moves] → Measure the CPU cost during a continuous pan. If it is over 1 ms, raise its movement thresholds or rebuild every other frame while moving. Its frustum is wider than needed only by the easing.
- [Combined pinch + twist + pan can feel jittery on small screens] → The gesture lock in decision 8 covers tilt. Add dead zones (2° twist, 2 % pinch) in the recogniser before applying them, and tune them on a touch laptop.
- [The left-drag pan conflicts with later drag-to-draw tools (piste drawing)] → Build tools will claim the drag while they are active. The rig exposes `bool PanEnabled`, which tools turn off, and two-finger pan still works on touch. This is noted for the build-tool changes, not built here beyond the flag.
- [The placeholder areas and values are wrong] → That is expected. They live in assets, the read-out and the Ignore limits toggle are for finding them, and no test asserts a specific placeholder number except that the start area is under 25 % and contains the start view.
- [The static `Current` registries leak between play-mode tests] → Clear them in `OnDestroy`, as `ISnowControls` already does, and the existing scene-cleanup between tests covers the rest.

## Migration Plan

The plain `Main Camera` is replaced by running **Mogul ▸ Set up Game scene world** again. Rollback is reverting the change and running the menu again. No saved data exists yet.

## Open Questions

- The final start view, the zoom and pitch limits, the area outlines and the reveal order. The user will find these with the read-out. They only change asset values.
- Whether locked areas should later also stop the camera *position* (not only the focus) from going far outside. This can be added as a limit in `CameraLimits` without changing the approach.

## Implementation Notes

Decisions made while building the change:

- **Namespaces.** The Presentation and Editor camera code lives in `Mogul.Presentation.Viewing` and `Mogul.Editor.Viewing` (the folders stay `Presentation/Camera/` and `Editor/Viewing/`). A namespace ending in `.Camera` would shadow `UnityEngine.Camera` in every other `Mogul.Presentation.*` and `Mogul.Editor.*` file.
- **`CameraView` is a plain `[Serializable]` struct with public fields**, not a readonly struct, so `CameraSettingsAsset.StartView` can store it. Its `Pitch` is the effective pitch on screen (with the clearance raise). The rig keeps the player's tilt as an offset, and `SetView` turns the given pitch back into an offset.
- **Clearance raise (decision 7).** After the 40 fine steps of 0.5° the raise goes on in 2° steps up to 89°. With only 40 steps the raise stops at +20°, and on the slope above the apron the camera then ended 16 m inside the terrain (found by the 3.2 orbit test). The rig raises the pitch at once when the camera would not be clear, and eases the raise back down when it is no longer needed.
- **The build tools' pointer claim.** `Mogul.Tools.BuildPointer.Claimed` now forwards to `CameraInput.PointerClaimed`, because the camera input in Presentation cannot see the Tools assembly. A drag that a build tool claims never pans the camera.
- **Input wrapper.** `InputSystem_Actions` generates `MogulInputActions` (namespace `Mogul.Presentation.Viewing`) into `Presentation/Camera/`. `CameraInput` creates its own instance and enables only the `Camera` map, so the input test fixture and the project-wide actions do not get in each other's way.
- **Zoom about a point and the end of a drag (decisions 4–5).** Zooming scales the camera about the anchor, focus altitude included, so the anchor stays exactly in place. Then `CameraRigMath.Reground` slides the focus along the camera's centre ray onto the ground without moving the camera. The design's pan-correction loop with the ground altitude converged too slowly on slopes: a scroll over a mountain hut ended 7.6 px off. With `Reground` the result is exact, and the distance can come out a little different from `k · distance`. When a drag or two-finger gesture ends, the frozen focus altitude is fixed the same way rather than eased, so the picture does not move when the pointer lets go.
- **Performance (task 6.1).** Measured on 2026-12-03 with `Mogul.Editor.ProfilingBuild.BuildAndProfile` in the Windows **Mono** profiling player: this editor has no IL2CPP player module. The machine was an i7-14700HX with an RTX 1000 Ada Laptop GPU running Direct3D 12, at 1920 × 1080, quality Medium, vSync off and snow off. The full output is in `Builds/TestResults/overview-profile.txt`.

  | Case | CPU frame ms (median / p95 / max) | GPU frame ms (median / p95 / max) |
  |---|---|---|
  | Start view (300 frames) | 2.14 / 2.55 / 9.89 | 2.05 / 2.09 / 2.13 |
  | Continuous 5 s keyboard pan from the start view (2015 frames) | 2.30 / 3.51 / 49.93 | 2.07 / 2.16 / 2.32 |
  | Sky and UI only, for reference | 1.38 / 2.43 / 3.67 | 0.39 / 0.40 / 0.42 |

  - At the start view the trees and rocks drawn per LOD are 0 / 1874 / 327. The whole GPU frame is about 2.1 ms. Taking away the sky and UI (0.4 ms) leaves about 1.7 ms for terrain and objects, well within the 4 ms budget.
  - `TerrainTreeRenderer` rebuilt its draw lists on 733 of the 2015 pan frames: median 0.32 ms, p95 0.40 ms, max 0.81 ms. That is under the 1 ms limit, so none of the mitigations in "Risks" were needed. The single 49.9 ms CPU frame in the pan is not a tree rebuild (that frame's rebuild maximum is 0.81 ms).
