# Proposal

> GitHub issue: [#145 Performance overlay with frame rate, CPU and memory while the camera debug read-out is open](https://github.com/hexmasternl/mogul/issues/145)

## Why

The game feels heavy on a developer's machine, and there is no in-game way to see where the cost goes. `docs/engine.md` §10 sets a 60 fps budget on a mid-range laptop with per-area frame budgets, but checking it today means attaching the Unity Profiler or running the batch profiling tests. A live read-out of frame rate, frame times, CPU load and memory next to the existing development tools makes regressions visible while playing.

## What Changes

- **Performance overlay (editor and development builds only).** A compact panel with a black, semi-transparent background and light text, anchored top-left in the safe area below the HUD top bar. It shows, refreshed at least twice a second and averaged over the last second:
  - frame rate (fps), average and worst frame time (ms);
  - CPU main thread and render thread time, GPU frame time (or "n/a" where the platform does not report it);
  - CPU load of the game process (% of all cores);
  - total memory used, managed heap in use and reserved, graphics memory, GC allocation in the last frame;
  - draw calls / batches, set-pass calls, triangles;
  - resolution, quality level, VSync and target frame rate.
- **Opens with the Camera (debug) read-out.** The overlay is shown while the existing **Camera (debug)** read-out in the bottom-right debug stack is open, and hidden when it closes, as the issue asks. No new toggle.
- Frame time above the 60 fps budget (16.7 ms) is tinted amber, above 33.3 ms red.
- The overlay is read-only, ignores pointer input, measures nothing while hidden and allocates nothing per frame. Release builds do not include it.
- Specs: new capability `performance-overlay`.

## Assumptions & open questions

- **Assumption:** "camera debug console" is the **Camera (debug)** read-out; the overlay follows its open state rather than having its own toggle. **Open:** would the team prefer a separate "Performance (debug)" toggle in the debug stack?
- **Assumption:** the overlay is its own panel in the top-left, not extra lines in the camera panel, so the camera panel keeps its size and both stay readable.
- **Assumption:** "CPU load" is the game process's CPU use as a share of all cores, from the process's processor time; Unity does not report whole-system load. Thread times come from Unity's frame timings.
- **Assumption:** metrics come from `FrameTimingManager` and `ProfilerRecorder` counters, which work in the editor and development builds without a profiler attached. GPU time may be unavailable on some graphics APIs and then shows "n/a".
- **Assumption:** the overlay is not saved and starts hidden each session, like the camera read-out.
- **Open:** a player-facing FPS counter in the Settings menu for release builds is out of scope; should it become a later change?

## Capabilities

### New Capabilities

- `performance-overlay`: the development-only overlay that shows live frame rate, frame and thread times, CPU load, memory and rendering statistics, and when it is shown.

### Modified Capabilities

(none: the `camera-navigation` read-out keeps its behaviour; the overlay only follows its open state.)

## Impact

- New `Mogul.UI.Game.PerformanceOverlay` (UI Toolkit, inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`) and a small sampler that wraps `FrameTimingManager`, `ProfilerRecorder` and `System.Diagnostics.Process`.
- `CameraDebugPanel` raises an open-state event; `GameSceneController` attaches the overlay to the safe area and wires it to that event.
- `docs/engine.md` §9/§10: a short note on the overlay next to the camera read-out and the budgets.
- New play mode tests next to `CameraDebugPanelTests`.
- No save format, simulation or release-build changes.
