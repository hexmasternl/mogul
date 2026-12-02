# Tasks

Prerequisite: `game-engine-scaffolding` is applied (Unity project, `Mogul.UI`, tokens and `design-system/tokens.json`, `ThemeService`, safe-area container, Main Menu scene, version-stamping builds). Groups 1 and 2 need no Unity editor and can start before it.

## 1. Art: SVG layers (no Unity needed)

- [x] 1.1 Create `game/Assets/Mogul/Content/UI/MainMenu/Background/Day/` and `Night/` and sketch the composition on the shared 2560×1280 artboard (hero peak inside the central 4:3 region, nothing important in the top or bottom 8%); verify by a rough sky + hero-peak pair opened in a browser at 4:3 and 21:9 crops.
- [x] 1.2 Author the Day layers `10-sky`, `20-far-range`, `30-hero-peak`, `40-clouds`, `50-mid-ridge-forest`, `60-village-lift`, `70-near-pines`, `80-foreground-snow` following design §7 (token colours only, opacity and gradients for tints, land layers filled to the bottom edge, allowed elements only); verify each file opens in a browser and `grep -oiE '#[0-9a-f]{3,6}'` lists only token hex values.
- [x] 1.3 Author the matching Night layers (same names, night-skiing palette: stars, lit pistes, village windows) to the same rules; verify the same way as 1.2.

## 2. Browser preview (no Unity needed)

- [x] 2.1 Build `design-system/main-menu-background.html` that stacks the layer files from `../game/Assets/Mogul/Content/UI/MainMenu/Background/`, applies the design §3 motion formula with depth values from a table, mouse-only pointer parallax and cover-fit with overscan; verify by opening it and seeing nearer layers move more, no edge showing at 4:3, 16:9 and 21:9 presets.
- [x] 2.2 Add a Day/Night toggle with a 0.6 s cross-fade and a mock of the centred menu panel and bottom-right version pill using token colours; verify both variants and the toggle visually, and get the user's sign-off on the art before group 4.
- [x] 2.3 Add a short "Illustration" section to `design-system/mogul-design.md` (layer list, palette rules, link to the preview); verify the link opens the preview.

## 3. Pure C# logic and lint tests (`Mogul.UI`, edit mode)

- [x] 3.1 Implement `ParallaxMotion` (depth table, drift with 47 s and 31 s periods, eased pointer offset, combined cap of 2% of width) with no `UnityEngine` calls; verify with edit-mode tests: displacement is monotonic in depth, ≤ 2% of width (≤ 38 px at 1920), speed ≤ 12 px/s over a full cycle, cycle ≥ 20 s, pointer offset settles within 0.5 s and returns to zero when the target is cleared.
- [x] 3.2 Implement `CoverFit` (cover scale for the 2:1 artboard plus overscan, centred); verify with edit-mode tests that for 1280×720, 1920×1080, 3840×2160, 1024×768 (4:3) and 3440×1440 (21:9) the fitted layer at maximum displacement covers the whole screen and the composition-safe box (x 540–2020, y 190–1090) stays visible.
- [x] 3.3 Implement `VersionText.Format` (`v` prefix, strip existing leading `v`/`V`, empty → `v0.0.0-dev`); verify with edit-mode tests for `0.3.1`, `v0.3.1`, `0.0.0-dev` and empty.
- [x] 3.4 Add the SVG lint edit-mode test (shared viewBox, ≥ 6 layers per variant, matching Day/Night names, allowed elements only, no `style` attributes, every literal colour present in `design-system/tokens.json`); verify it passes on the authored files and fails on a temporary file containing `<filter>` or `#123456`.

## 4. Import and background controller (Unity)

- [x] 4.1 Check whether Unity 6.6 imports SVG as a built-in module; if not, add `com.unity.vectorgraphics` at the verified version to `Packages/manifest.json` (exact version); verify the manifest pin test from scaffolding still passes.
- [x] 4.2 Import one Day layer with a gradient and one with `clipPath` as UI Toolkit Vector Images and compare them to the browser preview; then import all layers with the agreed settings (vector image, tuned step distance); verify all 16 import without warnings and each layer stays under the 12 000-vertex budget (edit-mode test).
- [x] 4.3 Add `bg-day` and `bg-night` layer stacks to the Main Menu UXML behind the menu, with `pickingMode = Ignore` and USS using only tokens; verify the existing no-literal-colours test passes.
- [x] 4.4 Implement `MainMenuBackground` (fit on `GeometryChangedEvent`, `ParallaxMotion` in `Update`, skip while unfocused) and `MenuPointerSource` (mouse only, inside window, focused); verify play-mode tests: layers move with no input, a simulated mouse at the right edge shifts layers left with nearer layers more, simulated touch input leaves offsets at drift only, a click on the background does not change focus.
- [x] 4.5 Implement the theme cross-fade (initial theme without transition, 0.6 s opacity fade, hide the outgoing stack on transition end or 1 s fallback); verify play-mode tests: starting with Night saved shows only `bg-night` on the first frame, switching theme finishes in under 1 s with an opaque stack visible every frame.
- [x] 4.6 Verify in a play-mode test that resizing the panel from 16:9 to 4:3 re-fits all layers in the same frame with no gap, and that after New game loads the Game scene no background element or `MainMenuBackground` remains.

## 5. Centred menu and version label (Unity)

- [x] 5.1 Restyle the Main Menu UXML/USS into the centred `menu-panel` (design §9: `dusk` title bar with MOGUL in `title`/`gold`, `surface-200` body, full-width actions, Continue caption); verify play-mode tests: the panel centre is within 1 reference px of the safe-area centre at 1920×1080, with an inset safe area, and with Quit hidden via the fake `IPlatformInfo`; the existing main-menu order, keyboard and touch tests still pass.
- [x] 5.2 Add the version pill (non-focusable, `pickingMode = Ignore`, `space-6` from the safe-area bottom-right, `caption`/`ink-muted` on `surface-200`) fed by `VersionText.Format(Application.version)`, and set the committed `bundleVersion` to `0.0.0-dev`; verify play-mode tests: the label shows `v0.0.0-dev` in the editor, sits at the bottom-right of an inset safe area, and Tab/arrow navigation never focuses it.
- [x] 5.3 Add a play-mode contrast test that reads the resolved colours of the title, action labels and version label against their backgrounds in Day and Night; verify every pair is at least 4.5:1.
- [ ] 5.4 Make the build from scaffolding with a temporary tag `0.3.1` in a scratch clone; verify the player's main menu shows `v0.3.1`, and that an untagged build shows `v0.0.0-dev`.
- [x] 5.5 Give every action two lines (name label plus `caption` label, both `pickingMode = Ignore`, shared vertical padding) with the captions from spec "Two-line actions", and set the Continue caption by save state instead of hiding it; verify a play-mode test that every action has a larger name above a caption and all heights match within 0.5 px, and that the contrast and Continue tests still pass. Update the browser preview mock to match.

## 6. Integration checks

- [x] 6.1 Run the full edit-mode and play-mode suites in batch mode; verify both exit with code 0.
- [ ] 6.2 Profile the main menu for 60 s on the reference laptop (integrated graphics, 1920×1080, Medium); verify the background's update and draw cost averages under 1 ms per frame, and record the figure in the change notes.
- [ ] 6.3 Manually check the menu at 1280×720, 1920×1080, 2560×1080 (21:9), 1024×768 (4:3) and 3840×2160, in Day and Night, by mouse, keyboard and touch (or touch simulation); verify the scene covers the screen, the menu is centred and readable, and the version is in the bottom-right corner.

## Workflow follow-up

- Archive `game-engine-scaffolding` before archiving this change, so the `main-menu` additions merge into the existing spec.
- Archive this change after review, then confirm `openspec/specs/main-menu-background/spec.md` exists and `openspec/specs/main-menu/spec.md` contains the centring and version requirements.
