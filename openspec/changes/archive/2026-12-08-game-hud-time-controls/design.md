# Design

## Context

See proposal.md for the motivation. Today:

- `SimulationRunner` (`Presentation/Session`) is the only bridge between frames and the simulation. Each `Update` it calls `Session.Advance(Time.deltaTime * _gameSpeed)`, where `_gameSpeed` is a serialized float defaulting to 1 with a public `GameSpeed` setter. Only `VisitorSimulationProfiler` sets it (to 0).
- `GameSession.Advance` feeds `FixedStepClock`, which turns game seconds into whole 0.1 s steps; `Step()` advances calendar, lifts, maintenance, resort value and visitors in a fixed order. The calendar applies the 60× daytime rate and the night fast-forward per step, so scaling the input seconds scales everything, including the night.
- The UI assembly (`Mogul.UI`) references only `Mogul.Simulation`, not Presentation; it reaches the session through `CurrentGame.Session`.
- Keyboard shortcuts read `Keyboard.current` directly and skip while `TextInputFocus.Active` is set (camera, build tools, snow debug key).
- The top-right HUD row is full (Resort, Time, Weather, Visitors); the camera controls are a strip on the right edge; the notification drawer is top centre; the Build button and tool step bars use the bottom.

## Goals / Non-Goals

**Goals:** one source of truth for the game speed that the runner, the HUD and later features (#30) read; a paused start for new and loaded games; a touch-ready speed group; no change to step order or determinism.

**Non-Goals:** using `Time.timeScale` (UI animations, camera smoothing and the menu background must keep running while paused); catching up after long frames beyond what Unity's `maximumDeltaTime` already clamps; saving the speed.

## Decisions

### 1. Speed model lives on the session, in plain C#

Add `GameSpeed` (enum: `Paused`, `Play`, `FastForward`, `Hyper`) and `GameSpeedControl` in `Mogul.Simulation.Session`, with no `UnityEngine` calls:

- `Current`, `IsPaused`, `Factor` (from a tunable table: 0, 1, 3, 10), `LastRunning` (initially `Play`).
- `Select(GameSpeed)`, `TogglePause()` (Pause ↔ `LastRunning`), and `event Action<GameSpeed> Changed`, raised synchronously only when the speed actually changes.

`GameSession` gets `public GameSpeedControl Speed { get; }`, created at `Paused` and marked `[NotSaved]` with the reason "the game always starts paused (game-hud-time-controls)". Because both a new game and a loaded save build a new `GameSession`, both start paused with no extra code, and the save format does not change.

*Alternatives:* keeping the speed on `SimulationRunner` (the UI cannot see Presentation, and #30 would need another bridge); a static like `CurrentGame` (outlives the session and needs manual resets); `Time.timeScale` (stops UI animations and the camera smoothing).

### 2. The runner reads the session speed

`SimulationRunner.Update` advances by `Time.deltaTime * Session.Speed.Factor`. The serialized `_gameSpeed` becomes a debug multiplier (default 1) so `VisitorSimulationProfiler` and dev tools keep working; its tooltip says so. Unity's `Time.maximumDeltaTime` (default 0.333 s) caps a hitch at about 33 steps at Hyper speed, so no extra cap is added. No step is ever dropped: every step that is due runs.

### 3. Speed control group in the HUD

- New `SpeedControls.uxml` / `.uss` and `SpeedControlsController` in `UI/Hud`, placed in `GameHud.uxml` in the top-left column directly below the money pill, with a `space-2` gap, inside the safe area.
- Four `Button`s with icons (pause bars, one, two and three chevrons) and accessible names "Pause", "Play", "Fast forward", "Hyper speed"; each `hit-target` square, `space-2` apart, styled like the HUD pills, all from design tokens so the Day/Night switch follows the HUD.
- The selected button gets a `selected` class: `brand` fill with on-brand icon colour plus the 3px `brand` ring, so selection reads by fill shape and ring, not hue alone. The controller subscribes to `Speed.Changed` and to `CurrentGame.Changed` (a newly loaded session resubscribes).
- Buttons set `focusable = false`, so a clicked button does not also react to Space or Enter through UI navigation; that keeps one route (the shortcut) for Space.

*Alternatives:* putting the buttons in or next to the time pill (the `time-pill` spec keeps it a read-out, and the top-right row does not fit four more buttons at 4:3 on the largest UI scale); bottom-left corner (shared with build tool step bars).

### 4. Keyboard shortcuts

A small `SpeedShortcuts` component on the HUD reads `Keyboard.current` each frame like the existing shortcuts: Space → `TogglePause()`, Digit1/2/3 (and the numpad equivalents) → `Select(Play/FastForward/Hyper)`. It returns early while `TextInputFocus.Active`. The unused Unity template "Player" map in `MogulInputActions` binds Space, 1 and 2 to Jump/Previous/Next; check it is not enabled in the Game scene and leave it alone otherwise.

### 5. Paused behaviour falls out of "no steps"

Nothing simulated runs outside `Step()`, so a factor of 0 freezes the clock, lifts, visitors, weather, maintenance and running costs. Build commands and saving run on player action, not on steps, so they keep working. Presenters interpolate with `Alpha`, which stays constant while paused, so the world stands still without jitter.

### 6. Tests

- Edit mode: `GameSpeedControl` (factors, toggle with `LastRunning`, `Changed` raised once per real change); `GameSession` starts paused and a loaded snapshot starts paused; Play vs Hyper determinism (same steps → same state hash, time, balance and visitor count); clock reaches 11:00 / 13:00 / 20:00 from 10:00 after 60 s of input at each factor; night at Hyper in about 1 s; `[NotSaved]` reflection test passes.
- Play mode: the HUD group layout and fit at the `time-pill` window list, tap/click selection, Space/1/2/3 shortcuts and their suspension while the resort name field has focus, building and saving while paused, theme switch.
- Profiling: extend `VisitorSimulationProfiler` (or its play-mode scenario) to run 500 visitors at Hyper speed and record frame and simulation times.

## Risks / Trade-offs

- [Existing play-mode tests relied on the runner running at 1× from the start] → Tests that wait for game time through the runner select Play first; tests that step the session directly are unaffected. Run the whole play-mode suite in the first task that changes the default.
- [Hyper speed exceeds the simulation budget on slow machines] → Measured in this change; if over budget, lower the Hyper factor in the tunable table (spec allows tuning) and record the measurement. The `docs/simulator.md` fallback (more visitors on the simple simulation) is not part of this change.
- [New players do not realise the game is paused] → Pause is visibly selected in the group; #30 adds the orange Resort pill; the first-lift tutorial (later) can point at Play.
- [Building while paused is lost if the game crashes before an autosave] → The `save-game` timed autosave counts 5 minutes of *real* play time in the Game scene; keep counting while paused, so work done in a paused build phase is autosaved too. Verify this in the play-mode tests rather than changing the `save-game` spec.

## Migration Plan

No save-format change. Older saves load as before and start paused.

## Open Questions

- Auto-pause while modal panels are open (deferred; would be an added requirement later).
- Whether the time pill also shows a "Paused" marker (deferred; #30 shows paused on the Resort pill).
