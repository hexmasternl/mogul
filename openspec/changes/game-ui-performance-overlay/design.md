# Design

## Context

In the editor and development builds `GameSceneController` builds a bottom-right **debug stack** with three toggles: Camera (debug) (`CameraDebugPanel`), Snow (debug) and HUD (debug). Each panel is compiled only under `UNITY_EDITOR || DEVELOPMENT_BUILD`. `CameraDebugPanel` refreshes its labels every 0.2 s with `schedule.Execute(...).Every(...)` and writes a label only when its text changes (`LabelWrites` lets tests check that).

`OverviewProfiler` and `VisitorSimulationProfiler` already read `FrameTimingManager` in batch profiling runs. `docs/engine.md` §10 sets the 60 fps budget.

Issue #145 asks for a black, transparent overlay with video and overall performance (memory, CPU load, frame rate) shown while the camera debug read-out is open.

## Goals / Non-Goals

**Goals:**
- A live, cheap, read-only performance read-out available while playing in the editor or a development build.
- Show it when the Camera (debug) read-out is open, hide it when it closes.

**Non-Goals:**
- Fixing performance problems (follow-up issues once the overlay shows where time goes).
- A player-facing FPS counter or graphics settings.
- Graphs, history, or logging to a file.

## Decisions

### 1. Separate panel, driven by the camera read-out's open state

`CameraDebugPanel` gets an `OpenChanged` event (raised from the `IsOpen` setter). `GameSceneController` attaches `PerformanceOverlay` to the safe area and sets `overlay.IsVisible = open` on that event. A separate panel keeps the camera panel's layout unchanged, and the overlay can later get its own toggle without moving code (open question in the proposal).

*Alternative:* add lines to the camera panel. Rejected: it would roughly double the panel's height in the bottom-right corner and cover the map.

### 2. Placement and look

Absolute position in the safe area, top-left, below the HUD top bar (top offset taken from the HUD's top row height plus 8 px). Background `rgba(0,0,0,0.65)`, text `snow`, `caption` class, monospace-like fixed label widths so numbers don't jump. Amber uses the design token `gold`, red uses `invalid`. `pickingMode = Ignore` on the overlay and all children so taps and drags reach the map.

### 3. Sampling

A plain C# `PerformanceSampler` (in `Mogul.UI.Game`, same compile guard) owns:

- **Frame rate and frame time:** a ring buffer of `Time.unscaledDeltaTime` for the last second, filled from `GameSceneController.Update` (or the overlay's own per-frame hook) only while visible. Average fps = frames / summed time; worst = max.
- **Thread and GPU times:** `FrameTimingManager.CaptureFrameTimings()` and `GetLatestTimings`, as the profilers already do: `cpuMainThreadFrameTime`, `cpuRenderThreadFrameTime`, `gpuFrameTime`. A zero GPU time or `IsFeatureEnabled() == false` shows "n/a". Frame timing stats must be enabled in Player settings for development builds; the task checks and enables it.
- **CPU load:** `Process.GetCurrentProcess().TotalProcessorTime` delta over the wall-clock delta, divided by `Environment.ProcessorCount`, sampled at each refresh (not every frame).
- **Memory and rendering:** `ProfilerRecorder.StartNew` for `ProfilerCategory.Memory` "System Used Memory", "GC Used Memory", "GC Reserved Memory", "Gfx Used Memory", "GC Allocated In Frame", and `ProfilerCategory.Render` "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count". Recorders start when the overlay becomes visible and are disposed when it hides, so nothing is measured while closed. A recorder that is not valid shows "n/a".
- **Screen:** `Screen.width/height`, `QualitySettings.names[QualitySettings.GetQualityLevel()]`, `QualitySettings.vSyncCount`, `Application.targetFrameRate`.

The sampler exposes a value struct so tests can feed it fixed values.

### 4. Refresh and cost

Labels refresh every 250 ms (`RefreshMs`), at least twice a second as required, through `schedule.Execute(...).Every(...)` which is paused while hidden. Text is formatted with invariant culture, and a label is written only when its text changes (`LabelWrites` counter, like the camera panel). The per-frame part only writes a float into a preallocated buffer.

### 5. Thresholds

`WarnFrameMs = 1000/60` and `BadFrameMs = 1000/30` as constants. They apply to the average and worst frame time labels and the fps label.

## Risks / Trade-offs

- **GPU time not available** on some graphics APIs or in the editor: shown as "n/a", documented.
- **Editor numbers include editor overhead**: the engine doc notes that development builds give the representative reading.
- **The overlay costs time itself**: kept small by the 250 ms refresh and change-only label writes; a test checks that an unchanged refresh writes no labels.
- **Tied to the camera read-out**: if the team wants it alone, a toggle can be added to the debug stack later with the same `IsVisible` property.

## Open Questions

- Separate "Performance (debug)" toggle instead of following the camera read-out?
- Player-facing FPS counter in release builds, as a later change?
