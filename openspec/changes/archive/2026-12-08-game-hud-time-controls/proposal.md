# Proposal

> GitHub issue: [#29 [Game] - Time controls: pause, play, fast forward and hyper speed (new game starts paused)](https://github.com/hexmasternl/mogul/issues/29)

## Why

Game time always runs at 60× real time (one game minute per real second), and the player can neither stop it nor speed it up. A new game starts ticking at once, so the first lift, slope and accommodation are built while money drains, and quiet stretches of the season cannot be skipped. `docs/seasons.md` §2 already plans on-screen pause and speed controls; the `game-clock` spec supports a speed factor (0 stands the clock still), but nothing lets the player set it.

## What Changes

- **Time controls (new):** four game speeds, **Pause** (0×), **Play** (1×, today's rate), **Fast forward** (3×) and **Hyper speed** (10×). The speed scales the whole simulation (clock, lifts, visitors, costs), never skips steps and keeps results identical at every speed.
- **Starts paused:** a new game starts on Pause at Sunday 1 November 2026, 08:00, and so does a loaded save. The speed is not saved.
- **Paused is a build phase:** while paused, the camera, build tools, menus, panels and saving keep working; nothing is simulated, so no running costs accrue.
- **HUD speed control group:** four buttons (Pause, Play, Fast forward, Hyper speed) in the top-left corner directly below the money pill, each at least 44×44 reference pixels, the selected one marked by fill and ring, with accessible labels. Click or tap selects a speed.
- **Keyboard shortcuts (optional extras):** Space toggles Pause and the last running speed; 1, 2 and 3 pick Play, Fast forward and Hyper speed. They do nothing while a text field has focus.
- **Speed published:** the current speed and whether the game is paused are available to other HUD elements (the Resort pill in #30 shows "paused").
- **Docs:** `docs/seasons.md` §2 speed table updated to the chosen speeds and the 60 game seconds per real second rate.

Out of scope: auto-pause when a menu, panel or dialog opens or the window loses focus, a "skip to morning" button, a fixed-length night fast-forward at every speed, saving the speed, and the Resort pill colour (#30).

## Assumptions & open questions

Carried over from the issue:

- **Assumption:** Fast forward is 3× and Hyper speed 10×. A skiing day (08:00 to 21:00) then takes about 13 real minutes at Play, 4.3 at Fast forward and 78 seconds at Hyper speed. Visitor profiling (`game-play-visitor-spawning` 7.x, 0.56 ms per step with 500 visitors) suggests 10× (100 steps per real second) is well within budget; this change measures it.
- **Assumption:** a loaded save starts paused like a new game; the speed is not saved, so the save format does not change.
- **Assumption:** the night fast-forward keeps scaling with the speed, as the `game-clock` spec already says (about 10 real seconds at Play, about 1 at Hyper speed), rather than taking 10 real seconds at every speed as `docs/seasons.md` suggests.
- **Assumption:** the controls are a separate HUD group below the money pill; the time pill stays a read-out (`time-pill` spec).
- **Assumption:** Space and 1/2/3 are free; the only bindings on them are the unused Unity template "Player" actions in `MogulInputActions`.
- **Open question:** should the game pause automatically while the Resort settings panel or a modal dialog is open?
- **Open question:** should the paused state also show as text in the time pill, or is the speed group enough?
- **Open question:** should the `docs/seasons.md` speed table be replaced outright (this change assumes yes)?

## Capabilities

### New Capabilities

- `time-controls`: the player-facing game speeds (Pause, Play, Fast forward, Hyper speed), the paused start of new and loaded games, what keeps working while paused, the HUD speed control group, its keyboard shortcuts, and determinism at every speed.

### Modified Capabilities

- `game-clock`: the new game start moment now also starts paused, so the clock stays at 08:00 until the player picks a running speed.

## Impact

- `game/Assets/Mogul/Presentation/Session/SimulationRunner.cs`: game speed driven by the time controls; starts at 0 on a new game and on load.
- New plain C# speed model (speeds, last running speed, change event) in the simulation or presentation layer, readable by the UI.
- `game/Assets/Mogul/UI/Hud/`: new speed control group (UXML, USS, controller) and its place in the HUD layout; HUD fit tests extended.
- Input: new actions for the shortcuts in the game input map, suspended while a text field has focus.
- `docs/seasons.md` §2.
- No save-format change.
