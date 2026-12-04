# Design

## Context

This change builds on `game-engine-scaffolding`, which is not implemented yet: it provides the Unity project, the empty Game scene with its Main menu button, the `Mogul.UI` assembly, generated token USS (`--color-*`, `--space-*`, `--radius-*`, `--shadow-panel`), the Barlow fonts and text styles, `AppRoot` with `ThemeService`, the cloned `PanelSettings` (Scale With Screen Size, 1920×1080, match 0.5) and the safe-area root container. Nothing in this design re-decides those.

Constraints that shape the approach:

- **No simulation yet.** There is no clock, weather service, visitor model, economy or notification source. The HUD must be built and tested against contracts, with a placeholder behind them.
- **Assembly rules** (`docs/engine.md` §5): `Mogul.UI` may reference `Mogul.Simulation` (read-only views and commands) but not Presentation internals; `Mogul.Tools` references UI. So UI cannot call build tools directly; tools must plug into something UI owns.
- **UI budget:** 1 ms per frame for UI (`docs/engine.md` §10); the HUD is on screen all the time, so it must not rebuild text or allocate every frame.
- **Icon set still open** in the design system; only the drawing rule (2px line, 24px grid, `ink`) is fixed.

## Goals / Non-Goals

**Goals:**
- A HUD whose layout, formatting and interaction rules are fully covered by tests before any simulation exists.
- Contracts narrow enough that the simulation, when it lands, only has to implement them; no HUD changes.
- A build-menu seam that the drag-lift builder (next MVP change) registers into without touching UI code.

**Non-Goals:**
- Details panels behind the pills, notification history, "Show me", today's income: see proposal "Out of scope".
- A general reusable component library. The pill, bar and tile styles live in HUD USS; they can be promoted to shared components later.

## Decisions

### 1. One HUD document, one controller per element

The Game scene gets one `UIDocument` (`Hud.uxml`) holding three regions: a top bar, the expanded-drawer overlay and a bottom bar. A `HudController` MonoBehaviour creates plain C# controllers for each element (`MoneyPillController`, `WeatherPillController`, `VisitorsPillController`, `NotificationDrawerController`, `BuildMenuController`) and hands them their root `VisualElement` and data source.
*Why:* one document means one theme registration and one sort order; plain-C# controllers can be tested in play mode by building the UXML into a test panel without the scene.
*Alternative:* one `UIDocument` per element. Rejected: five registrations with `ThemeService`, and their relative layout (no overlap) could not be done with flexbox.

### 2. Layout by flexbox, not absolute coordinates

The top bar is a row: left slot (money pill), centre slot (notification line, `flex-grow: 1`, `flex-shrink: 1`, `max-width` 640 reference px, centred), right slot (weather pill, then visitors pill). Because the centre slot is a flex item between the two side slots, it shrinks and truncates instead of overlapping them, which satisfies the no-overlap requirements by construction. If the centre slot would be narrower than 240 reference px, a USS class switches the bar to wrap and puts the notification line on a second row under the pills (checked on `GeometryChangedEvent`).
The bottom bar holds the Main menu button (left), and the Build button with the build row stacked above it (centre). All bar containers use `picking-mode: Ignore` so empty space passes clicks and taps to the 3D world; only the pills, line and buttons pick.
Insets use `--space-6`; everything sits inside the scaffolding's safe-area root.

### 3. Read-only status contract in `Mogul.Simulation`, polled by the HUD

`Mogul.Simulation/Views/` gets:
- `ResortStatus`: a readonly struct with `long BalanceTaler`, `float VillageTemperatureC`, `float SnowDepthTopCm`, `float SnowDepthValleyCm`, `int VisitorsInResort`, `int VisitorsOnSlopes`.
- `IResortStatusSource { ResortStatus Current { get; } }`.

`HudController` reads `Current` every 0.25 s of **unscaled** real time, so it meets "within half a second at every game speed" and still updates when the game is paused. Each pill controller compares the new value with the last shown value and only writes `Label.text` when the formatted output changes.
*Why polling:* these values change continuously (snow, temperature, visitor counts); events for each would be noisy and the simulation would have to know what the UI cares about. A struct read is allocation-free.
*Alternative:* `INotifyPropertyChanged`-style events per field. Rejected for the above; events are kept for discrete things (notifications, decision 5).
Definitions the simulation must honour (documented on the struct): Village temperature is the air temperature at the map's village reference point; Top is the snow depth at the highest point of the ski area (the map's top reference point until lifts exist); Valley is at the village reference point; On slopes counts visitors whose activity is queueing, riding or skiing (the `activity` field in `docs/visitors.md` §2), In resort counts every visitor present, including those in accommodation.

### 4. Formatting as pure functions

`HudFormat` (static, stateless, `Mogul.UI`) formats Taler, temperature, snow depth and counts with `CultureInfo.InvariantCulture`, comma thousands separators, U+2212 for the minus sign, a regular space before units (`−4 °C`, `114 cm`), and `Tl 123.5 M` at 100,000,000 and above. Rounding is to nearest, midpoint away from zero, so −4.5 °C shows `−5 °C`, and a value that rounds to zero shows `0` without a minus sign. Formatting is covered by edit-mode tests directly against the spec scenarios.
*Why invariant culture:* the docs fix the format (`Tl 12,480`); localisation is out of scope and would replace this one class.

### 5. Notifications: a feed contract and a plain-C# queue

`Mogul.Simulation/Views/` gets `NotificationSeverity { Info, Warning, Urgent }`, a `Notification` record (`Id`, `Severity`, `Title`, `Message`, `RaisedAtGameTime`) and `INotificationFeed { event Action<Notification> Raised; }`.
`NotificationQueue` (plain C#, `Mogul.UI`) owns the drawer's rules: ordering (severity descending, then oldest first), the unread count, Info expiry after 8 s, Dismiss allowed for Info and Warning only, and read/remove on close. Time comes from an injected `Func<double>` (real seconds), so edit-mode tests drive the 8-second rule without waiting. An opened Info notification does not expire while the drawer shows it. `NotificationDrawerController` only renders the queue's `Shown` item and `MoreCount`, and forwards clicks.
The collapsed line is a `Button` (whole line clickable, ≥44 px tall) with severity icon, a `Label` using `white-space: nowrap; overflow: hidden; text-overflow: ellipsis`, a "+N" count chip, and a separate Dismiss button. The expanded drawer is a `surface-200` panel with a `dusk` title bar (severity icon + label, title in `gold`), a `ScrollView` body capped at 50% of screen height, the game time in `caption` style, and Close. Show and hide use a 150–250 ms USS transition on `translate` and `opacity`; the hidden state also sets `display: none` after the transition so it picks nothing.

### 6. Build menu: categories and a registry that tools plug into

`Mogul.UI` defines `BuildCategory { Slopes, Lifts, Accommodation }`, `IBuildTool { void Begin(); event Action Ended; }` and `BuildToolRegistry` (per game session, created by the Game scene's session object). Tools in `Mogul.Tools` register with `Register(BuildCategory, IBuildTool)`; this change registers none, so all three options show disabled with "Coming soon". The registry tracks the active tool and raises `ActiveToolChanged`; `BuildMenuController` hides the bottom-centre group while a tool is active and shows it again, row closed, when the tool raises `Ended`.
*Alternative:* UI raises a `BuildCategoryChosen` event and tools listen. Rejected: UI then cannot know which categories are available or when a tool ends, both of which the spec needs.
The row's fold uses a USS transition on `translate` (from below, behind the button) and `opacity`. Build tiles use the `build-tile` token (72 px) with `--space-2` gaps. The Build button is a `brand` primary button; its open state uses the `:checked`-style selected class plus the 3px `brand` focus ring rules from the scaffolding. Escape is handled through `NavigationCancelEvent` on the row, so it also works with a controller.

### 7. Placeholder sources until the simulation exists

`PlaceholderResortStatusSource` returns a fixed `ResortStatus` (Tl 1,000,000 from `docs/financial.md` §3; −4 °C; 114 cm / 64 cm; 0 visitors) and `PlaceholderNotificationFeed` raises nothing. The Game scene's session object wires them in; the simulation change replaces the wiring only.
In the editor and development builds (`UNITY_EDITOR || DEVELOPMENT_BUILD`) a small Debug button in the bottom-right corner opens a panel to raise a sample Info, Warning or Urgent notification and to nudge the balance up or down, so the drawer and the income flash can be tried by hand and by touch. It is compiled out of release builds.

### 8. Icons

HUD icons (temperature, mountain top, valley, resort visitors, skier, warning, severity Info/Warning/Urgent, dismiss, the three build categories, build) are authored as SVG on a 24 px grid with 2 px strokes, imported as vector images under `Content/UI/Icons/`, and tinted from USS with token colours (`-unity-background-image-tint-color`), so they follow the theme and contain no colour literals. They are placeholders for the design system's future icon set; swapping the files changes no code.

### 9. Main menu button moves to the bottom-left

The scaffolding's Game-scene Main menu button moves into the HUD's bottom bar, left slot. Its behaviour is unchanged. Leaving the Game scene destroys the HUD document with the scene, which satisfies "no HUD on the main menu".

## Risks / Trade-offs

- [The tool contract (`IBuildTool`) is designed before any tool exists] → It is kept to `Begin` and `Ended`; the drag-lift change may extend it. Changing an interface with one implementer is cheap.
- [Barlow may lack U+2212 or the degree sign] → Checked in the formatting task by rendering the strings; fallback is the ASCII hyphen-minus, a one-line change in `HudFormat`.
- [Polling every 0.25 s means a change can take up to 0.25 s plus a frame to show] → Inside the 0.5 s requirement; the interval is one constant.
- [Placeholder values (−4 °C, 114/64 cm) may be mistaken for real weather in playtests] → The Debug panel labels the session "Preview data" in development builds; release builds will not ship before the simulation replaces the placeholder.
- [Wrapping the notification line to a second row at very narrow widths changes where players look] → Only below 240 reference px of free width, which occurs only at 4:3 with the largest UI scale; accepted.
- [UI Toolkit transitions on `display` are not animatable] → Visibility is animated with `opacity`/`translate`, and `display: none` is applied on `TransitionEndEvent`.

## Migration Plan

Greenfield on top of `game-engine-scaffolding`; no data migration. Rollback is reverting this change's commits; the Main menu button returns to its scaffolding position with that revert.

## Implementation notes

Decisions taken while applying the tasks, where the code base or the spec left a choice:

- **One HUD document, the existing one.** The Game scene already had `UI/Game/GameHud.uxml`, owned by `GameSceneController` (which registers it with `UiService` and so with `ThemeService`). That document was restructured into the top bar, drawer overlay and bottom bar instead of adding a second `Hud.uxml`. `HudController` is a plain C# class in `Mogul.UI.Hud` that `GameSceneController` creates and ticks with unscaled time; `HudSession` (plain C#, per game) is the "session object" of §7.
- **Pill ends.** UI Toolkit scales an oversized border radius on both axes, so `radius-pill` (999 px) draws an ellipse. Pills use half their height (23 px) for fully round ends.
- **Info fade timer.** The 8 seconds of an unopened Info notification count from when it becomes the shown notification, not from when it was raised, so an Info queued behind an Urgent or Warning still gets its turn on screen. An open notification is never swapped for a more urgent arrival while the player reads it.
