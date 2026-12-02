# Proposal

## Why

The main menu is the first thing a player sees, and today's plan (from `game-engine-scaffolding`) shows it on a flat `surface-100` fill, which that change left as an open question. A layered, gently moving alpine scene in the design system's palette sets the tone of the game from the first second: a winter day in the Alps with golden-hour light on the peaks. A clear, centred menu and a visible version number also make builds easier to identify in playtests and bug reports.

## What Changes

- Add a **layered parallax background** to the main menu: six to eight full-screen SVG layers stacked back to front (sky, distant range, hero peak, mid ridge, forest, village and lift line, foreground snow and pines, plus a cloud layer). Each layer drifts slowly by an amount tied to its depth, so nearer layers move more than distant ones and the scene reads as 3D.
- Art follows `design-system/mogul-design.md`: snow as a white-to-`sky` gradient with blue shade on north faces, `dusk` shadows, `gold` and `ember` golden-hour light on the peaks. A **Day** set and a **Night skiing** set of layers, matching the UI theme, with a cross-fade when the theme changes.
- On desktop, the scene also leans slightly toward the mouse pointer (pointer parallax). This is decoration only: on touch and keyboard the ambient drift alone runs, and nothing depends on it.
- The background covers every supported window shape (4:3 to 21:9, 1280×720 to 3840×2160) without showing an edge, stays sharp at every resolution, and fits the 1 ms UI frame budget.
- **Centre the menu** horizontally and vertically within the safe area: a single panel with a `dusk` title bar carrying the MOGUL title in `gold`, and the actions (New game, Continue, Settings, Quit) stacked below on a `surface-200` body, so the menu stays readable over any part of the scene.
- Show the **game version** (for example `v0.3.1` or `v0.0.0-dev`) in the bottom-right corner, inside the safe area.
- Add an HTML preview of the layered scene to `design-system/` so the art can be reviewed and tuned in a browser before (and independently of) the Unity editor.

Out of scope: animated skiers, lifts or snowfall in the background; audio; a "reduce motion" setting (see design open questions); logo or wordmark; changes to menu actions or their behaviour.

## Capabilities

### New Capabilities

- `main-menu-background`: the layered alpine scene behind the main menu: its layers and art rules, depth motion (ambient drift and pointer parallax), coverage of all window shapes, Day/Night variants and its performance budget.

### Modified Capabilities

- `main-menu`: adds requirements for centring the menu in the safe area and showing the game version in the bottom-right corner. The existing actions, their order and their behaviour are unchanged. Note: `main-menu` is introduced by the in-flight change `game-engine-scaffolding` and is not yet in `openspec/specs/`; this change must be applied and archived after that one.

## Impact

- **Depends on** `game-engine-scaffolding` (Unity project, `Mogul.UI`, tokens, Main Menu scene, `AppRoot`, `ThemeService`, build version stamping). Implement after it.
- **New assets:** about 16 SVG files (8 layers × Day/Night) under `game/Assets/Mogul/Content/UI/MainMenu/Background/`, imported as UI Toolkit vector images. SVG is text, so it is not stored in Git LFS.
- **Code:** `Mogul.UI` gains a background controller (layer stack, drift, pointer parallax, theme cross-fade) and a version label; the main menu UXML and USS change layout.
- **Packages:** SVG import. Unity's vector graphics support is built into recent Unity 6 releases; if the pinned 6.6 still needs `com.unity.vectorgraphics`, it is added to the pinned set (a Unity package, not a third-party plugin).
- **Design system:** `design-system/` gains the source SVGs' HTML preview (`main-menu-background.html`); the design doc may get a short "Illustration" section with the layer palette.
