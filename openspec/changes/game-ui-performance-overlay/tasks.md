## 1. Sampling

- [x] 1.1 Add `PerformanceSampler` in `Mogul.UI.Game` (inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`): a preallocated one-second ring buffer of unscaled frame times, `FrameTimingManager` thread and GPU times, process CPU load from `Process.TotalProcessorTime`, and `ProfilerRecorder`s for memory and render counters; start the recorders on `Start()` and dispose them on `Stop()`; expose a `PerformanceSample` value struct with "not available" flags
- [x] 1.2 Make sure frame timing statistics are enabled in Player settings for development builds (`enableFrameTimingStats`), so `FrameTimingManager` reports values without a profiler attached
- [x] 1.3 Edit mode tests for the sampler maths: average fps and worst frame time from a fed buffer, CPU load from processor and wall-clock deltas divided by cores, "n/a" for an unavailable value

## 2. Overlay panel

- [x] 2.1 Add `PerformanceOverlay` (UI Toolkit, same compile guard): black semi-transparent panel (`rgba(0,0,0,0.65)`), `snow` text, top-left of the safe area below the HUD top bar, `pickingMode = Ignore` on the panel and its children; one named label per figure with units
- [ ] 2.2 Refresh every 250 ms while visible through a paused-when-hidden scheduler; write a label only when its text changes and count writes (`LabelWrites`); format with invariant culture
- [ ] 2.3 Colour the fps and frame time labels amber (`gold`) above 16.7 ms and red (`invalid`) above 33.3 ms
- [ ] 2.4 `IsVisible` starts and stops the sampler and shows or hides the panel; hidden on creation

## 3. Wiring

- [ ] 3.1 Add an `OpenChanged` event to `CameraDebugPanel`, raised from the `IsOpen` setter when the state changes
- [ ] 3.2 In `GameSceneController`, attach the overlay to the safe area next to the debug stack and set its visibility from `CameraDebug.OpenChanged`; expose it as `PerformanceOverlay` for tests

## 4. Tests and docs

- [ ] 4.1 Play mode tests next to `CameraDebugPanelTests`: opening and closing Camera (debug) shows and hides the overlay; every figure label is present with a value or "n/a"; values refresh within one second; no recorders run while hidden; an unchanged refresh writes no labels; the overlay ignores picking
- [ ] 4.2 Check that a release build (`CompilePlayerScripts` without `DEVELOPMENT_BUILD`) compiles without the overlay types
- [ ] 4.3 Add a short "Performance overlay" note to `docs/engine.md` (next to the camera read-out and §10 budgets): what it shows, that GPU time may be "n/a", and that development builds give representative numbers
