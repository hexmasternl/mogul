# Tasks

Prerequisite: `game-engine-scaffolding` is implemented (Unity project, Game scene, `Mogul.UI`, tokens, fonts, `AppRoot`, `ThemeService`, safe-area root).

## 1. Contracts and formatting

- [x] 1.1 Add `Mogul.Simulation/Views/` with `ResortStatus` (readonly struct, field meanings documented per design §3), `IResortStatusSource`, `NotificationSeverity`, `Notification` and `INotificationFeed`; verify the project compiles and the assembly-boundary test still passes (no `UnityEngine.Object` types in Simulation)
- [x] 1.2 Implement `HudFormat` in `Mogul.UI` (Taler with separators and `M` shortening at ≥100,000,000, negative as `−Tl`, temperature `−4 °C`, snow `114 cm`, counts `1,240`, U+2212 minus, midpoint-away-from-zero rounding, no `−0`); add edit-mode tests for every formatting scenario in `specs/game-hud/spec.md` plus −4.5 °C, −0.4 °C, 99,999,999 and 100,000,000 Taler; verify they pass
- [x] 1.3 Render `−4 °C`, `−Tl 3,200` and `114 cm` in Barlow in a test panel and check U+2212 and `°` draw as real glyphs (no missing-glyph box); if not, switch `HudFormat` to the ASCII fallback (design risk) and update the tests; verify by screenshot in the editor
  - Note: `HudGlyphTests` checks with `FontAsset.HasCharacters` that U+2212 and `°` are in every Barlow weight the HUD uses (`figure`, `label`, `caption`, `body`) and writes `Logs/hud-glyphs.png`; the render shows real glyphs, so `HudFormat` keeps U+2212. The design system's `figure` style was missing from `mogul-base.uss` and is added (Barlow SemiBold, 20 px). The screenshot comes from a batch-mode render into a texture, since this session has no interactive editor.

## 2. HUD shell and layout

- [x] 2.1 Create `Hud.uxml` / `Hud.uss` with the top bar (left, centre, right slots), expanded-drawer overlay and bottom bar per design §2, using only token variables and `picking-mode: Ignore` on containers; add the `HudController` that registers the document with `ThemeService`; verify the colour-literal scan test passes on the new USS
  - Note: the Game scene already had one HUD document (`UI/Game/GameHud.uxml`, owned by `GameSceneController`, which registers it with `UiService` and so with `ThemeService`). Design §1 wants one document, so that document is restructured into the top bar (left, centre, right slots), a second top row for the wrap fallback, the drawer overlay and the bottom bar, rather than adding a separate `Hud.uxml`. `HudController` is a plain C# class in `Mogul.UI.Hud` that `GameSceneController` creates and ticks with unscaled time. Pills count as HUD input for the camera (`HudPointerQuery` checks the `hud-pill` class). The old build-menu panel stays in the bottom-centre slot until section 5 replaces it, so the tow-lift tool keeps working. Verified: `UssColourLiteralTests` and `AssemblyBoundaryTests` pass; the tow-tool, camera-control, mouse/keyboard and left-button play-mode suites still pass (31/31).
- [x] 2.2 Add the session object to the Game scene that creates `PlaceholderResortStatusSource`, `PlaceholderNotificationFeed` and `BuildToolRegistry` and passes them to `HudController`; move the Main menu button into the bottom bar's left slot; verify New game shows the HUD with `Tl 1,000,000` and Main menu still returns to the main menu with no HUD shown
  - Note: the session object is `HudSession` (plain C#, `Mogul.UI.Hud`), created per game by `GameSceneController`, which already lives in the Game scene, so no new scene object is needed. It holds `PlaceholderResortStatusSource` (Tl 1,000,000, −4 °C, 114 / 64 cm, no visitors) and `PlaceholderNotificationFeed`; `BuildToolRegistry` joins it in task 5.1, where it replaces the tow-lift change's stand-in `BuildMenu` registration. The pill controllers needed to show the figures are written here; task 3.1 adds their tests. The Main menu button moved to the bottom bar's left slot in 2.1. Pill ends use a 23 px radius instead of `radius-pill` (UI Toolkit turns a 999 px radius into an ellipse) and the shadow sprite sits inside the round ends. Verified by `HudSessionTests`: a new game shows `Tl 1,000,000`, `−4 °C`, `114 cm`, `64 cm`, `0`, `0`, with Main menu 24 px from the bottom-left of the safe area; Main menu returns to the main menu with no HUD element on the panel. Screenshot: `Logs/hud-new-game.png` from the batch run.
- [ ] 2.3 Draw the placeholder SVG icons from design §8 (24 px grid, 2 px stroke) under `Content/UI/Icons/`, import as vector images and tint them from USS with token colours; verify they render in Day and Night themes and the colour-literal scan still passes
- [ ] 2.4 Add play-mode layout tests: HUD shown in Game and absent on MainMenu; money pill top-left and visitors pill top-right at 24 px from the safe area with the weather pill to its left; simulated smaller safe area keeps all pills inside; no two HUD elements (pills, notification line with a long title, Build button, Main menu button) intersect at 1280×720, 1920×1080, 3840×2160, 1440×1080 (4:3) and 2560×1080 (21:9) at the smallest and largest UI scale; verify all pass

## 3. Status pills

- [ ] 3.1 Implement `MoneyPillController`, `WeatherPillController` and `VisitorsPillController` with visible Top/Valley and Resort/Slopes labels, the warning icon for negative balances, and text written only when the formatted value changes; `HudController` polls the source every 0.25 s unscaled time; verify with a play-mode test using a fake source that a changed value shows within 0.5 s at time scale 0 and at a high time scale, and that an unchanged value does not reassign `Label.text`
- [ ] 3.2 Implement the `ember` income flash (USS class with transition, at most one flash per second, none on decrease); verify with play-mode tests that a balance increase adds and removes the flash class within one second, two increases 0.2 s apart flash once, and a decrease does not flash
- [ ] 3.3 Add a play-mode test that switching to the Night theme changes the resolved background colour of a pill, the notification line and the Build button in the same frame; verify it passes

## 4. Notification drawer

- [ ] 4.1 Implement `NotificationQueue` (ordering by severity then age, `MoreCount`, Info expiry after 8 s on an injected clock unless opened, Dismiss only for Info and Warning, read on close); add edit-mode tests for every scenario in `specs/player-notifications/spec.md` that does not need rendering (queue order, working through the queue, Info fades, Urgent stays, Dismiss rules); verify they pass
- [ ] 4.2 Build the collapsed line (whole-line button, severity icon, ellipsised title, "+N" chip, Dismiss button for Info/Warning) and the expanded drawer (`dusk` title bar with severity icon and label, scrolling message capped at 50% screen height, game time caption, Close), with show/hide transitions and `display: none` after hiding; wire them to the queue and `INotificationFeed`; verify by raising each severity from a test feed in the editor
- [ ] 4.3 Add the line-wrapping fallback (notification line moves under the pills when the centre slot would be narrower than 240 reference px); verify with a play-mode test at 1440×1080 and the largest UI scale that the line does not intersect any pill
- [ ] 4.4 Add play-mode tests: no drawer and clicks pass through to the world when the queue is empty; a raised notification appears within 0.3 s on one line; a long title is ellipsised, not wrapped; clicking the line opens the full message with severity label, time and Close; Close marks read and shows the next or hides; Urgent shows no Dismiss; line, Dismiss and Close are each ≥44×44; verify all pass

## 5. Build menu

- [ ] 5.1 Implement `BuildCategory`, `IBuildTool` and `BuildToolRegistry` (register, start, active tool, `ActiveToolChanged`, end on `Ended`); add edit-mode tests with a fake tool for availability, starting, and ending; verify they pass
- [ ] 5.2 Build the Build button (`brand`, labelled "Build", bottom centre, `space-6` from the safe area) and the fold-up row of Slopes, Lifts, Accommodation tiles (icon and label, `build-tile` size, `space-2` gaps, disabled with "Coming soon" when no tool is registered) with fold transitions and the selected state; implement `BuildMenuController` including hide-while-tool-active and `NavigationCancelEvent` closing; verify in the editor that all three options show "Coming soon"
- [ ] 5.3 Add play-mode tests: Build opens and closes the row and toggles the selected state; options appear in order at ≥72×72 with ≥8 px gaps; a disabled option is inert and the row stays open; with a fake Lifts tool registered, choosing Lifts closes the row, starts the tool and hides the Build button, and ending the tool brings the Build button back with the row closed; Escape closes the row and focuses Build; Tab/arrow navigation reaches every enabled option; verify all pass

## 6. Development aids and docs

- [ ] 6.1 Add the development-only Debug button and panel (`UNITY_EDITOR || DEVELOPMENT_BUILD`) that raises sample Info, Warning and Urgent notifications, nudges the balance up and down, and shows a "Preview data" label; verify it appears in a Development build and is absent from a release build made with `Mogul.Editor.Build`
- [ ] 6.2 Update `docs/weather.md` §9 (HUD weather pill: temperature plus Top/Valley snow depth; weather panel and wind come later) and `docs/financial.md` §9 (HUD shows the balance; today's income is a later addition); verify the documents match `specs/game-hud/spec.md`

## 7. Integration check

- [ ] 7.1 Run all edit-mode and play-mode tests in batch mode and play through by touch simulation (Device Simulator) and mouse: start a new game, raise each notification type from the Debug panel and work through the queue, open and close the build row, switch to Night theme, resize the window across 4:3 and 21:9; verify tests pass with exit code 0, nothing overlaps and nothing needs hover or right-click, and the UI profiler marker for the HUD stays under 1 ms per frame

## Workflow follow-up

- Archive this change after `game-engine-scaffolding` has been archived, so `main-menu` exists in `openspec/specs/` first.
