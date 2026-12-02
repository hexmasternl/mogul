# Design

## Context

This change builds on `game-engine-scaffolding` (not yet implemented), which provides the Unity 6.6 project in `game/`, the `Mogul.UI` assembly, generated token USS with a `.theme-night` root class, `ThemeService` with a change event, a safe-area root container, a cloned `PanelSettings` for UI scale, and builds that stamp `PlayerSettings.bundleVersion` from the latest Git tag (`0.0.0-dev` without tags) and restore it afterwards. The Main Menu is a UI Toolkit document in the `MainMenu` scene. Scaffolding's design left "flat `surface-100` or a mountain illustration" as an open question; this change answers it.

Unity is not yet installed on this machine, so anything that can be done outside the editor (art, preview, the pure-C# maths) is ordered first.

Requirements are in `specs/main-menu-background/spec.md` and `specs/main-menu/spec.md`.

## Goals / Non-Goals

**Goals:**
- One set of SVG files is the single source for the art: used by the Unity import and by the browser preview.
- All spec numbers (motion amplitude, speed, period, depth order, coverage at every aspect ratio, palette, centring, version format) are checked by automated tests, with the motion and fit maths in plain C#.
- The background costs almost nothing when it is not on screen.

**Non-Goals:**
- A reusable parallax component for other screens. The controller is written for the main menu; it can be generalised when a second screen needs it.
- Rendering the background with the 3D terrain or a camera. That waits for real terrain (milestone 2).
- Gyroscope parallax on mobile.

## Decisions

### 1. Vector layers in UI Toolkit, not raster or 3D

Each layer is an SVG imported by Unity's SVG importer as a **UI Toolkit Vector Image** and shown as the background image of an absolutely positioned `VisualElement`. Vectors stay sharp from 720p to 4K, the files are small text that diffs well and needs no LFS, and only the shapes are triangulated, so transparent areas cost nothing to draw.
*Alternatives:* 4K PNG layers (about 33 MB of texture memory per layer, 16 layers, LFS, blurry when the window is larger than authored); a 3D scene with a Cinemachine dolly (needs terrain and lighting that do not exist yet, and costs far more than 1 ms).
*Package:* verify on project creation whether 6.6 ships SVG import as a built-in module. If not, add `com.unity.vectorgraphics` at the verified version to the pinned manifest.

### 2. One shared artboard, one fit, per-layer offsets

All layers share one `viewBox` of **2560 × 1280 (2:1)**. One plain-C# `CoverFit` computes, for the current panel size, the scale that covers the screen plus an overscan margin, and every layer gets the same size and centre. Composition rules for the art:
- The hero peak and everything that must stay visible sit inside the **composition-safe box** x 540–2020, y 190–1090. That is what stays on screen in the worst cases (4:3 and 21:9 windows with every layer at its largest displacement, after the overscan below), so nothing important lives outside it.
- Every land layer is filled down to the artboard's bottom edge, so a layer's movement never reveals a gap below it.
- Overscan is the maximum total displacement (2% of width per side, §3) plus 1%, so even the largest offset never shows an edge.

`CoverFit` runs on `GeometryChangedEvent` of the root, so a resize re-fits in the same frame.
*Alternative:* USS `background-size: cover` per layer. Rejected: harder to guarantee the overscan for the motion, and impossible to unit-test.

### 3. Motion: depth-scaled drift plus eased pointer offset

A plain-C# `ParallaxMotion` computes each layer's offset from its **depth** `d` (0 = sky, 1 = foreground; values in a small layer table) and time:

```
offset(d, t) = d × ( drift(t) + pointer(t) )
drift(t)     = ( A·w·sin(2πt/47 s), 0.5·A·w·sin(2πt/31 s + φ) )   A = 1.2% of screen width
pointer(t)   = eased toward −P·w·p, p ∈ [−1,1]²                    P = 0.8% of screen width
```

- The two incommensurate periods make a slow loop that never visibly repeats; the shortest period (31 s) meets the ≥ 20 s cycle rule. Peak drift speed at 1920 px: 2π × 23 px / 47 s ≈ 3 px/s, well under the 12 px/s limit.
- Drift and pointer together are at most 2% of width, so the spec's bound and the overscan hold.
- Pointer easing is exponential smoothing with a 0.12 s time constant, settling within about 0.5 s.
- Offsets are applied with `style.translate`, which changes only the transform and does not trigger layout.
- Time is unscaled real time, so pausing game speed has no effect on the menu.

### 4. Pointer input: mouse only, from the Input System

A small `MenuPointerSource` reads `Mouse.current` each frame. It reports a target only when the most recently used pointer device is the mouse, the app has focus and the position is inside the window; otherwise the target is zero and the offset eases back. Touchscreen input never produces a target. The background elements use `pickingMode = Ignore`, so they never receive clicks, taps or focus.
*Alternative:* UI Toolkit `PointerMoveEvent` on the root. Rejected: it does not report the pointer leaving the window reliably, and it mixes touch and mouse.

### 5. Driver and lifetime

`MainMenuBackground` is a plain class owned by `MainMenuController`, which ticks it from its own `Update` with unscaled delta time. It lives and dies with the menu scene, so leaving the menu stops all background work, and no new component has to be added to the scene. It skips motion while `Application.isFocused` is false (minimised or in the background). No static state. Each layer element is wired to its SVG in `MainMenuBackground.uss` (`background-image: url(...)`), so the art references live in UXML/USS rather than in serialized scene fields.

### 6. Day and Night as two stacks with a cross-fade

The UXML holds two layer stacks, `bg-day` and `bg-night`, which share the same motion offsets. On start-up, the controller shows only the stack for the current theme (`display: none` on the other, so it is neither drawn nor tessellated), so Night shows from the first frame. On `ThemeService` change, the incoming stack is shown at opacity 0 above the outgoing one and fades to 1 over 0.6 s (smoothstep, computed in the tick rather than a USS transition so the timing is deterministic and testable); when it reaches 1 the outgoing stack is set to `display: none`. The outgoing stack stays fully opaque underneath, so there is never a blank frame.
*Alternative:* hiding the inactive stack purely with `.theme-night` USS rules. Rejected: both stacks would be drawn all the time.

### 7. SVG authoring subset and palette, enforced by a lint test

The art is hand-authored SVG (written by code or in an editor, then cleaned) in `game/Assets/Mogul/Content/UI/MainMenu/Background/{Day,Night}/NN-name.svg`, where `NN` is the depth order (`10-sky` … `80-foreground`). Rules, checked by an edit-mode test that reads every file:
- Same `viewBox="0 0 2560 1280"` on every file; at least six files per variant, matching names in Day and Night.
- Allowed elements: `svg`, `g`, `path`, `rect`, `circle`, `ellipse`, `polygon`, `linearGradient`, `radialGradient`, `stop`, `defs`, `clipPath`. Not allowed: `filter`, `mask`, `text`, `image`, `style`, `foreignObject`. Presentation attributes only (no CSS), which the importer handles reliably.
- Every literal colour is a design-system token value (Day or Night) from `design-system/tokens.json`. Lighter and darker variants come from `fill-opacity`, `stop-opacity` and gradients between two token colours. This makes the spec's palette rule mechanically checkable.

Art recipe: atmospheric perspective by tinting distant layers toward `sky` with gradients (no blur); golden-hour light as `gold` → `ember` gradients on sun-facing ridges and `dusk` on shaded faces; north faces in `sky`-to-`snow` gradients; pines as simple layered triangles in `dusk`. Night: sky from Night `surface-100` to `dusk`, stars as small `snow` circles at low opacity, lit pistes as thin `gold` strokes at partial opacity and village windows as small `gold` rectangles.

### 8. Browser preview from the same files

`design-system/main-menu-background.html` loads the SVGs straight from `../game/Assets/Mogul/Content/UI/MainMenu/Background/` and re-implements the same motion formula in about 50 lines of JavaScript, with a Day/Night toggle, aspect-ratio presets (4:3, 16:9, 21:9) and a mock of the centred menu and version label. It lets the art be reviewed and tuned before Unity is installed and stays useful for art changes later. It is a design tool, not shipped with the game.

### 9. Centred menu panel

Inside the scaffolding's safe-area container: a full-size flex column with `justify-content: center` and `align-items: center` holds one `menu-panel` (fixed width ~ 400 reference px, `radius-md`, `shadow-panel`). Its `dusk` title bar carries MOGUL in `title` style, `gold`; the `surface-200` body stacks the actions as full-width buttons (≥ 44 px tall, `space-2` apart) with the Continue caption under Continue. The panel is opaque, so contrast does not depend on the background. Hiding Quit shrinks the panel and flex keeps it centred. At 1280 × 720 with the largest UI scale the panel is about 420 of 720 reference pixels tall, so it fits.

### 10. Version label

A non-focusable `Label` (`focusable = false`, `pickingMode = Ignore`) absolutely positioned at `right`/`bottom` = `space-6` inside the safe-area container. Text comes from a plain-C# `VersionText.Format(Application.version)`: it adds a `v` prefix and strips an existing leading `v`/`V`, so a tag `v0.3.1` does not become `vv0.3.1`; empty input becomes `v0.0.0-dev`. It sits on a small opaque `surface-200` pill (`radius-pill`, `space-1`/`space-2` padding) in `caption` style with `ink-muted` text (6.5:1 by day), so it reads over any part of the scene. The committed `PlayerSettings.bundleVersion` is `0.0.0-dev`, so the editor shows `v0.0.0-dev` and builds show the stamped tag.

## Risks / Trade-offs

- [SVG importer misses a feature (for example gradients on some paths, `clipPath`)] → The lint subset is conservative; the first art task imports one layer of each kind into Unity and compares it to the browser preview before the rest are drawn. If gradients fail, fall back to banded flat fills.
- [Tessellation of detailed layers (forest, village) is heavy] → An edit-mode test tessellates every layer with the import settings and fails above 12 000 vertices per layer (about 75 000 for a whole stack). Two lessons are built in: the importer's step distance also splits straight edges, so it is set very high and curves are bounded by cord deviation and tangent angle instead; and every `<circle>` becomes ~70 segments whatever its size, so stars, sparkles and glows are drawn as small polygons. Frame cost is still measured on the reference laptop (task 6.2).
- [Two stacks double memory and import time] → Only one stack is drawn outside a cross-fade; vector meshes are small (tens of KB each).
- [Motion bothers motion-sensitive players] → Amplitude and speed are far below common thresholds (≤ 2% of width, ≈ 3 px/s ambient). A "reduce motion" setting is listed below as an open question.
- [Browser and Unity render SVG slightly differently] → The Unity look is the reference; the preview is for composition and motion, not pixel matching.
- [Depends on an unimplemented change] → Tasks start with work that needs no Unity (art, preview, pure C#); Unity tasks assume scaffolding is in place.

## Migration Plan

No migration. The change replaces the flat menu background and adjusts the menu layout. Rollback is reverting the change's commits; nothing outside `game/Assets/Mogul/UI/MainMenu/`, `game/Assets/Mogul/Content/UI/MainMenu/`, the related tests, `design-system/main-menu-background.html` and possibly the package manifest is touched.

## Open Questions

- Should a "reduce motion" option exist in Settings (which would also stop this background's drift)? It would be a separate change to `game-settings`; this change does not depend on it.
- Should the background later show slow animated details (a moving drag lift, snowfall)? Not needed now; the layer structure allows adding a layer.
